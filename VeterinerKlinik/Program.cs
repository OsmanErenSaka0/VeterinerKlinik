using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Mcp;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// Bağımlılıkları (veritabanı, kimlik doğrulama ve MVC) servis konteynerine ekle.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Kimlik doğrulama, şifre politikası ve rol desteği yapılandırması.
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 3;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// /api uçlarına yetkisiz istek geldiğinde HTML yönlendirmesi yerine 401/403 durum kodu döndür.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IMcpTokenService, McpTokenService>();

// MCP istemcileri için Bearer/X-Api-Key doğrulama şemasını ve yetkilendirme politikasını kaydet.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpBearerAuthenticationHandler>(
        McpAuthDefaults.AuthenticationScheme, _ => { });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(McpAuthDefaults.PolicyName, policy =>
    {
        policy.AddAuthenticationSchemes(McpAuthDefaults.AuthenticationScheme);
        policy.RequireAuthenticatedUser();
    });

// Model Context Protocol (MCP) sunucusunu HTTP transport ve klinik araçlarıyla yapılandır.
builder.Services.AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.Stateless = true;
    })
    .AddAuthorizationFilters()
    .WithTools<KlinikMcpTools>();

builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IAsiTakvimiService, AsiTakvimiService>();
builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new FlexibleDecimalModelBinderProvider());
});

var app = builder.Build();

// Uygulama başlarken migration ve başlangıç verilerini (Seed Data) uygula.
using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

// HTTP istek hattını (middleware pipeline) yapılandır.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // Varsayılan HSTS süresi 30 gündür; üretim ortamına göre değiştirilebilir.
    app.UseHsts();
}

app.UseHttpsRedirection();
// Çalışma zamanında yüklenen kullanıcı fotoğraflarının (wwwroot/uploads) sunulması için gerekli.
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapMcp("/mcp")
   .RequireAuthorization(McpAuthDefaults.PolicyName);

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
