using GroupProject325.Authorization;
using GroupProject325.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GroupProject325.Services;
using DnsClient.Protocol;

// Load environment variables from .env file (if present)
DotNetEnv.Env.Load();
var builder = WebApplication.CreateBuilder(args);
var dbDatabaseName = Environment.GetEnvironmentVariable("DB_DATABASE_NAME");
var databaseUrl = Environment.GetEnvironmentVariable("POSTGRES_CONNECTION_STRING");

// Render provides the listening port through PORT. Keep a useful default for local runs.
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<LiveNotifications>();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

// Replaces AddDbContext. Also registers a scoped LedgerContext, so remaining MVC controllers keep working.
// Remove after finishing migration to mongo db
builder.Services.AddDbContextFactory<LedgerContext>(
	options => options.UseSqlite(builder.Configuration.GetConnectionString("LedgerContext")),
	ServiceLifetime.Scoped);

// Blazor services
builder.Services.AddScoped<CurrentUserService>();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddDbContext<LedgerContext>(options =>
{ options.UseNpgsql(databaseUrl); });

// Auth Setup Options
var googleClientId = Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID")
		?? builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = Environment.GetEnvironmentVariable("GOOGLE_CLIENT_SECRET")
		?? builder.Configuration["Authentication:Google:ClientSecret"];

var authBuilder = builder.Services.AddAuthentication(options =>
{
	options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
}).AddCookie(options =>
{
	options.LoginPath = "/Account/Login";
	options.LogoutPath = "/Account/Logout";
	options.AccessDeniedPath = "/Account/AccessDenied";
});

if (!string.IsNullOrEmpty(googleClientId) && !string.IsNullOrEmpty(googleClientSecret))
{
	authBuilder.AddGoogle(GoogleDefaults.AuthenticationScheme, options =>
	{
		options.ClientId = googleClientId;
		options.ClientSecret = googleClientSecret;
		options.CallbackPath = "/signin-google";
	});
}

builder.Services.AddAuthorization();
builder.Services.AddScoped<IAuthorizationHandler, CampaignPermissionHandler>();

var app = builder.Build();

// Apply any pending migrations (creates the database if it doesn't exist)
using (var scope = app.Services.CreateScope())
{
	var db = scope.ServiceProvider.GetRequiredService<LedgerContext>();
	db.Database.Migrate();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Home/Error");
	app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapGet("/healthz", () => Results.Ok("Healthy")).AllowAnonymous();

app.MapStaticAssets();

// Blazor can't sign out cookies over SignalR, so deleting an account needs a real HTTP endpoint
app.MapGet("/account/logout", async (HttpContext ctx) =>
{
	await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
	return Results.Redirect("/");
});

app.MapControllerRoute(
		name: "default",
		pattern: "{controller=Home}/{action=Index}/{id?}")
		.WithStaticAssets();
app.MapControllers();
app.MapRazorComponents<GroupProject325.Components.App>().AddInteractiveServerRenderMode();

app.Run();

public partial class Program { }
