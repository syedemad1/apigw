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
using System.Security.Claims;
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

            // Only process requests matching conditions
            if (!ShouldProcessRequest(pathVal, context))
            {
                await _next(context);
                return;
            }

            // Validate headers
            if (!TryGetHeader(context, "x-auth", out var xAuthHeader))
            {
                await WriteFailureAsync(context, ApiCodes.x_auth_missing, "Mandatory auth header value missing");
                return;
            }

            if (!context.Request.Headers.ContainsKey("x-compute"))
            {
                await WriteFailureAsync(context, ApiCodes.x_compute_missing, "Mandatory compute header value missing");
                return;
            }

            if (!TryGetClaim(context.User, "client-id", out var clientId) ||
                !TryGetClaim(context.User, "client-key", out var clientKey))
            {
                await WriteFailureAsync(context, ApiCodes.x_compute_missing, "Unable to get client-id from claims");
                return;
            }

            string? sAuthHeader = Convert.ToString(xAuthHeader);
            if (string.IsNullOrEmpty(sAuthHeader) || string.IsNullOrEmpty(clientKey))
            {
                await WriteFailureAsync(context, ApiCodes.x_compute_missing, "Unable to get client-id from claims");
                return;
            }

            var xAuthValidRes = HeaderUtility.ParseXauthHeader(_logger, sAuthHeader, clientKey);
            if (xAuthValidRes.IsFailure)
            {
                await WriteFailureAsync(context, xAuthValidRes.Error);
                return;
            }

            if (_proxyConfig.ValidateRequest && !await IsValidRequest(_cache, _proxyConfig, xAuthValidRes.Value.Nonce, xAuthValidRes.Value.Timestamp))
            {
                await WriteFailureAsync(context, ApiCodes.replay_attack, "The request is invalid or expired");
                return;
            }

            if (TryGetClaim(context.User, "retailer-dto", out var retailerDtoClaim) && clientId != null)
            {
                var retailerDto = JsonSerializer.Deserialize<RetailerDto>(retailerDtoClaim ?? "");
                if (retailerDto == null)
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsync("Invalid retailer-dto header.");
                    return;
                }
                // Update retailer dto with current values
                retailerDto.RetailerPin = xAuthValidRes.Value.RetailerPin;
                retailerDto.RetailerId = xAuthValidRes.Value.RetailerId;
                retailerDto.ClientId = clientId;
                context.Request.Headers["x-retailer-dto"] = JsonSerializer.Serialize(retailerDto);
            }

            await _next(context);
        }

        // Helper methods
        private static bool ShouldProcessRequest(string? pathVal, HttpContext context)
        {
            return pathVal != null && pathVal.Contains("/core") && context.User?.Identity?.IsAuthenticated == true;
        }

        private static bool TryGetHeader(HttpContext context, string headerName, out string? value)
        {
            if (context.Request.Headers.TryGetValue(headerName, out var values))
            {
                value = values.ToString();
                return true;
            }
            value = null;
            return false;
        }

        private static bool TryGetClaim(ClaimsPrincipal user, string claimType, out string? value)
        {
            value = user.Claims.FirstOrDefault(c => c.Type == claimType)?.Value;
            return !string.IsNullOrEmpty(value);
        }

        private static async Task WriteFailureAsync(HttpContext context, string code, string message)
        {
            var errorResponse = AxaResult.Failure(new AxaError(code, message, ErrorType.Failure));
            await WriteJsonResponse(context, errorResponse);
        }

        private static async Task WriteFailureAsync(HttpContext context, AxaError error)
        {
            var errorResponse = AxaResult.Failure(error);
            await WriteJsonResponse(context, errorResponse);
        }

        private static async Task WriteJsonResponse(HttpContext context, object response)
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = contentType;
            await context.Response.WriteAsJsonAsync(response);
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
