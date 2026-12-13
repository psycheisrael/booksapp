using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Shelved.Web.Data;
using Shelved.Web.Infrastructure;
using Shelved.Web.Models.Entities;
using Shelved.Web.Services;

// Bootstrap logger catches anything that goes wrong before the host is built.
Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // ---- Data -------------------------------------------------------------
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
    builder.Services.AddDbContext<ApplicationDbContext>(o =>
        o.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

    // ---- Identity (users table = AspNetUsers) -----------------------------
    builder.Services
        .AddIdentity<ApplicationUser, IdentityRole>(o =>
        {
            o.User.RequireUniqueEmail = true;
            o.Password.RequiredLength = 8;
            o.Password.RequireNonAlphanumeric = false;
            o.Lockout.MaxFailedAccessAttempts = 5;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

    builder.Services.ConfigureApplicationCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.Cookie.HttpOnly = true;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

    // ---- App services ------------------------------------------------------
    builder.Services.AddScoped<IBookService, BookService>();
    builder.Services.AddScoped<IReviewService, ReviewService>();
    builder.Services.AddSingleton<IImageStorage, LocalImageStorage>();
    builder.Services.AddHttpClient<IOpenLibraryClient, OpenLibraryClient>(c =>
    {
        c.BaseAddress = new Uri(builder.Configuration["OpenLibrary:BaseUrl"] ?? "https://openlibrary.org/");
        c.Timeout = TimeSpan.FromSeconds(8);
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Shelved/1.0 (book review site)");
    });

    builder.Services.AddRateLimiter(o =>
    {
        o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        o.AddFixedWindowLimiter("openlibrary", w =>
        {
            w.PermitLimit = 30;
            w.Window = TimeSpan.FromMinutes(1);
        });
    });

    builder.Services.AddControllersWithViews();

    // ---- Hosting -------------------------------------------------------------
    builder.Services.AddDataProtection()
        .SetApplicationName("Shelved")
        .PersistKeysToDbContext<ApplicationDbContext>();
    builder.Services.AddHealthChecks().AddDbContextCheck<ApplicationDbContext>("database");
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        // Behind a cloud load balancer (AWS ALB, App Runner, Render…) the original scheme/IP arrive in X-Forwarded-* headers.
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.KnownNetworks.Clear();
        o.KnownProxies.Clear();
    });

    var app = builder.Build();

    if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        if (app.Configuration.GetValue<bool>("Database:SeedDemoData"))
            await DemoDataSeeder.SeedAsync(db, app.Logger);
    }

    // ---- Pipeline (order matters) -------------------------------------------
    app.UseForwardedHeaders();
    app.UseExceptionHandler("/error");             // unexpected errors -> logged + friendly 500 page
    if (!app.Environment.IsDevelopment()) app.UseHsts();
    app.UseStatusCodePagesWithReExecute("/status/{0}");
    app.UseMiddleware<DomainExceptionMiddleware>(); // NotFound/Forbidden exceptions -> 404/403

    if (!app.Configuration.GetValue<bool>("Hosting:BehindTlsProxy")) app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseSerilogRequestLogging();
    app.UseRouting();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHealthChecks("/health");
    app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Shelved failed to start");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
