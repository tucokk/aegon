using System.Reflection;
using Aegon.Common.Application.Behaviors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Common.Application;

public static class ApplicationConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddApplication(Assembly[] assemblies)
        {
            if (!assemblies.Any()) return services;
            
            services.AddMediatR(config =>
            {
                config.RegisterServicesFromAssemblies(assemblies);

                // Outermost, so its span also covers the exceptions and the validation failures
                config.AddOpenBehavior(typeof(TracingPipelineBehavior<,>));
                config.AddOpenBehavior(typeof(ExceptionHandlingPipelineBehavior<,>));
                config.AddOpenBehavior(typeof(RequestLoggingPipelineBehavior<,>));
                config.AddOpenBehavior(typeof(ValidationPipelineBehavior<,>));
            });

            services.AddValidatorsFromAssemblies(assemblies, includeInternalTypes: true);

            return services;
        }
    }
}