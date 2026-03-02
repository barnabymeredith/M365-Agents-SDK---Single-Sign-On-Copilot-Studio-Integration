using Microsoft.Agents.CopilotStudio.Client;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile(
        "appsettings.Local.json",
        optional: true,
        reloadOnChange: true
    );
}

// 1️⃣ AuthN + AuthZ + token acquisition
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;        // "Cookies"
    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;     // "OpenIdConnect"
})
.AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"))
.EnableTokenAcquisitionToCallDownstreamApi()
.AddInMemoryTokenCaches();

// Force auth code flow (fixes id_token issue)
builder.Services.Configure<OpenIdConnectOptions>(
    OpenIdConnectDefaults.AuthenticationScheme,
    options => options.ResponseType = "code");

builder.Services.AddAuthorization();

// 2️⃣ HttpClient (required by CopilotClient)
builder.Services.AddHttpClient();

// 3️⃣ MVC + Identity UI
builder.Services
    .AddControllersWithViews()
    .AddMicrosoftIdentityUI();

builder.Services.AddRazorPages();

// Reads CopilotStudioAgent:EnvironmentId + SchemaName
builder.Services.AddSingleton(sp =>
    new ConnectionSettings(
        builder.Configuration.GetSection("CopilotStudioAgent")));

// CopilotClient using delegated user token (via Microsoft.Identity.Web)
builder.Services.AddTransient<CopilotClient>(sp =>
{
    var settings = sp.GetRequiredService<ConnectionSettings>();
    var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
    var tokenAcquisition = sp.GetRequiredService<ITokenAcquisition>();
    var logger = sp.GetRequiredService<ILogger<CopilotClient>>();

    var scope = CopilotClient.ScopeFromSettings(settings);

    Task<string> TokenProvider(string _) =>
        tokenAcquisition.GetAccessTokenForUserAsync(
            new[] { scope },
            authenticationScheme: OpenIdConnectDefaults.AuthenticationScheme);

    return new CopilotClient(
        settings,
        httpClientFactory,
        TokenProvider,
        logger,
        httpClientName: null);
});

var app = builder.Build();

// 5️⃣ Middleware pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers(); // ✅ enables [HttpGet("/copilot/probe")] routes

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();