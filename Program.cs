using GroupProject325.Authorization;
using GroupProject325.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using GroupProject325.Services;
using MongoDB.Driver;
using MongoDB.Bson;

// Load environment variables from .env file (if present)
DotNetEnv.Env.Load();

// Setup MongoDB for shared database access
var builder = WebApplication.CreateBuilder(args);
var mongoUri = Environment.GetEnvironmentVariable("MONGODB_URI");
var mongoDatabaseName = Environment.GetEnvironmentVariable("MONGODB_DATABASE");

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<LiveNotifications>();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<IMongoClient>(new MongoClient(mongoUri));
builder.Services.AddSingleton(serviceProvider =>
{
	var client = serviceProvider.GetRequiredService<IMongoClient>();
	return client.GetDatabase(mongoDatabaseName);
});
builder.Services.AddSingleton<MongoService>();
builder.Services.AddDbContext<LedgerContext>(options => // Remove after finishing migration to mongo db
		options.UseSqlite(builder.Configuration.GetConnectionString("LedgerContext")));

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
	// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
	app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();

app.MapControllerRoute(
		name: "default",
		pattern: "{controller=Home}/{action=Index}/{id?}")
		.WithStaticAssets();
app.MapControllers();
app.MapRazorComponents<GroupProject325.Components.App>().AddInteractiveServerRenderMode();

app.Run();

public partial class Program { }