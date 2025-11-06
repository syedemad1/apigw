using Microsoft.AspNetCore.HeaderPropagation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using System.Text;
using System.Text.Json;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace ApiGw.SharedKernel.Transforms
{
    public class MagicapiTokenTransformProvider(IConfiguration configuration) : ITransformProvider
    {
        public void ValidateRoute(TransformRouteValidationContext context)
        {
            // Check all routes for a custom property and validate the associated transform data.
            if ((context.Route.Metadata?.TryGetValue("CustomMetadata", out var value) ?? false) && string.IsNullOrEmpty(value))
            {
                context.Errors.Add(new ArgumentException("A non-empty CustomMetadata value is required"));
            }
        }

        public void ValidateCluster(TransformClusterValidationContext context)
        {
            // Check all clusters for a custom property and validate the associated transform data.
            if ((context.Cluster.Metadata?.TryGetValue("CustomMetadata", out var value) ?? false) && string.IsNullOrEmpty(value))
            {
                context.Errors.Add(new ArgumentException("A non-empty CustomMetadata value is required"));
            }
        }

        public void Apply(TransformBuilderContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            context.AddRequestTransform(async transformContext =>
            {
                var request = transformContext.HttpContext.Request;
                if (request.ContentType == null || !request.ContentType.Contains("application/x-www-form-urlencoded"))
                    return;

                var path = request.Path.Value ?? string.Empty;
                string? additionalData = null;
                if (path.Contains("connect/eagent") || path.Contains("connect/apigw"))
                {
                    additionalData = $"grant_type=password&username=dummy&password={configuration.GetValue<string>("ClientDummyPassword") ?? "dummy"}&scope=openid offline_access";
                }
                else if (path.Contains("connect/magicbox"))
                {
                    additionalData = "scope=openid offline_access";
                }

                if (additionalData == null || string.IsNullOrWhiteSpace(path))
                    return;

                request.EnableBuffering();
                using var requestReader = new StreamReader(request.Body);
                var content = await requestReader.ReadToEndAsync();
                request.Body.Position = 0;

                if (!string.IsNullOrEmpty(content) && content.Contains("refresh_token"))
                {
                    additionalData = ""; // Do not add extra data
                }

                var updatedBody = string.IsNullOrEmpty(content)
                    ? additionalData
                    : $"{content}&{additionalData}";

                transformContext.ProxyRequest.Content = new StringContent(
                    updatedBody,
                    Encoding.UTF8,
                    "application/x-www-form-urlencoded");

                transformContext.ProxyRequest.Content.Headers.ContentLength = updatedBody.Length;
            });
        }
    }
}
