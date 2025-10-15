using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Client;
using OpenIddict.Validation;
using OpenIddict.Validation.AspNetCore;
using Polly;
using System.Configuration;
using System.Net;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static System.Net.WebRequestMethods;


namespace ApiGw.SharedKernel.Extensions
{
    public static class OpenIddictExtensions
    {
        public static void ConfigureOpenIddict(this WebApplicationBuilder builder)
        {
            // Configure the antiforgery stack to allow extracting
            // antiforgery tokens from the X-XSRF-TOKEN header.
            builder.Services.AddAntiforgery(options =>
            {
                options.HeaderName = "X-XSRF-TOKEN";
                options.Cookie.Name = "__Host-X-XSRF-TOKEN";
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            });

            AddOpenId(builder);

            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.All;
            });
        }
        public static void AddOpenId(WebApplicationBuilder builder)
        {
            // Register the OpenIddict validation components.
            builder.Services.AddOpenIddict()
                 .AddClient(options =>
                 {
                     options.UseSystemNetHttp()
                            .SetHttpResiliencePipeline(builder => builder.AddRetry(new HttpRetryStrategyOptions
                            {
                                DelayGenerator = static arguments => new(
                                    TimeSpan.FromSeconds(Math.Pow(2, arguments.AttemptNumber))),
                                MaxRetryAttempts = 4,
                                ShouldHandle = static arguments => new(
                                    HttpClientResiliencePredicates.IsTransient(arguments.Outcome) ||
                                    arguments.Outcome.Result?.StatusCode is HttpStatusCode.NotFound)
                            }))
                            .ConfigureHttpClient(options => options.Timeout = TimeSpan.FromMinutes(3));
                 })
                .AddValidation(options =>
                {
                    // Configure the validation parameters, e.g., signing key, issuer, etc.
                    // Note: the validation handler uses OpenID Connect discovery
                    // to retrieve the address of the introspection endpoint.

                    var authServerOptions = new OpenIddictValidationOptions();
                    builder.Configuration.GetSection("AuthServerConfiguration").Bind(authServerOptions);

                    if (authServerOptions.Issuer == null || string.IsNullOrEmpty(authServerOptions.Issuer.ToString()))
                    {
                        throw new InvalidOperationException("The 'Issuer' configuration value is required but was not provided.");
                    }

                    options.SetIssuer(authServerOptions.Issuer.ToString());
                    options.AddAudiences(authServerOptions.Audiences.ToArray());

                    // Configure the validation handler to use introspection and register the client
                    // credentials used when communicating with the remote introspection endpoint.
                    string? clientId = authServerOptions.ClientId;
                    if (string.IsNullOrEmpty(clientId))
                    {
                        throw new InvalidOperationException("The 'ClientId' configuration value is required but was not provided.");
                    }

                    string? clientSecret = authServerOptions.ClientSecret;
                    if (string.IsNullOrEmpty(clientSecret))
                    {
                        throw new InvalidOperationException("The 'ClientSecret' configuration value is required but was not provided.");
                    }


                    options.UseIntrospection()
                           .SetClientId(clientId)
                           .SetClientSecret(clientSecret);

                    // Register the System.Net.Http integration.
                    options.UseSystemNetHttp()
                           .SetHttpResiliencePipeline(builder => builder.AddRetry(new HttpRetryStrategyOptions
                           {
                               DelayGenerator = static arguments => new(
                                   TimeSpan.FromSeconds(Math.Pow(2, arguments.AttemptNumber))),
                               MaxRetryAttempts = 4,
                               ShouldHandle = static arguments => new(
                                   HttpClientResiliencePredicates.IsTransient(arguments.Outcome) ||
                                   arguments.Outcome.Result?.StatusCode is HttpStatusCode.NotFound)
                           }))
                           .ConfigureHttpClient(options => options.Timeout = TimeSpan.FromMinutes(3));

                    // Register the ASP.NET Core host.
                    options.UseAspNetCore();

                    options.RemoveEventHandler(OpenIddictValidationAspNetCoreHandlers.ExtractAccessTokenFromBodyForm.Descriptor);
                });

            builder.Services.AddAuthentication(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("AllowAnonymous", policy =>
                {
                    policy.RequireAssertion(_ => true);
                });
            });
        }
    }
}
