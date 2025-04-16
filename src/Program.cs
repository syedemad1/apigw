using AxaFramework.SharedKernel.Utility;
using AxaFramework;
using Microsoft.Extensions.Hosting;
using OpenIddict.Client;
using Serilog;
using Yarp.ReverseProxy.Transforms;
using Microsoft.AspNetCore.Authentication;
using System.Net.Http.Headers;
using ApiGw.SharedKernel.Transforms;
using ApiGw.SharedKernel.Extensions;
using ApiGw.SharedKernel.Middlewares;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpLogging(options =>
{
    options.CombineLogs = true; 
});

// Register services from Extensions
builder.RegisterServices();

// Register Axa Framework
builder.Services.RegisterAxaFramework();

builder.ConfigureOpenIddict();

builder.Services.AddReverseProxy()
    .AddTransforms(transforms =>
    {
        //transforms.AddRequestTransform(async transformContext =>
        //{
        //    var accessToken = await transformContext.HttpContext.GetTokenAsync("access_token");
        //    if (accessToken != null)
        //    {
        //        transformContext.ProxyRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        //    }
        //});

        transforms.AddRequestTransform(async context =>
        {
            if (context.HttpContext.User?.Identity?.IsAuthenticated == true)
            {
                // Extract the JWT token from the incoming request
                var token = await context.HttpContext.GetTokenAsync("access_token");

                // Add the token to the outgoing request headers
                if (!string.IsNullOrEmpty(token))
                {
                    context.ProxyRequest.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                }
            }
        });
    })
    .AddTransforms<MagicapiTokenTransformProvider>()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));


var app = builder.Build();



app.UseRouting();

// configure service locator
ServiceLocator.Configure(app.Services);

app.RegisterMiddlewares();

app.UseAuthentication();
app.UseAuthorization();

// Add the custom middleware to the pipeline
app.UseMiddleware<RequestContextLoggingMiddleware>();
app.UseMiddleware<ValidationMiddleware>();


app.MapReverseProxy();

app.UseHttpLogging();

await app.RunAsync();
