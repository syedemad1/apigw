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
    public class MagicapiTokenTransformProvider : ITransformProvider
    {
        public void ValidateRoute(TransformRouteValidationContext context)
        {
            // Check all routes for a custom property and validate the associated transform data.
            if (context.Route.Metadata?.TryGetValue("CustomMetadata", out var value) ?? false)
            {
                if (string.IsNullOrEmpty(value))
                {
                    //context.Errors.Add(new ArgumentException("A non-empty CustomMetadata value is required"));
                }
            }
        }

        public void ValidateCluster(TransformClusterValidationContext context)
        {
            // Check all clusters for a custom property and validate the associated transform data.
            if (context.Cluster.Metadata?.TryGetValue("CustomMetadata", out var value) ?? false)
            {
                if (string.IsNullOrEmpty(value))
                {
                    //context.Errors.Add(new ArgumentException("A non-empty CustomMetadata value is required"));
                }
            }
        }

        public void Apply(TransformBuilderContext context)
        {
            // Ensure that this transform is applied only to HTTP requests.
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            context.AddRequestTransform(async transformContext =>
            {
                var request = transformContext.HttpContext.Request;

                // Check if the Content-Type is x-www-form-urlencoded
                if (request.ContentType != null && request.ContentType.Contains("application/x-www-form-urlencoded")
                && !string.IsNullOrWhiteSpace(request.Path.Value) && request.Path.Value.Contains("connect/eagent") || request.Path.Value.Contains("connect/apigw"))
                {
                    request.EnableBuffering();
                    var requestReader = new StreamReader(request.Body);
                    var content = await requestReader.ReadToEndAsync();

                    request.Body.Position = 0;


                    //// Add your custom key-value pairs
                    //var additionalData = "client_id=RetailerApp&client_secret=retailerapp_secret"; // Replace with actual key-value pair(s)
                    //var additionalData = $"client_id={clientId}&client_secret=dummy_secret&username=dummy&password=dummy&scope=openid offline_access"; // Replace with actual key-value pair(s)
                    var additionalData = $"grant_type=password&username=dummy&password=dummy&scope=openid offline_access"; // Replace with actual key-value pair(s)
                                                                                                                               //var additionalData = "client_id=dummyapp&username=dummy&password=dummy&scope=openid offline_access"; // Replace with actual key-value pair(s)
                    if (!string.IsNullOrEmpty(content) && content.Contains("refresh_token"))
                    {
                        additionalData = "";
                    }


                    var updatedBody = string.IsNullOrEmpty(content)
                        ? additionalData
                        : $"{content}&{additionalData}";

                    //// Update the proxy request content
                    transformContext.ProxyRequest.Content = new StringContent(
                        updatedBody,
                        Encoding.UTF8,
                        "application/x-www-form-urlencoded");

                    // Update Content-Length header
                    transformContext.ProxyRequest.Content.Headers.ContentLength = updatedBody.Length;
                }

                if (request.ContentType != null && request.ContentType.Contains("application/x-www-form-urlencoded")
               && !string.IsNullOrWhiteSpace(request.Path.Value) && request.Path.Value.Contains("connect/magicbox"))
                {
                    request.EnableBuffering();
                    var requestReader = new StreamReader(request.Body);
                    var content = await requestReader.ReadToEndAsync();

                    request.Body.Position = 0;


                    //// Add your custom key-value pairs
                    //var additionalData = "client_id=RetailerApp&client_secret=retailerapp_secret"; // Replace with actual key-value pair(s)
                    //var additionalData = $"client_id={clientId}&client_secret=dummy_secret&username=dummy&password=dummy&scope=openid offline_access"; // Replace with actual key-value pair(s)
                    var additionalData = $"scope=openid offline_access"; // Replace with actual key-value pair(s)
                                                                                                                               //var additionalData = "client_id=dummyapp&username=dummy&password=dummy&scope=openid offline_access"; // Replace with actual key-value pair(s)
                    if (!string.IsNullOrEmpty(content) && content.Contains("refresh_token"))
                    {
                        additionalData = "";
                    }


                    var updatedBody = string.IsNullOrEmpty(content)
                        ? additionalData
                        : $"{content}&{additionalData}";

                    //// Update the proxy request content
                    transformContext.ProxyRequest.Content = new StringContent(
                        updatedBody,
                        Encoding.UTF8,
                        "application/x-www-form-urlencoded");

                    // Update Content-Length header
                    transformContext.ProxyRequest.Content.Headers.ContentLength = updatedBody.Length;
                }
            });
        }
    }
}
