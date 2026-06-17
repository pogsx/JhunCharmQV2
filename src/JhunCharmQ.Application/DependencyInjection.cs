using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using JhunCharmQ.Application.Common.Behaviors;
using JhunCharmQ.Application.Fairness;

namespace JhunCharmQ.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly);
        services.AddSingleton<IFairnessService, FairnessService>();

        return services;
    }
}
