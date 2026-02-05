using BookLibraryCleanArchitecture.Application.Behaviors;
using BookLibraryCleanArchitecture.Application.Services;
using BookLibraryCleanArchitecture.Domain.Contracts.Services;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace BookLibraryCleanArchitecture.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddMediatR(configuration => configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
            services.AddSingleton<ICacheService, CacheService>();
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(RequestPerformanceBehaviour<,>));
            return services;
        }
    }
}
