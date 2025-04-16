using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Client;
using OpenIddict.Validation.AspNetCore;
using Proxy.SharedKernel.Persistence;
using static OpenIddict.Abstractions.OpenIddictConstants;


namespace Proxy.SharedKernel.Extensions
{
    public static class OpenIddictExtensions
    {
        public static IServiceCollection ConfigureOpenIddict(this IServiceCollection services)
        {
            // Configure the antiforgery stack to allow extracting
            // antiforgery tokens from the X-XSRF-TOKEN header.
            services.AddAntiforgery(options =>
            {
                options.HeaderName = "X-XSRF-TOKEN";
                options.Cookie.Name = "__Host-X-XSRF-TOKEN";
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            });

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer("Bearer", options =>
            {
                options.Authority = "https://localhost:7212/";
                options.Audience = "introspect_client";
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = "https://localhost:7212/",
                    ValidateAudience = true,
                    ValidAudience = "introspect_client",
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(5)
                };
            });
            

            // Register the OpenIddict validation components.
            services.AddOpenIddict()
                .AddClient(options =>
                {
                    options.AllowPasswordFlow()
                           .AllowRefreshTokenFlow();

                    options.UseAspNetCore()
                       .EnableStatusCodePagesIntegration()
                       .EnableRedirectionEndpointPassthrough()
                       .EnablePostLogoutRedirectionEndpointPassthrough();

                    // Register the System.Net.Http integration and use the identity of the current
                    // assembly as a more specific user agent, which can be useful when dealing with
                    // providers that use the user agent as a way to throttle requests (e.g Reddit).
                    options.UseSystemNetHttp()
                           .SetProductInformation(typeof(Program).Assembly);

                    options.AddRegistration(new OpenIddictClientRegistration
                    {
                        Issuer = new Uri("https://localhost:7212/", UriKind.Absolute),

                        ClientId = "introspect_client",
                        ClientSecret = "?OVL7l9cZHLq"
                    });
                });
                //.AddValidation(options =>
                //{
                //    // Note: the validation handler uses OpenID Connect discovery
                //    // to retrieve the address of the introspection endpoint.
                //    options.SetIssuer("https://localhost:7212/");
                //    options.AddAudiences("introspect_client");

                //    // Configure the validation handler to use introspection and register the client
                //    // credentials used when communicating with the remote introspection endpoint.
                //    options.UseIntrospection()
                //           .SetClientId("introspect_client")
                //           .SetClientSecret("?OVL7l9cZHLq");

                //    // Register the System.Net.Http integration.
                //    options.UseSystemNetHttp();

                //    // Register the ASP.NET Core host.
                //    options.UseAspNetCore();
                //});

            services.AddAuthentication(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);

            //services.AddAuthorization(options =>
            //{
            //    options.AddPolicy("Defaulter", policy =>
            //    {
            //        policy.RequireAuthenticatedUser();
            //    });
            //});

            return services;
        }
    }
}
