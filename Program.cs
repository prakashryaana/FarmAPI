
using FarmAPI.Models;
using FarmAPI.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Models;
using MongoDB.Driver;
using System.IO;
using System.Security.Claims;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Text.Json;


namespace FarmAPI
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.Configure<FarmGrowDatabaseSettings>(
                builder.Configuration.GetSection("FarmGrowDatabase"));

            builder.Services.Configure<FileStoreSettings>(
                builder.Configuration.GetSection("FileStore"));

            builder.Services.Configure<PublicApiSettings>(
                builder.Configuration.GetSection("PublicApi"));

            builder.Services.AddSingleton<IMongoClient>(sp =>
            {
                var settings = sp.GetRequiredService<IOptions<FarmGrowDatabaseSettings>>().Value;
                return new MongoClient(settings.ConnectionString);
            });

            builder.Services.AddKeyedScoped<IMongoDatabase>("FarmGrowDB", (sp, key) =>
            {
                var settings = sp.GetRequiredService<IOptions<FarmGrowDatabaseSettings>>().Value;
                var client = sp.GetServices<IMongoClient>().First();  // FarmGrow client
                return client.GetDatabase(settings.DatabaseName);
            });

            builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

            builder.Services.AddScoped<OwnerService>();
            builder.Services.AddScoped<FarmService>();
            builder.Services.AddScoped<MaintainerService>();
            builder.Services.AddScoped<CropService>();
            builder.Services.AddScoped<ActivityService>();
            builder.Services.AddScoped<ObservationService>();
            builder.Services.AddScoped<CropMasterService>();
            builder.Services.AddScoped<FertilizerInventoryService>();
            builder.Services.AddScoped<FertilizerInventoryItemService>();
            builder.Services.AddScoped<DiseaseControlInventoryService>();
            builder.Services.AddScoped<DiseaseControlInventoryItemService>();
            builder.Services.AddScoped<FarmNoteService>();

            builder.Services.AddScoped<UserRepository>();
            builder.Services.AddScoped<JwtService>();
            builder.Services.AddScoped<MagicLinkRepository>();
            builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();

            builder.Services.Configure<AddressLoaderDatabaseSettings>(
                builder.Configuration.GetSection("AddressLoaderDatabase"));

            builder.Services.AddSingleton<IMongoClient>(sp =>
            {
                var settings = sp.GetRequiredService<IOptions<AddressLoaderDatabaseSettings>>().Value;
                var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);

                // LGD import speed boosters
                clientSettings.MaxConnectionPoolSize = 200;        // More concurrent batches
                clientSettings.MaxConnectionIdleTime = TimeSpan.FromMinutes(10);
                clientSettings.MaxConnectionLifeTime = TimeSpan.FromHours(1);
                clientSettings.WriteConcern = new WriteConcern(1, journal: false);  // Skip journal sync

                return new MongoClient(clientSettings);
            });

            builder.Services.AddKeyedScoped<IMongoDatabase>("AddressLoaderDB", (sp, key) =>
            {
                var settings = sp.GetRequiredService<IOptions<AddressLoaderDatabaseSettings>>().Value;
                var client = sp.GetServices<IMongoClient>().Last();  // LGD optimized client
                return client.GetDatabase(settings.DatabaseName);
            });

            builder.Services.AddScoped<IDatabaseFactory, DatabaseFactory>();

            builder.Services.AddScoped<LgdLocationService>();
            builder.Services.AddScoped<LgdImportService>();
            builder.Services.AddScoped<KarnatakaImportService>();
            builder.Services.AddScoped<KarnatakaLocationService>();

            var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()!;
            var key = Encoding.UTF8.GetBytes(jwt.Key);

            // Program.cs - Read JWT from COOKIE (not Authorization header)
            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new()
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],
                        ValidAudience = builder.Configuration["Jwt:Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
                    };

                    //THIS EXTRACTS FROM COOKIE (missing in your config)
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            context.Token = context.Request.Cookies["authToken"];
                            Console.WriteLine($"JWT COOKIE: {context.Token?.Substring(0, 20)}...");
                            return Task.CompletedTask;
                        },
                        OnTokenValidated = context =>
                        {
                            Console.WriteLine($"Token Validated: { context.Principal?.Identity?.Name}");
                            return Task.CompletedTask;
                        },
                        OnAuthenticationFailed = context =>
                        {
                            Console.WriteLine("JWT VALIDATION FAILED");
                            Console.WriteLine($"Cookie: {context.Request.Cookies["authToken"]?.Substring(0, 20)}...");
                            return Task.CompletedTask;
                        }
                    };
                });

            builder.Services.AddAuthorization();

            builder.Services.AddControllers()
                .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);

            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();

            // Configure Swagger to document the cookie-based scheme (browser will send the cookie)
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "EasyGrow Farm API",
                    Version = "v1",
                    Description = "Farm Traceability HTTP API"
                });

                c.EnableAnnotations();

                // Optional: Bearer for Swagger paste
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT"
                });
                c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Header,
                    Name = "X-API-Key",
                    Description = "B2B API key required for /api/public/* endpoints"
                });
                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    { 
                        new OpenApiSecurityScheme 
                        { 
                            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } 
                        }, Array.Empty<string>() 
                    }
                });
                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ApiKey" }
                        }, Array.Empty<string>()
                    }
                });
            });

            // Read origins from config
            var allowedOrigins = builder.Configuration
                .GetSection("Cors:AllowedOrigins")
                .Get<string[]>() ?? [];

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAngularApp", policy =>
                {
                    policy.WithOrigins(allowedOrigins)
                          .SetIsOriginAllowedToAllowWildcardSubdomains()
                          .AllowAnyMethod()
                          .AllowAnyHeader()
                          .AllowCredentials()
                          .WithExposedHeaders("Set-Cookie");  //Allow Set-Cookie
                });
            });

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddDistributedMemoryCache();   // provides IDistributedCache
            builder.Services.AddSession(options =>
            {
                options.Cookie.Name = ".FarmAPI.Session";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.None; // if using https + cross-site
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always; // https
                options.IdleTimeout = TimeSpan.FromMinutes(20);
            });

            builder.Services.AddScoped<Fido2Service>();
            builder.Services.AddScoped<PasswordHasher>();

            builder.Services.AddHsts(options =>
            {
                options.Preload = true;      // Allows browser preload list submission
                options.IncludeSubDomains = true;  // Applies to all subdomains
            });

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseHsts();
            }
            
            app.UseSession();
            app.UseCors("AllowAngularApp");
            app.UseHttpsRedirection();

            // Ensure authentication runs before serving Swagger UI / JSON so middleware can validate cookie
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseSwagger();
            app.UseSwaggerUI(c => {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "Farm API v1");
            });

            app.MapControllers();

            app.Run();
        }
    }
}
