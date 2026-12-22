using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QestByQest.Application.Common;

namespace QestByQest.Api.Infrastructure;

/// <summary>Turns exceptions into RFC 7807 responses with a stable "code" field.</summary>
public class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, code, title) = exception switch
        {
            ValidationException => (400, "validation_error", "Some fields are invalid."),
            NotFoundException e => (404, e.Code, e.Message),
            ConflictException e => (409, e.Code, e.Message),
            AuthFailedException e => (401, e.Code, e.Message),
            BusinessRuleException e => (400, e.Code, e.Message),
            DbUpdateException => (409, "conflict", "The data changed in the meantime. Please retry."),
            BadHttpRequestException e => (e.StatusCode, "bad_request", "The request is invalid."),
            _ => (500, "server_error", "Something went wrong.")
        };

        if (status == 500) logger.LogError(exception, "Unhandled exception.");
        else if (exception is DbUpdateException) logger.LogWarning(exception, "Database update conflict.");

        var problem = new ProblemDetails { Status = status, Title = title };
        problem.Extensions["code"] = code;
        if (exception is ValidationException validation)
        {
            problem.Extensions["errors"] = validation.Errors
                .GroupBy(x => JsonNamingPolicy.CamelCase.ConvertName(x.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage).ToArray());
        }

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem
        });
    }
}
