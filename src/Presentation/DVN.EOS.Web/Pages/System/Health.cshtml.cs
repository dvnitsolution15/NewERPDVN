using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace DVN.EOS.Web.Pages.System;

[Authorize]
public class HealthModel(
    EosDbContext db,
    ICurrentUserService currentUser,
    IWebHostEnvironment env) : PageModel
{
    public bool DbConnected { get; private set; }
    public string? DbError { get; private set; }
    public int DbResponseMs { get; private set; }
    public int TableCount { get; private set; }
    public int TenantCount { get; private set; }
    public int UserCount { get; private set; }
    public string Environment { get; private set; } = "";
    public DateTimeOffset StartTime { get; private set; }
    public int UptimeHours { get; private set; }
    public List<SchemaStatRow> SchemaStats { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Environment = env.EnvironmentName;
        StartTime = DateTimeOffset.UtcNow.AddHours(-1); // approximate
        UptimeHours = 1;

        // Test DB connection
        var sw = Stopwatch.StartNew();
        try
        {
            DbConnected = await db.Database.CanConnectAsync();
            sw.Stop();
            DbResponseMs = (int)sw.ElapsedMilliseconds;

            if (DbConnected)
            {
                TenantCount = await db.Tenants.CountAsync();
                UserCount = await db.Users.CountAsync();

                SchemaStats = await db.Database.SqlQueryRaw<SchemaStatRow>(@"
                    SELECT s.name AS SchemaName, COUNT(t.name) AS TableCount
                    FROM sys.tables t
                    JOIN sys.schemas s ON t.schema_id = s.schema_id
                    GROUP BY s.name
                    ORDER BY s.name").ToListAsync();

                TableCount = SchemaStats.Sum(s => s.TableCount);
            }
        }
        catch (Exception ex)
        {
            DbConnected = false;
            DbError = ex.Message;
        }
    }
}

public class SchemaStatRow
{
    public string SchemaName { get; set; } = "";
    public int TableCount { get; set; }
}
