using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApiGw.SharedKernel.DelegationHandler
{
    public class LoggingHandler : DelegatingHandler
    {
        private readonly Random _random = new();
        private readonly ILogger<LoggingHandler> _logger;

        public LoggingHandler(ILogger<LoggingHandler> logger)
        {
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            // Log request details
            _logger.LogInformation("Outgoing HTTP {Method} request to {Uri}", request.Method, request.RequestUri);
            var stopwatch = Stopwatch.StartNew();

            if (request.Content != null)
            {
                StringBuilder sbHeader = new StringBuilder();
                if (request.Headers != null && request.Headers.Count() > 0)
                {
                    foreach (var (headerKey, headerValue) in request.Headers.ToList())
                    {
                        sbHeader.AppendLine(headerKey + ":" + headerValue.First());
                    }
                }

                var requestBody = await request.Content.ReadAsStringAsync();
                _logger.LogInformation("Request Content: {RequestHeaders} {RequestBody}", sbHeader.ToString(), requestBody);
            }

            // Call the inner handler to send the request
            var response = await base.SendAsync(request, cancellationToken);
            stopwatch.Stop();

            if (response.Content != null)
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("Response Content with status {StatusCode} {ResponseBody} in {ElapsedMilliseconds} ms", response.StatusCode, responseBody, stopwatch.ElapsedMilliseconds);
            }

            return response;
        }
    }
}
