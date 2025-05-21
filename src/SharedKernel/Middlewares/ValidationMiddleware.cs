using ApiGw.SharedKernel.Models;
using AxaFramework.SharedKernel;
using AxaFramework.SharedKernel.Cryptography;
using AxaFramework.SharedKernel.Utility;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using OpenIddict.Server.AspNetCore;
using System.Text.Json;

namespace ApiGw.SharedKernel.Middlewares
{
    public class ValidationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IMemoryCache _cache;
        private readonly TimeSpan _nonceLifetime; // Nonce expiration time
        private readonly TimeSpan _requestLifeTime; // Nonce expiration time
        private readonly ILogger<ValidationMiddleware> _logger;

        public ValidationMiddleware(ILogger<ValidationMiddleware> logger, RequestDelegate next, IMemoryCache cache, ProxyConfiguration configuration)
        {
            _next = next;
            _cache = cache;
            _nonceLifetime = TimeSpan.FromMinutes(configuration.NonceLifetime);
            _requestLifeTime = TimeSpan.FromMinutes(configuration.RequestLifetime);
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            string? pathVal = context.Request.Path.Value;
            // Check if the request path matches the specified route and if the user is authenticated
            
            if (pathVal != null && pathVal.Contains("/core") && context.User?.Identity?.IsAuthenticated == true)
            {
                if (!context.Request.Headers.TryGetValue("x-auth", out var xAuthHeader))
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsync("Missing x-auth header.");
                    return;
                }

                // Check if the x-compute header is present
                if (!context.Request.Headers.ContainsKey("x-compute"))
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsync("Missing x-compute header");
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

                    var xAuthValidRes = HeaderUtility.ParseXauthHeader(_logger, Convert.ToString(xAuthHeader), clientKey);
                    if (xAuthValidRes.IsFailure)
                    {
                        context.Response.StatusCode = StatusCodes.Status400BadRequest;
                        await context.Response.WriteAsync(JsonSerializer.Serialize(xAuthValidRes.Error));
                        return;
                    }


                    string timestamp = xAuthValidRes.Value.Timestamp;
                    string nonce = xAuthValidRes.Value.Nonce;
                    string retailerId = xAuthValidRes.Value.RetailerId;
                    string retailerPin = xAuthValidRes.Value.RetailerPin;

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

        //public bool IsValidateRequest(string timestamp, string nonce)
        //{

        //    var parts = xAuthHeader.ToString().Split(':');
        //    if (parts.Length != 2)
        //    {
        //        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        //        await context.Response.WriteAsync("Invalid x-auth header format.");
        //        return;
        //    }

        //    var nonce = parts[0];
        //    if (!DateTime.TryParse(parts[1], out var timestamp))
        //    {
        //        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        //        await context.Response.WriteAsync("Invalid timestamp in x-auth header.");
        //        return;
        //    }

        //    var currentTime = DateTime.UtcNow;
        //    if (currentTime - timestamp > _nonceLifetime)
        //    {
        //        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        //        await context.Response.WriteAsync("Request has expired.");
        //        return;
        //    }

        //    if (_cache.TryGetValue(nonce, out _))
        //    {
        //        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        //        await context.Response.WriteAsync("Nonce has already been used.");
        //        return;
        //    }

        //    // Store the nonce in the cache
        //    _cache.Set(nonce, true, _nonceLifetime);
        //}
    }
}
