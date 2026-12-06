using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using TaskFlow.Data.Context;
using TaskFlow.Data.Entities;
using TaskFlow.Services.Activity;
using TaskFlow.Services.Boards;
using TaskFlow.Services.Projects;
using TaskFlow.Services.Security;
using TaskFlow.Services.Tasks;
<<<<<<< HEAD
using TaskFlow.Services.Tasks.Checklists;
using TaskFlow.Services.Tasks.Comments;
using TaskFlow.Services.Tasks.Subtasks;
using TaskFlow.Services.Tasks.Labels;
using TaskFlow.Services.Notifications;
using TaskFlow.Services.Activity;
using TaskFlow.Services.Tasks.TimeTracking;
using TaskFlow.Services.Tasks.Search;
using TaskFlow.Services.Tasks.Duplication;
using TaskFlow.Services.Teams;
using TaskFlow.Services.Workspaces;
using TaskFlow.Services.Tasks.Assignments;
using TaskFlow.Services.Reporting;
using TaskFlow.Web.Security;
using TaskFlow.Web.Health;
=======
using TaskFlow.Services.Tasks.Assignments;
using TaskFlow.Services.Tasks.Checklists;
using TaskFlow.Services.Tasks.Comments;
using TaskFlow.Services.Tasks.Duplication;
using TaskFlow.Services.Tasks.Labels;
using TaskFlow.Services.Tasks.Search;
using TaskFlow.Services.Tasks.Subtasks;
using TaskFlow.Services.Tasks.TimeTracking;
using TaskFlow.Services.Teams;
using TaskFlow.Services.Workspaces;
>>>>>>> other-repo/feature/ai-workspace-builder

namespace TaskFlow.Web
{
    public class Program
    {
        public static async System.Threading.Tasks.Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var dataProtectionBuilder = builder.Services
                .AddDataProtection()
                .SetApplicationName("TaskFlow");

            var keyRingPath = builder.Configuration["DataProtection:KeyRingPath"];
            if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(keyRingPath))
            {
                throw new InvalidOperationException(
                    "DataProtection:KeyRingPath must be configured outside Development.");
            }

            if (!string.IsNullOrWhiteSpace(keyRingPath))
            {
                dataProtectionBuilder.PersistKeysToFileSystem(new DirectoryInfo(keyRingPath));
            }

            builder.Services.AddSingleton<IWebhookSecretProtector, DataProtectionWebhookSecretProtector>();
            builder.Services.AddScoped<IWorkspaceService, WorkspaceService>();
            builder.Services.AddScoped<IActivityLogService, ActivityLogService>();
            builder.Services.AddScoped<ITeamService, TeamService>();
            builder.Services.AddScoped<IProjectService, ProjectService>();
<<<<<<< HEAD
             builder.Services.AddScoped<IProjectMemberService, ProjectMemberService>();
           
            builder.Services.AddScoped<IBoardService, BoardService>();
            builder.Services.AddScoped<ITaskService, TaskService>();
             builder.Services.AddScoped<IChecklistService, ChecklistService>();
             builder.Services.AddScoped<ITaskCommentService, TaskCommentService>();
             builder.Services.AddScoped<ISubtaskService, SubtaskService>();
             builder.Services.AddScoped<ILabelService, LabelService>();
             builder.Services.AddScoped<INotificationService, NotificationService>();
             builder.Services.AddScoped<ActivityRecorder>();
             builder.Services.AddScoped<ITimeTrackingService, TimeTrackingService>();
             builder.Services.AddScoped<ITaskSearchService, TaskSearchService>();
             builder.Services.AddScoped<ITaskDuplicationService, TaskDuplicationService>();
            builder.Services.AddScoped<ITaskAssignmentService, TaskAssignmentService>();
             builder.Services.AddScoped<IReportingService, ReportingService>();
            builder.Services.AddHostedService<DueDateNotificationWorker>();
             builder.Services.AddRateLimiter(options =>
             {
                 options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                 options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                     RateLimitPartition.GetFixedWindowLimiter(
                         context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                         _ => new FixedWindowRateLimiterOptions
                         {
                             PermitLimit = 120,
                             Window = TimeSpan.FromMinutes(1),
                             QueueLimit = 0
                         }));
             });
=======
            builder.Services.AddScoped<IBoardService, BoardService>();
            builder.Services.AddScoped<ITaskService, TaskService>();
            builder.Services.AddScoped<ITaskAssignmentService, TaskAssignmentService>();
            builder.Services.AddScoped<ITaskCommentService, TaskCommentService>();
            builder.Services.AddScoped<IChecklistService, ChecklistService>();
            builder.Services.AddScoped<ISubtaskService, SubtaskService>();
            builder.Services.AddScoped<ILabelService, LabelService>();
            builder.Services.AddScoped<ITaskDuplicationService, TaskDuplicationService>();
            builder.Services.AddScoped<ITaskSearchService, TaskSearchService>();
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddScoped<ITimeTrackingService, TimeTrackingService>();
            builder.Services.AddScoped<ISavedFilterService, SavedFilterService>();
            builder.Services.AddHttpClient<TaskFlow.Services.AiBuilder.IWorkspaceAiPlannerService, TaskFlow.Services.AiBuilder.WorkspaceAiPlannerService>();
            builder.Services.AddScoped<TaskFlow.Services.AiBuilder.IWorkspaceAiProvisionerService, TaskFlow.Services.AiBuilder.WorkspaceAiProvisionerService>();

>>>>>>> other-repo/feature/ai-workspace-builder
            // Database Configuration
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection")
                ));
             builder.Services.AddHealthChecks()
                 .AddCheck<ApplicationDbHealthCheck>("database");

             if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("DefaultConnection")))
             {
                 throw new InvalidOperationException(
                     "ConnectionStrings:DefaultConnection must be configured.");
             }

            // ASP.NET Core Identity Configuration
            builder.Services
                .AddIdentity<ApplicationUser, IdentityRole>(options =>
                {
                    options.Password.RequiredLength = 8;
                    options.Password.RequireDigit = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.AllowedForNewUsers = true;
                     options.SignIn.RequireConfirmedAccount = false;
                })
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Home/AccessDenied";
                options.SlidingExpiration = true;
                 options.Cookie.HttpOnly = true;
                 options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                 options.Cookie.SameSite = SameSiteMode.Lax;
            });

            // Add MVC services
             builder.Services.AddControllersWithViews(options =>
             {
                 options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
             });
             builder.Services.AddAuthorization(options =>
             {
                 options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
                     .RequireAuthenticatedUser()
                     .Build();
             });

            var app = builder.Build();

            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await dbContext.Database.MigrateAsync();
            }

            // Configure HTTP request pipeline
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // Friendly pages for 404 and 403 responses that have no body.
            app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");

            app.UseHttpsRedirection();
             app.UseMiddleware<SecurityHeadersMiddleware>();
             app.UseRateLimiter();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseStaticFiles();

            app.MapHealthChecks("/health").AllowAnonymous();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}