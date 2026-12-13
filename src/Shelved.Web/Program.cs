using Microsoft.AspNetCore.RateLimiting;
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

    var app = builder.Build();

    if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
    }

    // ---- Pipeline (order matters) -------------------------------------------
    app.UseExceptionHandler("/error");             // unexpected errors -> logged + friendly 500 page
    if (!app.Environment.IsDevelopment()) app.UseHsts();
    app.UseStatusCodePagesWithReExecute("/status/{0}");
    app.UseMiddleware<DomainExceptionMiddleware>(); // NotFound/Forbidden exceptions -> 404/403

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseSerilogRequestLogging();
    app.UseRouting();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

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
