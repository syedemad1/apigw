using ApiGw.SharedKernel.Caching;
using ApiGw.SharedKernel.Models;
using AxaFramework.SharedKernel;
using AxaFramework.SharedKernel.Cryptography;
using AxaFramework.SharedKernel.Utility;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using OpenIddict.Server.AspNetCore;
using System.Globalization;
using System.Text.Json;
using System.Threading.Tasks;

namespace ApiGw.SharedKernel.Middlewares
{
    public class ValidationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ICacheService _cache;
        private readonly ILogger<ValidationMiddleware> _logger;
        private readonly ProxyConfiguration _proxyConfig;

        private const string contentType = "application/json";


        public ValidationMiddleware(ILogger<ValidationMiddleware> logger, RequestDelegate next, ICacheService cacheService, ProxyConfiguration configuration)
        {
            _next = next;
            _cache = cacheService;
            _logger = logger;
            _proxyConfig = configuration;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            string? pathVal = context.Request.Path.Value;
            // Check if the request path matches the specified route and if the user is authenticated
            
            if (pathVal != null && pathVal.Contains("/core") && context.User?.Identity?.IsAuthenticated == true)
            {
                if (!context.Request.Headers.TryGetValue("x-auth", out var xAuthHeader))
                {
                    // Create your custom error response object
                    var errorResponse = AxaResult.Failure(new AxaError(ApiCodes.x_auth_missing, "Mandatory auth header value missing", ErrorType.Failure));

                    // Always return 200
                    context.Response.StatusCode = StatusCodes.Status200OK;
                    context.Response.ContentType = contentType;

                    // Write the JSON response
                    await context.Response.WriteAsJsonAsync(errorResponse);
                    return;
                }

                // Check if the x-compute header is present
                if (!context.Request.Headers.ContainsKey("x-compute"))
                {
                    var errorResponse = AxaResult.Failure(new AxaError(ApiCodes.x_compute_missing, "Mandatory compute header value missing", ErrorType.Failure));

                    // Always return 200
                    context.Response.StatusCode = StatusCodes.Status200OK;
                    context.Response.ContentType = contentType;

                    // Write the JSON response
                    await context.Response.WriteAsJsonAsync(errorResponse);
                    return;
                }                

                // 1. Validate the nonce and timestamp in the x-auth header
                // 2. Need to extract retailerid and retailerPin from x-auth for subsequent reuquests
                var claims = context.User.Claims;
                if (claims != null)
                {
                    var clientId = claims.FirstOrDefault(c => c.Type == "client-id")?.Value;
                    var clientKey = claims.FirstOrDefault(c => c.Type == "client-key")?.Value;
                    var retailerDtoClaim = claims.FirstOrDefault(c => c.Type == "retailer-dto")?.Value;

                    if (string.IsNullOrEmpty(clientKey))
                    {
                        var errorResponse = AxaResult.Failure(new AxaError(ApiCodes.x_compute_missing, "Unable to get client-id from claims", ErrorType.Failure));

                        // Always return 200
                        context.Response.StatusCode = StatusCodes.Status200OK;
                        context.Response.ContentType = contentType;

                        // Write the JSON response
                        await context.Response.WriteAsJsonAsync(errorResponse);
                        return;
                    }

                    var xAuthValidRes = HeaderUtility.ParseXauthHeader(_logger, Convert.ToString(xAuthHeader), clientKey);
                    if (xAuthValidRes.IsFailure)
                    {
                        var errorResponse = AxaResult.Failure(xAuthValidRes.Error);

                        // Always return 200
                        context.Response.StatusCode = StatusCodes.Status200OK;
                        context.Response.ContentType = contentType;

                        // Write the JSON response
                        await context.Response.WriteAsJsonAsync(errorResponse);
                        return;
                    }

                    string? timestamp = xAuthValidRes.Value.Timestamp;
                    string? nonce = xAuthValidRes.Value.Nonce;
                    string retailerId = xAuthValidRes.Value.RetailerId;
                    string retailerPin = xAuthValidRes.Value.RetailerPin;

                    if (_proxyConfig.ValidateRequest && !await IsValidRequest(_cache, _proxyConfig, nonce, timestamp))
                    {
                        var errorResponse = AxaResult.Failure(new AxaError(ApiCodes.replay_attack, "The request is invalid or expired", ErrorType.Failure));

                        // Always return 200
                        context.Response.StatusCode = StatusCodes.Status200OK;
                        context.Response.ContentType = contentType;

                        // Write the JSON response
                        await context.Response.WriteAsJsonAsync(errorResponse);
                        return;
                    }

                    if (clientId != null && retailerDtoClaim != null)
                    {
                        var retailerDto = JsonSerializer.Deserialize<RetailerDto>(retailerDtoClaim);
                        if (retailerDto == null)
                        {
                            context.Response.StatusCode = StatusCodes.Status400BadRequest;
                            await context.Response.WriteAsync("Invalid retailer-dto header.");
                            return;
                        }
                        // update retailer dto with current values from x-auth header
                        retailerDto.RetailerPin = retailerPin;
                        retailerDto.RetailerId = retailerId;
                        retailerDto.ClientId = clientId;
                        //retailerDto.EwpContextName = 

                        context.Request.Headers["x-retailer-dto"] = JsonSerializer.Serialize(retailerDto);
                    }
                }
            }

            await _next(context);
        }

        public static async Task<bool> IsValidRequest(ICacheService cacheService, ProxyConfiguration configuration, string nonce, string requestTimeStamp)
        {
            int requestMaxAgeInSeconds = configuration.RequestMaxAgeSeconds;
            int nonceExpiryMinutes = configuration.NonceLifetimeMinutes;

            string? vNonce = await cacheService.GetAsync<string>(nonce);
            if (!string.IsNullOrEmpty(vNonce))
            {
                return false;
            }            

            DateTime dtmRequest = DateTime.ParseExact(requestTimeStamp, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            dtmRequest = DateTime.SpecifyKind(dtmRequest, DateTimeKind.Utc);

            DateTime epochStart = DateTime.UnixEpoch;
            TimeSpan currentTs = DateTime.UtcNow - epochStart;
            var serverTotalSeconds = Convert.ToInt64(currentTs.TotalSeconds);

            TimeSpan requestTs = dtmRequest - epochStart;
            var requestTotalSeconds = Convert.ToInt64(requestTs.TotalSeconds);

            if ((serverTotalSeconds - requestTotalSeconds) > requestMaxAgeInSeconds)
            {
                return false;
            }

            await cacheService.SetAsync(nonce, requestTimeStamp, nonceExpiryMinutes, new CancellationToken());
            return true;
        }
    }
}
