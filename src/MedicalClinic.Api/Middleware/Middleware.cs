using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using MedicalClinic.Core.Interfaces;
using MedicalClinic.Api.Hubs;
using System.Net;
using System.Text.Json;
using MedicalClinic.Api.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace MedicalClinic.Api.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        
        var response = exception switch
        {
            ArgumentNullException => new ApiResponseDto<object>
            {
                Success = false,
                Message = "Required parameter is missing",
                Errors = new List<string> { exception.Message }
            },
            ArgumentException => new ApiResponseDto<object>
            {
                Success = false,
                Message = "Invalid argument",
                Errors = new List<string> { exception.Message }
            },
            InvalidOperationException => new ApiResponseDto<object>
            {
                Success = false,
                Message = "Invalid operation",
                Errors = new List<string> { exception.Message }
            },
            UnauthorizedAccessException => new ApiResponseDto<object>
            {
                Success = false,
                Message = "Unauthorized access",
                Errors = new List<string> { exception.Message }
            },
            KeyNotFoundException => new ApiResponseDto<object>
            {
                Success = false,
                Message = "Resource not found",
                Errors = new List<string> { exception.Message }
            },
            _ => new ApiResponseDto<object>
            {
                Success = false,
                Message = "An internal server error occurred",
                Errors = new List<string> { exception.Message }
            }
        };

        context.Response.StatusCode = exception switch
        {
            ArgumentNullException => (int)HttpStatusCode.BadRequest,
            ArgumentException => (int)HttpStatusCode.BadRequest,
            InvalidOperationException => (int)HttpStatusCode.BadRequest,
            UnauthorizedAccessException => (int)HttpStatusCode.Unauthorized,
            KeyNotFoundException => (int)HttpStatusCode.NotFound,
            _ => (int)HttpStatusCode.InternalServerError
        };

        var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(jsonResponse);
    }
}

public class AuditLogMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditLogMiddleware> _logger;

    public AuditLogMiddleware(RequestDelegate next, ILogger<AuditLogMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var originalBodyStream = context.Response.Body;
        
        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        var startTime = DateTime.UtcNow;
        var ipAddress = context.Connection.RemoteIpAddress?.ToString();
        var userAgent = context.Request.Headers.UserAgent.ToString();
        var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        try
        {
            await _next(context);
        }
        catch
        {
            // Restore the real stream before the exception propagates, otherwise GlobalExceptionMiddleware
            // would write its JSON error into our disposed MemoryStream and the client would get an empty 500.
            context.Response.Body = originalBodyStream;
            throw;
        }

        var endTime = DateTime.UtcNow;
        var duration = endTime - startTime;

        responseBody.Seek(0, SeekOrigin.Begin);
        context.Response.Body = originalBodyStream;
        await responseBody.CopyToAsync(originalBodyStream);

        if (context.Response.StatusCode >= 400 || context.Request.Method != "GET")
        {
            _logger.LogInformation(
                "Audit: {Method} {Path} - Status: {StatusCode} - Duration: {Duration}ms - User: {UserId} - IP: {IpAddress}",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                duration.TotalMilliseconds,
                userId ?? "Anonymous",
                ipAddress
            );
        }
    }
}
