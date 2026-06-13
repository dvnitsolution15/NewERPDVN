using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using DVN.EOS.Web.Infrastructure.Services;
using DVN.EOS.Web.Middleware;
using FluentValidation;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QuestPDF.Infrastructure;
using Serilog;
using System.Text;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// ═══════════════════════════════════════════════════════════
// Serilog
// ═══════════════════════════════════════════════════════════
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithEnvironmentName()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}")
    .WriteTo.File("logs/dvn-eos-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

builder.Host.UseSerilog();

// ═══════════════════════════════════════════════════════════
// Database
// ═══════════════════════════════════════════════════════════
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<EosDbContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(30), errorNumbersToAdd: null);
        sqlOptions.CommandTimeout(60);
        sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "platform");
    }));

// ═══════════════════════════════════════════════════════════
// Authentication — Cookie (for Razor Pages) + JWT Bearer (for API)
// ═══════════════════════════════════════════════════════════
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key is not configured.");

builder.Services.AddAuthentication(options =>
{
    // Razor Pages use cookie by default; API controllers use JWT
    options.DefaultAuthenticateScheme = "CookieOrJwt";
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.LoginPath = "/auth/login";
    options.LogoutPath = "/auth/logout";
    options.AccessDeniedPath = "/auth/access-denied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.Name = "dvneos.auth";
    // Don't redirect API requests to login page — return 401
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
})
.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "dvn-eos",
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "dvn-eos",
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30)
    };
    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = ctx =>
        {
            Log.Warning("JWT auth failed: {Error}", ctx.Exception.Message);
            return Task.CompletedTask;
        }
    };
})
.AddPolicyScheme("CookieOrJwt", "Cookie or JWT", options =>
{
    // API requests use JWT; page requests use cookie
    options.ForwardDefaultSelector = ctx =>
    {
        string? authHeader = ctx.Request.Headers.Authorization;
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
            return JwtBearerDefaults.AuthenticationScheme;
        return CookieAuthenticationDefaults.AuthenticationScheme;
    };
});

builder.Services.AddAuthorization();

// MediatR is registered later with all BC assemblies — placeholder removed

// ═══════════════════════════════════════════════════════════
// FluentValidation — register validators from all assemblies
// ═══════════════════════════════════════════════════════════
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

// ═══════════════════════════════════════════════════════════
// Redis Cache
// ═══════════════════════════════════════════════════════════
var redisConn = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrEmpty(redisConn))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConn;
        options.InstanceName = "dvneos:";
    });
    // Also add StackExchange.Redis connection multiplexer for session storage
    builder.Services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(
        StackExchange.Redis.ConnectionMultiplexer.Connect(redisConn));
}
else
{
    builder.Services.AddDistributedMemoryCache();
}

// ═══════════════════════════════════════════════════════════
// Hangfire
// ═══════════════════════════════════════════════════════════
builder.Services.AddHangfire(cfg => cfg
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(connectionString, new SqlServerStorageOptions
    {
        CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
        SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
        QueuePollInterval = TimeSpan.Zero,
        UseRecommendedIsolationLevel = true,
        DisableGlobalLocks = true,
        SchemaName = "hangfire"
    }));

builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = 4;
    options.Queues = new[] { "critical", "default", "low" };
});

builder.Services.AddScoped<CommercialPdfService>();
builder.Services.AddScoped<PricingEngineService>();
builder.Services.AddScoped<DVN.EOS.Web.Infrastructure.Sales.SalesNumberService>();
builder.Services.AddScoped<DVN.EOS.Web.Infrastructure.Sales.DvnQuotationPdfService>();

// ═══════════════════════════════════════════════════════════
// Swagger / OpenAPI
// ═══════════════════════════════════════════════════════════
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "DVN-EOS API",
        Version = "v1",
        Description = "DVN Enterprise Operating System — REST API v1"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using Bearer scheme. Example: 'Bearer {token}'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// ═══════════════════════════════════════════════════════════
// Infrastructure Services
// ═══════════════════════════════════════════════════════════
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<ISequenceGenerator, SequenceGeneratorService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IDomainEventPublisher, DomainEventPublisher>();
builder.Services.AddSingleton<IDateTimeService, DateTimeService>();

// ── Notification stub (replace with real implementation later)
builder.Services.AddScoped<INotificationService, StubNotificationService>();

// ── IAM Repositories
builder.Services.AddScoped<DVN.EOS.IAM.Application.IUserRepository,
    DVN.EOS.Web.Infrastructure.Repositories.UserRepository>();
builder.Services.AddScoped<DVN.EOS.IAM.Application.IRoleRepository,
    DVN.EOS.Web.Infrastructure.Repositories.RoleRepository>();
builder.Services.AddScoped<DVN.EOS.IAM.Application.IPermissionRepository,
    DVN.EOS.Web.Infrastructure.Repositories.PermissionRepository>();

// ── PLM Repositories (DVN Design Master)
builder.Services.AddScoped<DVN.EOS.PLM.Application.IDesignMasterRepository,
    DVN.EOS.Web.Infrastructure.Repositories.DesignMasterRepository>();

// ── Commercial Repositories
builder.Services.AddScoped<DVN.EOS.Commercial.Application.IRFQRepository,
    DVN.EOS.Web.Infrastructure.Repositories.RFQRepository>();
builder.Services.AddScoped<DVN.EOS.Commercial.Application.IQuotationRepository,
    DVN.EOS.Web.Infrastructure.Repositories.QuotationRepository>();
builder.Services.AddScoped<DVN.EOS.Commercial.Application.IProformaInvoiceRepository,
    DVN.EOS.Web.Infrastructure.Repositories.ProformaInvoiceRepository>();
builder.Services.AddScoped<DVN.EOS.Commercial.Application.ISalesOrderRepository,
    DVN.EOS.Web.Infrastructure.Repositories.SalesOrderRepository>();

// ── MES Repositories
builder.Services.AddScoped<DVN.EOS.MES.Application.IProductionOrderRepository,
    DVN.EOS.Web.Infrastructure.Repositories.ProductionOrderRepository>();
builder.Services.AddScoped<DVN.EOS.MES.Application.IRoutingRepository,
    DVN.EOS.Web.Infrastructure.Repositories.RoutingRepository>();

// ── Metal Accounting Repositories
builder.Services.AddScoped<DVN.EOS.MetalAccounting.Application.IMetalLedgerRepository,
    DVN.EOS.Web.Infrastructure.Repositories.MetalLedgerRepository>();
builder.Services.AddScoped<DVN.EOS.MetalAccounting.Application.IMetalFixingRepository,
    DVN.EOS.Web.Infrastructure.Repositories.MetalFixingRepository>();

// ── Costing Repository
builder.Services.AddScoped<DVN.EOS.Costing.Application.ICostingRepository,
    DVN.EOS.Web.Infrastructure.Repositories.CostingRepository>();

// ── Inventory Services (Phase 1)
builder.Services.AddScoped<DVN.EOS.Web.Infrastructure.Services.Inventory.ICostCeilingService,
    DVN.EOS.Web.Infrastructure.Services.Inventory.CostCeilingService>();
builder.Services.AddScoped<DVN.EOS.Web.Infrastructure.Services.Inventory.IStoneLedgerService,
    DVN.EOS.Web.Infrastructure.Services.Inventory.StoneLedgerService>();
builder.Services.AddScoped<DVN.EOS.Web.Infrastructure.Services.Inventory.IInventoryReceiptService,
    DVN.EOS.Web.Infrastructure.Services.Inventory.InventoryReceiptService>();
builder.Services.AddScoped<DVN.EOS.Web.Infrastructure.Services.Inventory.IInventoryAvailabilityService,
    DVN.EOS.Web.Infrastructure.Services.Inventory.InventoryAvailabilityService>();

// ── Workflow Engine (stub — routes to WorkflowInstance records)
builder.Services.AddScoped<IWorkflowEngine, DVN.EOS.Web.Infrastructure.Services.StubWorkflowEngine>();

// ── MediatR — register all handlers from all BC assemblies
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(
    typeof(Program).Assembly,
    typeof(DVN.EOS.SharedKernel.Application.ICommand).Assembly,
    typeof(DVN.EOS.IAM.Application.Commands.CreateUserCommand).Assembly,
    typeof(DVN.EOS.PLM.Application.IDesignMasterRepository).Assembly,
    typeof(DVN.EOS.Costing.Application.Commands.CreateCostingCommand).Assembly,
    typeof(DVN.EOS.Commercial.Application.Commands.CreateRFQCommand).Assembly,
    typeof(DVN.EOS.MES.Application.Commands.CreateProductionOrderCommand).Assembly,
    typeof(DVN.EOS.MetalAccounting.Application.Commands.PostMetalReceiptCommand).Assembly));

// ── WhatsApp CRM Module ──────────────────────────────────────
builder.Services.AddScoped<DVN.EOS.WhatsApp.Application.Services.IWhatsAppRepository,
    DVN.EOS.Web.Infrastructure.Services.WhatsAppRepository>();
builder.Services.AddScoped<DVN.EOS.WhatsApp.Application.Services.IWhatsAppSenderService,
    DVN.EOS.Web.Infrastructure.Services.WhatsAppSenderService>();
builder.Services.AddScoped<DVN.EOS.WhatsApp.Application.Services.IAIReplyService,
    DVN.EOS.Web.Infrastructure.Services.OpenAIReplyService>();
builder.Services.AddSingleton<DVN.EOS.Web.Infrastructure.Hubs.WhatsAppHubNotifier>();

// HTTP client for WhatsApp Meta API calls
builder.Services.AddHttpClient("WhatsApp", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

// SignalR for real-time WhatsApp chat
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
    options.MaximumReceiveMessageSize = 512 * 1024; // 512KB
});

// ═══════════════════════════════════════════════════════════
// MVC + Razor Pages + API
// ═══════════════════════════════════════════════════════════
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// ═══════════════════════════════════════════════════════════
// CORS
// ═══════════════════════════════════════════════════════════
builder.Services.AddCors(options =>
{
    options.AddPolicy("DvnEosPolicy", policy =>
    {
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? Array.Empty<string>();
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// ═══════════════════════════════════════════════════════════
// Build app
// ═══════════════════════════════════════════════════════════
var app = builder.Build();

// ═══════════════════════════════════════════════════════════
// Middleware pipeline
// ═══════════════════════════════════════════════════════════
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "DVN-EOS API v1");
        c.RoutePrefix = "swagger";
    });
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000}ms";
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors("DvnEosPolicy");
app.UseRouting();
app.UseAuthentication();
app.UseMiddleware<TenantMiddleware>();
app.UseAuthorization();

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireDashboardAuthFilter() }
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();
app.MapControllers();

// ── SignalR Hub for WhatsApp real-time chat ──────────────────
app.MapHub<DVN.EOS.Web.Infrastructure.Hubs.WhatsAppChatHub>("/hubs/whatsapp");

// Redirect root to Dashboard (authenticated) or Login
app.MapGet("/", context =>
{
    context.Response.Redirect(context.User.Identity?.IsAuthenticated == true
        ? "/Dashboard" : "/auth/login");
    return Task.CompletedTask;
});

// ═══════════════════════════════════════════════════════════
// Database auto-migration on startup (dev only)
// ═══════════════════════════════════════════════════════════
// Run database migration + seed on startup
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<EosDbContext>();
    var seedLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var seedConfig = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    await DVN.EOS.Web.Infrastructure.Persistence.DatabaseSeeder.SeedAsync(dbContext, seedConfig, seedLogger);
}

app.Run();
