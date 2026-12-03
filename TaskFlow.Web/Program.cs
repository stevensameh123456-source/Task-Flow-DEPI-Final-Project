
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data;
using TaskFlow.Data.Context;
using TaskFlow.Data.Identity;
using TaskFlow.Services.Common.Abstractions;
using TaskFlow.Services.DependencyInjection;
using TaskFlow.Web.Hubs;
using TaskFlow.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ---------- Database ----------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? throw new InvalidOperationException("The connection string 'DefaultConnection' is missing.");

var uploadsFolder = Path.Combine(
    builder.Environment.ContentRootPath,
    builder.Configuration["Storage:UploadsFolder"] ?? "App_Data/uploads");

builder.Services.AddTaskFlowData(connectionString, uploadsFolder);
builder.Services.AddScoped<IAuditLogger, TaskFlow.Web.Infrastructure.EfAuditLogger>();

// ---------- Login (ASP.NET Core Identity) ----------
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 6;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;
});

// ---------- Business services ----------
builder.Services.AddSingleton<ITaskChangeNotifier, SignalRTaskChangeNotifier>();
builder.Services.AddSingleton<INotificationNotifier, SignalRNotificationNotifier>();
builder.Services.AddTaskFlowServices();
builder.Services.AddScoped<UserOverviewService>();

builder.Services.AddSignalR();

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AuthorizeFilter());
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add<ServiceExceptionFilter>();
});

var app = builder.Build();

// ---------- Create database + Super Admin + demo data ----------
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // ---------- Database Connection Diagnostics ----------
        var connection = db.Database.GetDbConnection();

        logger.LogInformation(
            "Connected SQL Server: {Server}, Database: {Database}",
            connection.DataSource,
            connection.Database
        );

        // ---------- Create Database ----------
        var created = await db.Database.EnsureCreatedAsync();

        logger.LogInformation(
            "EnsureCreated result: {Created}",
            created
        );

        // ---------- Create platform roles ----------
        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var roleName in new[] { "SuperAdmin", "HR" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var createRole = await roleManager.CreateAsync(
                    new IdentityRole(roleName)
                );

                if (!createRole.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create {roleName} role: " +
                        string.Join("; ",
                            createRole.Errors.Select(e => e.Description))
                    );
                }
            }
        }

        // ---------- Create or find Super Admin account ----------
        var superAdminEmail = builder.Configuration["SuperAdmin:Email"];

        if (!string.IsNullOrWhiteSpace(superAdminEmail))
        {
            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var superAdmin = await userManager.FindByEmailAsync(superAdminEmail);

            // Create account if it does not exist
            if (superAdmin == null)
            {
                superAdmin = new ApplicationUser
                {
                    UserName = superAdminEmail,
                    Email = superAdminEmail,
                    FullName = "TaskFlow Super Admin",
                    JobRole = TaskFlow.Data.Entities.JobRole.SystemAdministrator,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(
                    superAdmin,
                    "Admin@123"
                );

                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Could not create SuperAdmin account: " +
                        string.Join("; ",
                            createResult.Errors.Select(e => e.Description))
                    );
                }

                logger.LogInformation(
                    "SuperAdmin account created successfully."
                );
            }

            // Assign SuperAdmin role
            if (!await userManager.IsInRoleAsync(superAdmin, "SuperAdmin"))
            {
                var roleResult = await userManager.AddToRoleAsync(
                    superAdmin,
                    "SuperAdmin"
                );

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Could not assign SuperAdmin role: " +
                        string.Join("; ",
                            roleResult.Errors.Select(e => e.Description))
                    );
                }
            }

            // Set system administrator job title
            if (superAdmin.JobRole !=
                TaskFlow.Data.Entities.JobRole.SystemAdministrator)
            {
                superAdmin.JobRole =
                    TaskFlow.Data.Entities.JobRole.SystemAdministrator;

                var updateResult = await userManager.UpdateAsync(superAdmin);

                if (!updateResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Could not update SuperAdmin account: " +
                        string.Join("; ",
                            updateResult.Errors.Select(e => e.Description))
                    );
                }
            }

            logger.LogInformation(
                "SuperAdmin account is configured for {Email}",
                superAdminEmail
            );
        }
        else
        {
            logger.LogWarning(
                "SuperAdmin email is missing from configuration."
            );
        }

        // ---------- Demo data ----------
        if (app.Environment.IsDevelopment() ||
            builder.Configuration.GetValue<bool>("Seed:DemoData"))
        {
            await DemoDataSeeder.SeedAsync(scope.ServiceProvider, logger);
        }

        logger.LogInformation(
            "Database initialization completed successfully."
        );
    }
    catch (Exception ex)
    {
        logger.LogCritical(
            ex,
            "Database initialization failed: {Error}",
            ex.Message
        );

        // Stop application and expose the actual startup error
        throw;
    }
}

// ---------- HTTP Pipeline ----------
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

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<KanbanHub>("/kanbanHub");
app.MapHub<NotificationHub>("/notificationHub");

app.Run();
