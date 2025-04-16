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
            builder.ConfigureDatabase();

            builder.Services.AddOptions<ProxyConfiguration>()
               .BindConfiguration(ProxyConfiguration.SectionName)
               .ValidateOnStart();

            builder.Services.AddMemoryCache();

            builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<ProxyConfiguration>>().Value);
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
                //config.Enrich.WithCorrelationIdHeader("x-correlation-id")
                //      .ReadFrom.Configuration(context.Configuration);

                config.ReadFrom.Configuration(context.Configuration);
            });
        }
        private static void ConfigureDatabase(this WebApplicationBuilder builder)
        {
            builder.Services.AddDbContext<ProxyDataContext>(options =>
            {
                options.UseOracle(builder.Configuration.GetConnectionString("DefaultConnection"));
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

            //app.UseSerilogRequestLogging();

            app.UseExceptionHandler();
        }
    }
}
