using CEARCS.Application.Features.Admin.Implementation;
using CEARCS.Application.Features.Admin.Interfaces;
using CEARCS.Application.Features.Alerts.Implementation;
using CEARCS.Application.Features.Alerts.Interfaces;
using CEARCS.Application.Features.Audit.Implementation;
using CEARCS.Application.Features.Audit.Interfaces;
using CEARCS.Application.Features.Auth.Implementation;
using CEARCS.Application.Features.Auth.Interfaces;
using CEARCS.Application.Features.DeviceTokens.Implementation;
using CEARCS.Application.Features.DeviceTokens.Interfaces;
using CEARCS.Application.Features.MatricRecords.Implementation;
using CEARCS.Application.Features.MatricRecords.Interfaces;
using CEARCS.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CEARCS.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITelegramLinkingService, TelegramLinkingService>();
        services.AddScoped<IAdminAuthService, AdminAuthService>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<IAdminBroadcastService, AdminBroadcastService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        // INotificationService is registered in Infrastructure (uses Firebase + Telegram)
        services.AddScoped<AlertClusteringService>();
        services.AddScoped<ICampusBoundaryService, CampusBoundaryService>();
        services.AddScoped<IDeviceTokenService, DeviceTokenService>();
        services.AddScoped<IMatricRecordService, MatricRecordService>();
        services.AddScoped<IAuditService, AuditService>();

        return services;
    }
}
