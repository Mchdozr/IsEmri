using IsEmri.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace IsEmri.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<NotificationService>();
        services.AddScoped<PaymentService>();
        services.AddScoped<MatchingService>();
        services.AddScoped<RiskService>();
        services.AddScoped<WorkOrderService>();
        services.AddScoped<AdminService>();
        services.AddScoped<ChatService>();
        services.AddScoped<ReviewService>();
        services.AddScoped<PayoutService>();
        services.AddScoped<CraftsmanService>();
        services.AddScoped<BusinessService>();
        return services;
    }
}
