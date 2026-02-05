using BookLibraryCleanArchitecture.Server.Contracts;
using BookLibraryCleanArchitecture.Server.Services;
using Hellang.Middleware.ProblemDetails;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NLog.Extensions.Logging;

namespace BookLibraryCleanArchitecture.Server.Extensions
{
    public static class ServiceExtensions
    {
        public static void ConfigureCors(this IServiceCollection services) =>
            services.AddCors(options =>
            {
                options.AddPolicy("CorsPolicy", builder =>
                    builder
                    .AllowAnyOrigin()                    
                    .AllowAnyMethod()
                    .AllowAnyHeader());
            });        

        public static void ConfigureLoggerService(this IServiceCollection services)
        {
            services.AddSingleton<ILoggerManager, LoggerManager>();
        }

        public static void ConfigureProblemDetailsConfiguration(this IServiceCollection services)
        {
            ProblemDetailsExtensions.AddProblemDetails(services);
            services.AddSingleton<IConfigureOptions<Hellang.Middleware.ProblemDetails.ProblemDetailsOptions>, ProblemDetailsConfiguration>();
        }

        /// <summary>
        /// Extension for adding NLog to the service collection.
        /// </summary>
        /// <param name="service"></param>
        /// <param name="config">Configuration that contains a NLog section</param>
        public static void ConfigureNLog(this IServiceCollection service, IConfiguration config)
        {
            //Register NLog configuration in NLogManager (extremely important. Logging will not work if done otherwise).
            NLog.LogManager.Configuration = new NLogLoggingConfiguration(config.GetSection("NLog"));
            service.AddLogging(builder =>
            {
                builder.ClearProviders();
                builder.SetMinimumLevel(LogLevel.Trace);
                builder.AddNLog(new NLogProviderOptions { ShutdownOnDispose = true });
            });
        }
    }
}
