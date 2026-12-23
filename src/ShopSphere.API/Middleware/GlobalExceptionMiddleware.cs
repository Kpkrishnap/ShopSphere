using System.Net;
using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShopSphere.Application.Common.Exceptions;
using ShopSphere.Application.Common.Models;
using ShopSphere.Domain.Exceptions;

namespace ShopSphere.API.Middleware;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger,
    IHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var traceId = context.TraceIdentifier;
        var (statusCode, message, errors) = exception switch
        {
            AppValidationException validationEx => (
                validationEx.StatusCode,
                validationEx.Message,
                validationEx.Errors),
            ValidationException fluentEx => (
                StatusCodes.Status400BadRequest,
                "One or more validation errors occurred.",
                fluentEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())
                    as IReadOnlyDictionary<string, string[]>),
            AppException appEx => (
                appEx.StatusCode,
                appEx.Message,
                null),
            DomainException domainEx => (
                StatusCodes.Status400BadRequest,
                domainEx.Message,
                null),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "The resource was modified by another request. Please refresh and try again.",
                null),
            _ => (
                (int)HttpStatusCode.InternalServerError,
                environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred. Please try again later.",
                null)
        };

        if (statusCode >= 500)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}. TraceId: {TraceId}",
                context.Request.Method, context.Request.Path, traceId);
        }
        else
        {
            logger.LogWarning("Handled exception ({StatusCode}) for {Method} {Path}: {Message}. TraceId: {TraceId}",
                statusCode, context.Request.Method, context.Request.Path, exception.Message, traceId);
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var payload = ApiResponse<object>.Fail(message, errors, traceId);
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}

