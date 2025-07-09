using AxaFramework.SharedKernel;
using AxaFramework.SharedKernel.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.Net.Http;
using System.ServiceModel;

namespace ApiGw.SharedKernel;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        logger.LogError("Error Message: {ExceptionMessage}, Time of Occurrence {Time}", exception.Message, DateTime.Now);

        // Create your custom error response object
        var errorResponse = AxaResult.Failure(new AxaError("AXA-2035", "Other vendor software related error", ErrorType.Failure));

        // Always return 200
        httpContext.Response.StatusCode = StatusCodes.Status200OK;
        httpContext.Response.ContentType = "application/json";

        // Write the JSON response
        await httpContext.Response.WriteAsJsonAsync(errorResponse, cancellationToken: cancellationToken);

        return true; // Indicate exception was handled
    }
}
