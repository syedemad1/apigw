using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;
using System.Reflection;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Http.Json;
using AxaFramework.SharedKernel.Middlewares.Correlation;
using HealthChecks.UI.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Logging;
using ApiGw.SharedKernel.DelegationHandler;
using ApiGw.SharedKernel.Persistence;
using Microsoft.AspNetCore.Builder;
using ApiGw.SharedKernel.Caching;
using ApiGw.SharedKernel.External.AuthServer;

namespace ApiGw.SharedKernel.Extensions
{
    public static class ServiceExtensions
    {
        public static void RegisterServices(this WebApplicationBuilder builder)
        {
            builder.Services.AddEndpointsApiExplorer()
                            .AddSingleton<IHttpContextAccessor, HttpContextAccessor>()
                            .AddHttpContextAccessor()
                            .AddHeaderPropagation(options => options.Headers.Add("x-correlation-id"))
                            .AddHeaderPropagation()
                            .ConfigurePresentation()
                            .ConfigureExceptionHandler()
                            .AddSwaggerGen();

            builder.ConfigureLogging();
            builder.RegisterHttpClients();

            builder.Services.AddOptions<ProxyConfiguration>()
               .BindConfiguration(ProxyConfiguration.SectionName)
               .ValidateOnStart();

            builder.Services.AddMemoryCache();
            builder.ConfigureCors();
            builder.ConfigureCache();

            builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<ProxyConfiguration>>().Value);
        }
        private static void ConfigureCache(this WebApplicationBuilder builder)
        {
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddMemoryCache();
            builder.Services.AddSingleton<ICacheService, CacheService>();

            if (!builder.Environment.IsDevelopment() && !builder.Environment.IsStaging())
            {
                builder.Services.AddStackExchangeRedisCache(options =>
                {
                    string redisUrl = Environment.GetEnvironmentVariable("REDIS_SERVER_URL") ?? throw new NotImplementedException("redis url not defined");
                    string redisPassword = Environment.GetEnvironmentVariable("REDIS_PASS") ?? throw new NotImplementedException("redis password not defined");
                    options.Configuration = redisUrl;
                    options.ConfigurationOptions = new StackExchange.Redis.ConfigurationOptions
                    {
                        EndPoints = { redisUrl },
                        Password = redisPassword
                    };

                    options.InstanceName = "apigw_"; // Optional prefix for cache keys
                });
            }
        }
        private static void RegisterHttpClients(this WebApplicationBuilder builder)
        {            
            // ******************************************************//

            builder.Services.AddHttpClient<AuthServerHttpClient>((sp, client) =>
            {
                string _baseUrl = builder.Configuration["AuthServerUrl"] ?? throw new NotImplementedException("Auth server url not defined in config");
                client.BaseAddress = new Uri(_baseUrl);
                client.DefaultRequestHeaders.Add("Accept", "application/json");
            })
            .AddHttpMessageHandler<LoggingHandler>()
            .AddHeaderPropagation()
            .AddStandardResilienceHandler();
        }
        private static void ConfigureCors(this WebApplicationBuilder builder)
        {
            if (!builder.Environment.IsDevelopment() && !builder.Environment.IsStaging())
            {
                string? domainName = builder.Configuration["Domain"];

                if (string.IsNullOrEmpty(domainName)) { throw new NotImplementedException("Cors domain not defined in config"); }

                builder.Services.AddCors(options =>
                {
                    options.AddPolicy("TmbCorsPolicy",
                        builder => builder.WithOrigins(domainName)
                                          .AllowAnyMethod()
                                          .AllowAnyHeader()
                                          .AllowCredentials());
                });
            }
        }
        private static IServiceCollection ConfigureExceptionHandler(this IServiceCollection services)
        {
            services.AddExceptionHandler<GlobalExceptionHandler>()
                    .AddProblemDetails();

            return services;
        }
        private static void ConfigureLogging(this WebApplicationBuilder builder)
        {
            builder.Services.AddTransient<LoggingHandler>();

            builder.Host.UseSerilog((context, config) =>
            {
                config.ReadFrom.Configuration(context.Configuration);
            });
        }
        private static IServiceCollection ConfigurePresentation(this IServiceCollection services)
        {
            services.AddOptions();

            // Set JSON options
            services.AddControllers().AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = null;
                options.JsonSerializerOptions.WriteIndented = true;
            });

            services.Configure<JsonOptions>(options =>
            {
                options.SerializerOptions.PropertyNamingPolicy = null;
            });

            // Add health checks
            services.AddHealthChecks();

            return services;
        }

        public static void RegisterMiddlewares(this WebApplication app)
        {
            //if (!(app.Environment.IsDevelopment() && app.Environment.IsStaging()))
            //{
            //    app.UseCors("TmbCorsPolicy"); // allow credentials
            //}

            // global cors policy
            app.UseCors(x => x
                .AllowAnyMethod()
                .AllowAnyHeader()
                .SetIsOriginAllowed(origin => true) // allow any origin
                .AllowCredentials()); // allow credentials

            app.UseStatusCodePages();

            app.UseCorrelationId();
            app.UseHeaderPropagation();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
            {
                IdentityModelEventSource.ShowPII = true;

                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.MapHealthChecks("health", new HealthCheckOptions
            {
                ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
            });

            app.UseExceptionHandler();
        }
        private static HeaderPolicyCollection GetSecurityHeaderPolicy(bool isDev)
        {
            var policy = new HeaderPolicyCollection()
                .AddFrameOptionsDeny()
                .AddXssProtectionBlock()
                .AddContentTypeOptionsNoSniff()
                .AddReferrerPolicyStrictOriginWhenCrossOrigin()
                .AddCrossOriginOpenerPolicy(builder => builder.SameOrigin())
                .AddCrossOriginResourcePolicy(builder => builder.SameOrigin())
                .AddCrossOriginEmbedderPolicy(builder => builder.RequireCorp())
                .AddContentSecurityPolicy(builder =>
                {
                    builder.AddObjectSrc().None();
                    builder.AddBlockAllMixedContent();
                    builder.AddImgSrc().Self().From("data:");
                    builder.AddFontSrc().Self();
                    builder.AddStyleSrc().Self();
                    builder.AddBaseUri().Self();
                    builder.AddFrameAncestors().None();

                    builder.AddScriptSrc()
                        .Self()
                        .WithHash256("v8v3RKRPmN4odZ1CWM5gw80QKPCCWMcpNeOmimNL2AA=")
                        .UnsafeEval();
                });

            if (!isDev)
            {
                policy.AddStrictTransportSecurityMaxAgeIncludeSubDomains(maxAgeInSeconds: 60 * 60 * 24 * 365);
            }

            return policy;
        }
    }
}
