using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace CEARCS.Web.RateLimiting;

public static class RateLimitingExtensions
{
    public const string StudentLoginPolicy = "StudentLogin";
    public const string AdminLoginPolicy = "AdminLogin";
    public const string AlertCreationPolicy = "AlertCreation";

    public static IServiceCollection AddCearcsRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Student login: 5 requests per minute per IP
            options.AddFixedWindowLimiter(StudentLoginPolicy, opt =>
            {
                opt.PermitLimit = 5;
                opt.Window = TimeSpan.FromMinutes(1);
                opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                opt.QueueLimit = 0;
            });

            // Admin login: 5 requests per minute per IP
            options.AddFixedWindowLimiter(AdminLoginPolicy, opt =>
            {
                opt.PermitLimit = 5;
                opt.Window = TimeSpan.FromMinutes(1);
                opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                opt.QueueLimit = 0;
            });

            // Alert creation: 10 requests per minute per IP
            options.AddFixedWindowLimiter(AlertCreationPolicy, opt =>
            {
                opt.PermitLimit = 10;
                opt.Window = TimeSpan.FromMinutes(1);
                opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                opt.QueueLimit = 0;
            });

            // Return a JSON body on 429
            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.ContentType = "application/json";
                await context.HttpContext.Response.WriteAsync(
                    """{"success":false,"message":"Too many requests. Please try again later."}""",
                    cancellationToken: token);
            };
        });

        return services;
    }
}
