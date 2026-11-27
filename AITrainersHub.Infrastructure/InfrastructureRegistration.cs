using AITrainersHub.Domain.Models;
using AITrainersHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using huzcodes.Persistence.Interfaces.Repositories;
using AITrainersHub.Application.Interfaces;
using AITrainersHub.Infrastructure.Services;
using AITrainersHub.Infrastructure.Services.JobSync;
using AITrainersHub.Infrastructure.Services.JobSync.Scrapers;

namespace AITrainersHub.Infrastructure
{
    public static class InfrastructureRegistration
    {
        /// <summary>
        /// Adds the application's DbContext to the service collection with SQL Server configuration.
        /// </summary>
        public static void AddDbContext(this WebApplicationBuilder builder)
        {
            // 1) قاعدة البيانات
            // بافتراض SQL Server واسم الـ connection string "DefaultConnection" في appsettings.json - غيّرهم لو مختلفين عندك
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("AITrainerHubDB")));

            builder.Services.AddScoped<IAITrainerHubDbContext>(provider => provider.GetRequiredService<AppDbContext>());

            // Program.cs only invokes the existing AddDbContext/AddIdentity/
            // AddLimiter/AddCacheService helpers, so the job-sync registrations
            // are attached to the DbContext bootstrap path.
            builder.AddJobSync();
        }

        /// <summary>
        /// Registers the automated job-board scrapers, the synchronization
        /// service and the hosted background worker.
        /// </summary>
        public static void AddJobSync(this WebApplicationBuilder builder)
        {
            builder.Services.Configure<JobSyncOptions>(
                builder.Configuration.GetSection(JobSyncOptions.SectionName));

            builder.Services.AddSingleton<JobMetadataExtractor>();

            const string userAgent =
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
                "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36 AITrainersHubJobSync/1.0";

            builder.Services
                .AddHttpClient<IJobScraperStrategy, GreenhouseJobScraper>(
                    client => ConfigureJobScraperClient(client, userAgent));

            builder.Services
                .AddHttpClient<IJobScraperStrategy, AshbyJobScraper>(
                    client => ConfigureJobScraperClient(client, userAgent));

            builder.Services
                .AddHttpClient<IJobScraperStrategy, LeverJobScraper>(
                    client => ConfigureJobScraperClient(client, userAgent));

            builder.Services
                .AddHttpClient<IJobScraperStrategy, BraintrustJobScraper>(
                    client => ConfigureJobScraperClient(client, userAgent));

            builder.Services
                .AddHttpClient<IJobScraperStrategy, UniversalJsonJobScraper>(
                    client => ConfigureJobScraperClient(client, userAgent));

            builder.Services
                .AddHttpClient<IJobScraperStrategy, MercorJobScraper>(
                    client => ConfigureJobScraperClient(client, userAgent));

            builder.Services.AddScoped<IPlatformJobSyncService, PlatformJobSyncService>();
            builder.Services.AddHostedService<JobSyncBackgroundService>();
        }

        private static void ConfigureJobScraperClient(HttpClient client, string userAgent)
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
            client.DefaultRequestHeaders.Accept.ParseAdd(
                "application/json, text/html;q=0.9, */*;q=0.8");
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(
                "en-US,en;q=0.9,ar;q=0.8");
        }

        /// <summary>
        /// Adds ASP.NET Core Identity services to the service collection with custom password and sign-in options.
        /// </summary>
        public static void AddIdentity(this WebApplicationBuilder builder)
        {
            builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(option =>
            {
                option.Password.RequireDigit = true;
                option.Password.RequireLowercase = true;
                option.Password.RequireUppercase = true;
                option.Password.RequireNonAlphanumeric = true;
                option.Password.RequiredLength = 8;
                option.SignIn.RequireConfirmedEmail = false;
                option.SignIn.RequireConfirmedAccount = false;

                // Repeated failed sign-ins temporarily lock the account. The
                // lockout is cleared automatically after the window elapses.
                option.Lockout.AllowedForNewUsers = true;
                option.Lockout.MaxFailedAccessAttempts = 5;
                option.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();
        }
        /// <summary>
        /// Initializes the database by seeding data using the provided service provider.
        /// </summary>
        public static async Task InitializeDatabaseAsync(this IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var services = scope.ServiceProvider;

            try
            {
                var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
                var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
                var dbContext = services.GetRequiredService<AppDbContext>();

                await DbInitializer.DbInitializer.SeedDataAsync(userManager, roleManager, dbContext);
            }
            catch (Exception ex)
            {
                // في المشاريع الاحترافية يُفضل حقن ILogger وتسجيل الخطأ به بدلاً من Console
                Console.WriteLine($"An error occurred while seeding the database: {ex.Message}");
            }
        }
        /// <summary>
        /// Adds rate limiting policies to the application.
        /// </summary>
        public static void AddLimiter(this WebApplicationBuilder builder)
        {
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.AddPolicy("SuggestionsPolicy", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 3,
                            Window = TimeSpan.FromHours(1),
                            QueueLimit = 0
                        }));

                options.AddPolicy("ReviewsPolicy", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 5,
                            Window = TimeSpan.FromHours(1),
                            QueueLimit = 0
                        }));

                // Sign-in attempts are throttled per IP to slow down automated
                // password guessing while still leaving room for honest typos.
                options.AddPolicy("LoginPolicy", httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 10,
                            Window = TimeSpan.FromMinutes(5),
                            QueueLimit = 0
                        }));
            });
        }

        public static void AddCacheService(this WebApplicationBuilder builder)
        {
            // Shared hosting has no external Redis instance, so cached data is
            // stored in the process's own memory. IDistributedCache keeps the
            // MediatR caching and invalidation pipeline unchanged.
            builder.Services.AddDistributedMemoryCache();

            builder.Services.AddScoped<ICacheService, CacheService>();
        }
    }
    }