using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using QestByQest.Application.Abstractions;
using QestByQest.Application.Commitments;
using QestByQest.Application.Dashboard;
using QestByQest.Application.Settings;

namespace QestByQest.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<ICommitmentService, CommitmentService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<ISettingsService, SettingsService>();
        return services;
    }
}
