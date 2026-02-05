using BookLibraryCleanArchitecture.Server.Contracts;
using BookLibraryCleanArchitecture.Server.Extensions;
using BookLibraryCleanArchitecture.Server.JwtFeatures;
using BookLibraryCleanArchitecture.Server.Services;
using BookLibraryCleanArchitecture.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using NLog;
using System.Text;
using BookLibraryCleanArchitecture.Domain.UserAggregate;
using BookLibraryCleanArchitecture.Server;
using BookLibraryCleanArchitecture.Application;
using NLog.Web;
using StackExchange.Redis;

namespace BookLibraryCleanArchitecture.Server;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        LogManager.Setup().LoadConfigurationFromFile(string.Concat(Directory.GetCurrentDirectory(), "NLog.config"));

        // Add services to the container.
        builder.Services.ConfigureCors();
        builder.Services.ConfigureProblemDetailsConfiguration();
        builder.Services.ConfigureSqlContext(builder.Configuration);
        builder.Services.ConfigureLoggerService();
        //builder.Services.AddStackExchangeRedisCache(options =>
        //{
        //    options.Configuration = "localhost:6379";
        //    options.ConfigurationOptions = new ConfigurationOptions()
        //    {
        //        AbortOnConnectFail = true,
        //        EndPoints = { options.Configuration }
        //    };
        //});
        //builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
        //    ConnectionMultiplexer.Connect("localhost:6379,allowAdmin=true"));

        var redisConnection = builder.Configuration["RedisConnection"] ?? "localhost:6379";

        builder.Services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
            // options.InstanceName = "myapp:"; // Optional prefix
            options.ConfigurationOptions = ConfigurationOptions.Parse(redisConnection);
        });

        builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
            ConnectionMultiplexer.Connect(redisConnection));

        builder.Services.AddIdentity<ApplicationUser, IdentityRole>(opt =>
        {
            opt.Password.RequiredLength = 7;
            opt.Password.RequireDigit = false;

            opt.User.RequireUniqueEmail = true;

            opt.Lockout.AllowedForNewUsers = true;
            opt.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(2);
            opt.Lockout.MaxFailedAccessAttempts = 3;
        })
            .AddPersistence()
            .AddDefaultTokenProviders();

        builder.Services.AddInfrastructure(builder.Configuration)
            .AddApplication()
            .AddPresentation();

        builder.Services.Configure<DataProtectionTokenProviderOptions>(opt =>
            opt.TokenLifespan = TimeSpan.FromHours(2));

        var jwtSettings = builder.Configuration.GetSection("JwtSettings");
        builder.Services.AddAuthentication(opt =>
        {
            opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        }).AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings["validIssuer"],
                ValidAudience = jwtSettings["validAudience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8
                    .GetBytes(jwtSettings.GetSection("securityKey").Value))
            };
        });

        builder.Services.AddScoped<JwtHandler>();


        builder.Services.AddControllers();
        // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.ConfigureSwaggerGen(setup =>
        {
            setup.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
            {
                Title = "BookLibraryCleanArchitectureServer",
                Version = "v1"
            });
        });
        builder.Services.AddMemoryCache();

        // NLog: Setup NLog for Dependency injection
        builder.Logging.ClearProviders();
        //builder.Logging.SetMinimumLevel(LogLevel.Debug);
        builder.Services.ConfigureNLog(builder.Configuration);
        builder.Host.UseNLog();

        var app = builder.Build();
        app.UseRouting();
        app.UseDefaultFiles();
        app.UseStaticFiles();

        // Configure the HTTP request pipeline.
        //if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "Books API v1");
                //c.RoutePrefix = "swagger";

            });

            app.UseDeveloperExceptionPage();
        }

        app.UseHttpsRedirection();

        app.UseCors("CorsPolicy");
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();

        app.MapFallbackToFile("/index.html");

        app.Run();
    }

}