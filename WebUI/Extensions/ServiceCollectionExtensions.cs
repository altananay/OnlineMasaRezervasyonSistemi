using System.Globalization;
using System.Security.Claims;
using System.Text;
using Business.Abstract;
using Business.Concrete;
using Business.Configuration;
using Core.Security.Hashing;
using Core.Security.Jwt;
using DataAccess.Abstract;
using DataAccess.Concrete.EntityFramework;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WebUI.Authorization;
using WebUI.Security;

namespace WebUI.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddDataAccess(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            string connectionString = configuration.GetConnectionString("SqlServer")
                ?? throw new InvalidOperationException(
                    "Connection string 'SqlServer' is not configured.\n" +
                    "In development, set it with:\n" +
                    "  dotnet user-secrets set \"ConnectionStrings:SqlServer\" " +
                    "\"Server=localhost,1433;Database=MasaRezervasyon;User Id=sa;Password=<.env password>;" +
                    "TrustServerCertificate=True;Encrypt=True\" --project WebUI\n" +
                    "In production, set the ConnectionStrings__SqlServer environment variable.\n" +
                    "Note: User Secrets are only loaded when ASPNETCORE_ENVIRONMENT=Development. " +
                    "Run `dotnet run --project WebUI` from the repository root so launchSettings.json " +
                    "applies, or set the variable yourself.");

            services.AddDbContext<ReservationDbContext>(options => options.UseSqlServer(connectionString));

            services.AddScoped<IOfficeDal, EfOfficeDal>();
            services.AddScoped<IDepartmentDal, EfDepartmentDal>();
            services.AddScoped<IRoleDal, EfRoleDal>();
            services.AddScoped<IStatusDal, EfStatusDal>();
            services.AddScoped<ITableDal, EfTableDal>();
            services.AddScoped<IUserDal, EfUserDal>();
            services.AddScoped<IReservationDal, EfReservationDal>();
            services.AddScoped<IReservationParticipantDal, EfReservationParticipantDal>();
            services.AddScoped<IRefreshTokenDal, EfRefreshTokenDal>();

            return services;
        }

        public static IServiceCollection AddBusiness(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.Configure<RegistrationOptions>(
                configuration.GetSection(RegistrationOptions.SectionName));

            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
            services.AddSingleton<ITokenHelper, JwtTokenHelper>();

            services.AddScoped<IOfficeService, OfficeManager>();
            services.AddScoped<IDepartmentService, DepartmentManager>();
            services.AddScoped<IStatusService, StatusManager>();
            services.AddScoped<ITableService, TableManager>();
            services.AddScoped<IUserService, UserManager>();
            services.AddScoped<IReservationService, ReservationManager>();
            services.AddScoped<IAuthService, AuthManager>();

            // Validators are resolved from DI so the ones with dependencies
            // (RegisterValidator, ReservationRequestValidator) get them injected.
            services.AddValidatorsFromAssemblyContaining<Business.ValidationRules.TableValidator>(
                ServiceLifetime.Scoped);

            return services;
        }

        public static IServiceCollection AddJwtCookieAuthentication(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            IConfigurationSection section = configuration.GetSection(JwtOptions.SectionName);
            services.Configure<JwtOptions>(section);

            JwtOptions options = section.Get<JwtOptions>()
                ?? throw new InvalidOperationException("The 'Jwt' configuration section is missing.");

            if (string.IsNullOrWhiteSpace(options.SigningKey) || options.SigningKey.Length < 32)
            {
                throw new InvalidOperationException(
                    "Jwt:SigningKey must be configured with at least 32 characters. Set it through " +
                    "User Secrets in development or the Jwt__SigningKey environment variable.");
            }

            services.AddSingleton<AuthCookieManager>();
            services.AddScoped<IAuthorizationHandler, ReservationOwnerHandler>();

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(bearer =>
                {
                    bearer.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = options.Issuer,
                        ValidateAudience = true,
                        ValidAudience = options.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(options.SigningKey)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromSeconds(30),
                        RoleClaimType = ClaimTypes.Role,
                        NameClaimType = ClaimTypes.Name
                    };

                    bearer.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            context.Token = AuthCookieManager.ReadAccessToken(context.HttpContext);
                            return Task.CompletedTask;
                        },

                        // A revoked session must stop working before its access token
                        // expires, so the version claim is checked against the database.
                        OnTokenValidated = async context =>
                        {
                            ClaimsPrincipal principal = context.Principal!;
                            int? userId = principal.GetUserId();
                            string? version = principal.FindFirstValue(JwtTokenHelper.TokenVersionClaim);

                            if (userId is null
                                || !int.TryParse(version, CultureInfo.InvariantCulture, out int tokenVersion))
                            {
                                context.Fail("The token is missing required claims.");
                                return;
                            }

                            IAuthService authService =
                                context.HttpContext.RequestServices.GetRequiredService<IAuthService>();

                            if (!await authService.IsTokenVersionCurrentAsync(userId.Value, tokenVersion))
                            {
                                context.Fail("The token has been revoked.");
                            }
                        },

                        // Browser navigation expects a redirect, not a bare 401 body.
                        OnChallenge = context =>
                        {
                            if (WantsHtml(context.Request))
                            {
                                context.HandleResponse();
                                context.Response.Redirect(
                                    $"/Account/Login?returnUrl={Uri.EscapeDataString(context.Request.Path + context.Request.QueryString)}");
                            }

                            return Task.CompletedTask;
                        },

                        OnForbidden = context =>
                        {
                            if (WantsHtml(context.Request))
                            {
                                context.Response.Redirect("/Account/AccessDenied");
                            }

                            return Task.CompletedTask;
                        }
                    };
                });

            services.AddAuthorizationBuilder()
                .AddPolicy(AuthPolicies.ReservationOwner, policy =>
                    policy.AddRequirements(new ReservationOwnerRequirement()));

            return services;
        }

        public static IServiceCollection AddAppLocalization(this IServiceCollection services)
        {
            services.AddLocalization(options => options.ResourcesPath = "Resources");

            services.Configure<RequestLocalizationOptions>(options =>
            {
                CultureInfo[] supported = [new("tr-TR"), new("en-US")];

                options.DefaultRequestCulture = new RequestCulture("tr-TR");
                options.SupportedCultures = supported;
                options.SupportedUICultures = supported;

                // The picker in the navbar writes the culture cookie, so it must win
                // over the browser's Accept-Language header.
                options.RequestCultureProviders =
                [
                    new CookieRequestCultureProvider(),
                    new AcceptLanguageHeaderRequestCultureProvider()
                ];
            });

            return services;
        }

        private static bool WantsHtml(HttpRequest request)
        {
            return !string.Equals(
                request.Headers.XRequestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
        }
    }
}
