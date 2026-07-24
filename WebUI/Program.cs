using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.Options;
using WebUI.Extensions;
using WebUI.Infrastructure;
using WebUI.Security;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    // Local settings come from the repository's .env — the same file docker-compose
    // reads. Real environment variables still take precedence over it.
    builder.Configuration.AddRepositoryDotEnv(builder.Environment.ContentRootPath);
}

builder.Services.AddControllersWithViews()
    .AddViewLocalization()
    .AddDataAnnotationsLocalization();

builder.Services.AddDataAccess(builder.Configuration);
builder.Services.AddBusiness(builder.Configuration);
builder.Services.AddJwtCookieAuthentication(builder.Configuration, builder.Environment);
builder.Services.AddAppLocalization();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await app.Services.SeedDatabaseAsync();
}
else
{
    app.UseHsts();
}

// One exception handler for every environment, with a re-execute path. GlobalExceptionHandler
// runs first (it logs and maps the status code) and returns false, so the request is then
// re-executed against /Home/Error to render the themed page. Without the path an unhandled
// exception produced an empty response body.
app.UseExceptionHandler("/Home/Error");
app.UseStatusCodePagesWithReExecute("/Home/Error", "?statusCode={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRequestLocalization(app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value);

app.UseRouting();

// Must run before authentication so a token minted here is picked up by the JWT handler.
app.UseMiddleware<JwtRefreshMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

/// <summary>Exposed so WebApplicationFactory can bootstrap the app in integration tests.</summary>
public partial class Program;
