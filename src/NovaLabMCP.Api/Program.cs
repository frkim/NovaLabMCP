using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Server;
using NovaLabMCP.Api;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 1_000_000);
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
var frontendOrigin = builder.Configuration.GetValue("NOVALABMCP_FRONTEND_ORIGIN", "http://localhost:3000")!;
string[] allowedMcpOrigins =
[
    frontendOrigin,
    .. (builder.Configuration["NOVALABMCP_MCP_ALLOWED_ORIGINS"] ?? string.Empty)
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(frontendOrigin)
        .AllowAnyHeader()
        .AllowAnyMethod()));

var demoAuthEnabled = builder.Configuration.GetValue<bool>("NOVALABMCP_DEMO_AUTH_ENABLED");
var settings = new SettingsStore(builder.Configuration.GetValue("NOVALABMCP_ALLOW_ANONYMOUS_READ", true));
var authority = builder.Configuration["NOVALABMCP_AUTHORITY"];
var audience = builder.Configuration["NOVALABMCP_AUDIENCE"];
var authScope = builder.Configuration["NOVALABMCP_SCOPE"];
if (demoAuthEnabled && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("Demo authentication is only permitted in the Development environment.");
}

if (!demoAuthEnabled)
{
    if (string.IsNullOrWhiteSpace(authority) || string.IsNullOrWhiteSpace(audience))
    {
        throw new InvalidOperationException("Configure Entra authority and audience before running outside demo mode.");
    }

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.Authority = authority;
            options.Audience = audience;
            options.RequireHttpsMetadata = true;
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                NameClaimType = "name",
                RoleClaimType = "roles"
            };
        });
}
builder.Services.AddAuthorization();

var store = new ScenarioStore();
// Anonymous readers must never see changes made by signed-in users.
var anonymousStore = new ScenarioStore();
var activity = new McpActivityBuffer(builder.Configuration.GetValue("NOVALABMCP_MCP_LOG_CAPACITY", 2000));
var mcpOperations = new Dictionary<string, List<McpOperation>>(StringComparer.Ordinal);
builder.Services.AddSingleton(store);
builder.Services.AddSingleton(activity);

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseRouting();
app.UseCors();
if (!demoAuthEnabled)
{
    app.UseAuthentication();
}
#pragma warning disable ASP0001 // The main app uses minimal endpoint mappings; UseEndpoints is only used by the isolated MCP app.
app.UseAuthorization();
#pragma warning restore ASP0001

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none'; object-src 'none'; base-uri 'self'";
    if (demoAuthEnabled)
    {
        var role = context.Request.Headers["X-Demo-Role"].FirstOrDefault();
        if (role is not ("DemoViewer" or "DemoEditor" or "DemoAdmin"))
        {
            role = "DemoViewer";
        }

        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "local-demo"), new Claim(ClaimTypes.Name, "Local demo user"), new Claim(ClaimTypes.Role, role)],
            "LocalDemo"));
    }

    await next();
});

app.MapOpenApi("/openapi/{documentName}.json");
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

var api = app.MapGroup("/api/v1");
if (!demoAuthEnabled)
{
    api.RequireAuthorization();
}

api.MapGet("/settings", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(settings.Get());
})
.AllowAnonymous()
.WithName("GetSettings")
.WithSummary("Returns the process-local public connection and theme defaults.");

api.MapPatch("/settings", async (HttpContext context) =>
{
    if (!Authorized(context.User, "DemoAdmin"))
    {
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    }

    try
    {
        var update = await context.Request.ReadFromJsonAsync<JsonObject>(context.RequestAborted);
        if (update is null || !settings.TryUpdate(update, out var updated))
        {
            return Results.BadRequest(new { error = "Provide anonymousConnectionEnabled as a boolean and/or defaultTheme as light, dark, or system." });
        }

        context.Response.Headers.CacheControl = "no-store";
        return Results.Ok(updated);
    }
    catch (JsonException)
    {
        return Results.BadRequest(new { error = "Request body must be a valid JSON object." });
    }
})
.WithName("UpdateSettings")
.WithSummary("Updates process-local settings; requires DemoAdmin.");

api.MapGet("/scenarios", () => Results.Ok(store.Scenarios()))
    .WithName("ListScenarios")
    .WithSummary("Lists available isolated demo scenarios.");

api.MapGet("/mcp/catalog/{capability}/{scenario}", (string capability, string scenario) =>
{
    if (!ScenarioStore.Entities.ContainsKey(scenario) || capability is not ("readonly" or "readwrite"))
    {
        return Results.NotFound();
    }

    var prefix = capability == "readonly" ? $"readonly_{(scenario == "projects" ? "pm" : scenario)}_" :
        $"readwrite_{(scenario == "projects" ? "pm" : scenario)}_";
    var tools = McpCatalog.Tools.Where(tool => tool.StartsWith(prefix, StringComparison.Ordinal)).ToArray();
    return Results.Ok(new { scenario, capability = capability.ToUpperInvariant(), tools });
})
.WithName("GetMcpCatalog")
.WithSummary("Returns the distinct MCP tool names registered for a capability endpoint.");

var listRecords = api.MapGet("/{scenario}/{entity}", (HttpContext context, string scenario, string entity) =>
{
    var readStore = SelectReadStore(context);
    if (readStore is null)
    {
        return DenyRecordRead(context);
    }

    try
    {
        var page = int.TryParse(context.Request.Query["page"], out var parsedPage) ? parsedPage : 1;
        var pageSize = int.TryParse(context.Request.Query["pageSize"], out var parsedSize) ? parsedSize : 10;
        var filter = context.Request.Query["filter"].FirstOrDefault();
        var filterBy = context.Request.Query["filterBy"].FirstOrDefault();
        return Results.Ok(readStore.List(scenario, entity, page, pageSize, context.Request.Query["q"], context.Request.Query["sort"],
            context.Request.Query["order"], filterBy, filter));
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound();
    }
    catch (ArgumentException exception)
    {
        return Results.Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest, title: "Invalid collection query");
    }
})
.WithName("ListRecords")
.WithSummary("Returns a validated, searchable, sortable, paginated entity collection.");

var getRecord = api.MapGet("/{scenario}/{entity}/{id}", (HttpContext context, string scenario, string entity, string id) =>
{
    var readStore = SelectReadStore(context);
    if (readStore is null)
    {
        return DenyRecordRead(context);
    }

    try
    {
        return readStore.Get(scenario, entity, id) is { } record ? Results.Ok(record) : Results.NotFound();
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound();
    }
})
.WithName("GetRecord")
.WithSummary("Returns one entity record.");

listRecords.AllowAnonymous();
getRecord.AllowAnonymous();

ScenarioStore? SelectReadStore(HttpContext context)
{
    context.Response.Headers.CacheControl = "no-store";

    if (Authorized(context.User, "DemoViewer"))
    {
        return store;
    }

    return settings.Get().AnonymousConnectionEnabled && IsAnonymousRequest(context) ? anonymousStore : null;
}

static bool IsAnonymousRequest(HttpContext context) =>
    context.User.Identity?.IsAuthenticated != true && !context.Request.Headers.ContainsKey("Authorization");

bool? ActivityAccessMasked(HttpContext context)
{
    context.Response.Headers.CacheControl = "no-store";
    if (Authorized(context.User, "DemoEditor"))
    {
        return false;
    }

    return Authorized(context.User, "DemoViewer") || settings.Get().AnonymousConnectionEnabled && IsAnonymousRequest(context) ? true : null;
}

static IResult DenyActivity(HttpContext context) =>
    context.User.Identity?.IsAuthenticated == true ? Results.StatusCode(StatusCodes.Status403Forbidden) : Results.Challenge();

static IResult DenyRecordRead(HttpContext context) =>
    context.User.Identity?.IsAuthenticated == true ? Results.Forbid() : Results.Challenge();

api.MapPost("/{scenario}/{entity}", async (HttpContext context, string scenario, string entity) =>
{
    if (!Authorized(context.User, "DemoEditor"))
    {
        return Results.Forbid();
    }

    try
    {
        var body = await context.Request.ReadFromJsonAsync<JsonObject>();
        if (body is null)
        {
            return Results.BadRequest(new { error = "A JSON object is required." });
        }

        var record = store.Create(scenario, entity, body);
        return Results.Created($"/api/v1/{scenario}/{entity}/{record["id"]}", record);
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound();
    }
    catch (JsonException)
    {
        return Results.BadRequest(new { error = "Request body must be valid JSON." });
    }
    catch (ArgumentException exception)
    {
        return Results.Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest, title: "Validation failed");
    }
})
.WithName("CreateRecord")
.WithSummary("Creates a validated entity record.");

api.MapPatch("/{scenario}/{entity}/{id}", async (HttpContext context, string scenario, string entity, string id) =>
{
    if (!Authorized(context.User, "DemoEditor"))
    {
        return Results.Forbid();
    }

    try
    {
        var body = await context.Request.ReadFromJsonAsync<JsonObject>();
        if (body is null)
        {
            return Results.BadRequest(new { error = "A JSON object is required." });
        }

        var record = store.Update(scenario, entity, id, body);
        return record is null ? Results.NotFound() : Results.Ok(record);
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound();
    }
    catch (JsonException)
    {
        return Results.BadRequest(new { error = "Request body must be valid JSON." });
    }
    catch (ArgumentException exception)
    {
        return Results.Problem(exception.Message, statusCode: StatusCodes.Status400BadRequest, title: "Validation failed");
    }
    catch (InvalidOperationException exception)
    {
        return Results.Conflict(new { error = exception.Message });
    }
})
.WithName("UpdateRecord")
.WithSummary("Updates a validated entity record.");

api.MapDelete("/{scenario}/{entity}/{id}", (HttpContext context, string scenario, string entity, string id, bool confirm = false) =>
{
    if (!Authorized(context.User, "DemoEditor"))
    {
        return Results.Forbid();
    }

    if (!confirm)
    {
        return Results.BadRequest(new { error = "Explicit confirmation is required." });
    }

    try
    {
        return store.Delete(scenario, entity, id) ? Results.NoContent() : Results.NotFound();
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound();
    }
    catch (InvalidOperationException exception)
    {
        return Results.Conflict(new { error = exception.Message });
    }
})
.WithName("DeleteRecord")
.WithSummary("Deletes a record only after explicit confirmation and relationship checks.");

api.MapPost("/demo/reset", (HttpContext context) =>
{
    if (!Authorized(context.User, "DemoAdmin"))
    {
        return Results.Forbid();
    }

    store.Reset();
    activity.Clear();
    return Results.NoContent();
})
.WithName("ResetDemo")
.WithSummary("Resets all deterministic business data and clears ephemeral MCP activity.");

api.MapGet("/mcp-activity", (HttpContext context, int page = 1, int pageSize = 50, string? scenario = null,
    string? capability = null, string? outcome = null, string? query = null) =>
{
    if (ActivityAccessMasked(context) is not { } masked)
    {
        return DenyActivity(context);
    }

    if (page < 1 || pageSize is < 1 or > 100)
    {
        return Results.BadRequest(new { error = "Page must be positive and pageSize must be between 1 and 100." });
    }

    var filtered = activity.List().Select(item => masked ? McpActivityBuffer.Mask(item) : item).Where(item =>
        (scenario is null || item.Scenario.Equals(scenario, StringComparison.OrdinalIgnoreCase)) &&
        (capability is null || item.Capability.Equals(capability, StringComparison.OrdinalIgnoreCase)) &&
        (outcome is null || item.Outcome.Equals(outcome, StringComparison.OrdinalIgnoreCase)) &&
        (query is null || JsonSerializer.Serialize(item).Contains(query, StringComparison.OrdinalIgnoreCase))).ToArray();
    return Results.Ok(new { items = filtered.Skip((page - 1) * pageSize).Take(pageSize), page, pageSize, totalCount = filtered.Length, totalPages = (int)Math.Ceiling(filtered.Length / (double)pageSize), retained = activity.RetainedCount, capacity = activity.Capacity, masked });
})
.AllowAnonymous()
.WithName("ListMcpActivity")
.WithSummary("Returns a paginated, newest-first view of retained MCP activity; callers are masked for viewers and anonymous visitors.");

api.MapDelete("/mcp-activity", (HttpContext context) =>
{
    if (!Authorized(context.User, "DemoAdmin"))
    {
        return DenyActivity(context);
    }

    activity.Clear();
    return Results.NoContent();
})
.WithName("ClearMcpActivity")
.WithSummary("Clears retained MCP activity; requires DemoAdmin.");

api.MapGet("/mcp-activity/{id}", (HttpContext context, string id) =>
{
    if (ActivityAccessMasked(context) is not { } masked)
    {
        return DenyActivity(context);
    }

    var entry = activity.List().FirstOrDefault(item => item.Id == id);
    return entry is null ? Results.NotFound() : Results.Ok(masked ? McpActivityBuffer.Mask(entry) : entry);
})
.AllowAnonymous()
.WithName("GetMcpActivity")
.WithSummary("Returns one safe MCP activity event.");

api.MapGet("/mcp-activity/stream", async (HttpContext context) =>
{
    if (ActivityAccessMasked(context) is not { } masked)
    {
        await DenyActivity(context).ExecuteAsync(context);
        return;
    }

    context.Response.Headers.ContentType = "text/event-stream";
    context.Response.Headers.CacheControl = "no-cache";
    await context.Response.Body.FlushAsync(context.RequestAborted);
    var admittedAnonymously = context.User.Identity?.IsAuthenticated != true;
    var reader = activity.Subscribe(context.RequestAborted);
    try
    {
        await foreach (var item in reader.ReadAllAsync(context.RequestAborted))
        {
            if (admittedAnonymously && !settings.Get().AnonymousConnectionEnabled)
            {
                break;
            }

            await context.Response.WriteAsync($"data: {JsonSerializer.Serialize(masked ? McpActivityBuffer.Mask(item) : item, JsonSerializerOptions.Web)}\n\n", context.RequestAborted);
            await context.Response.Body.FlushAsync(context.RequestAborted);
        }
    }
    catch (OperationCanceledException)
    {
    }
})
.AllowAnonymous()
.WithName("StreamMcpActivity")
.WithSummary("Streams safe MCP activity events using Server-Sent Events.");

api.MapGet("/mcp/operations/{scenario}", (HttpContext context, string scenario) =>
{
    if (SelectReadStore(context) is null)
    {
        return DenyRecordRead(context);
    }

    return mcpOperations.TryGetValue(scenario, out var operations) ? Results.Ok(new { scenario, operations }) : Results.NotFound();
})
.AllowAnonymous()
.WithName("ListMcpOperations")
.WithSummary("Returns the registered MCP tools for a scenario, with input schemas and annotations, READONLY first.");

app.MapGet("/.well-known/oauth-protected-resource", (HttpContext context) => ProtectedResourceMetadata(context, null, null))
    .AllowAnonymous()
    .WithName("GetProtectedResourceMetadata")
    .WithSummary("Returns OAuth 2.0 Protected Resource Metadata (RFC 9728) for the API.");

app.MapGet("/.well-known/oauth-protected-resource/mcp/{capability}/{scenario}", (HttpContext context, string capability, string scenario) =>
        ProtectedResourceMetadata(context, capability, scenario))
    .AllowAnonymous()
    .WithName("GetMcpProtectedResourceMetadata")
    .WithSummary("Returns OAuth 2.0 Protected Resource Metadata (RFC 9728) for one MCP endpoint.");

IResult ProtectedResourceMetadata(HttpContext context, string? capability, string? scenario)
{
    context.Response.Headers.CacheControl = "no-store";
    // Demo authentication has no OAuth authorization server to advertise.
    if (demoAuthEnabled || capability is not null && (capability is not ("readonly" or "readwrite") || !ScenarioStore.Entities.ContainsKey(scenario!)))
    {
        return Results.NotFound();
    }

    var publicBase = PublicUrls.Base(context.Request);
    return Results.Json(new Dictionary<string, object>
    {
        ["resource"] = capability is null ? publicBase : $"{publicBase}/mcp/{capability}/{scenario}",
        ["authorization_servers"] = new[] { authority! },
        ["scopes_supported"] = string.IsNullOrWhiteSpace(authScope) ? Array.Empty<string>() : new[] { authScope },
        ["bearer_methods_supported"] = new[] { "header" },
        ["resource_name"] = capability is null ? "NovaLabMCP API" : $"NovaLabMCP {McpServerText.ScenarioTitle(scenario!)} {capability.ToUpperInvariant()} MCP"
    });
}

MapMcpEndpoint<ItsmReadOnlyTools>(app, "/mcp/readonly/itsm");
MapMcpEndpoint<ItsmReadWriteTools>(app, "/mcp/readwrite/itsm");
MapMcpEndpoint<CrmReadOnlyTools>(app, "/mcp/readonly/crm");
MapMcpEndpoint<CrmReadWriteTools>(app, "/mcp/readwrite/crm");
MapMcpEndpoint<ProjectReadOnlyTools>(app, "/mcp/readonly/projects");
MapMcpEndpoint<ProjectReadWriteTools>(app, "/mcp/readwrite/projects");

app.Run();

void MapMcpEndpoint<TTools>(WebApplication app, string path)
    where TTools : class
{
    var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
    var capability = segments[1];
    var scenario = segments[2];
    var main = BuildMcpPipeline<TTools>(capability, scenario, store);
    // Anonymous readers get a separate pipeline bound to the isolated anonymous data store.
    var anonymous = capability == "readonly" ? BuildMcpPipeline<TTools>(capability, scenario, anonymousStore) : null;

    var operations = mcpOperations.TryGetValue(scenario, out var existing) ? existing : mcpOperations[scenario] = [];
    operations.AddRange(main.App.Services.GetServices<McpServerTool>().Select(tool => McpOperation.From(tool.ProtocolTool, capability, path)));

    app.Map(path, branch => branch.Run(async context =>
    {
        var origin = context.Request.Headers.Origin.FirstOrDefault();
        // Only configured origins are trusted; request-derived hosts would allow DNS rebinding.
        if (!string.IsNullOrEmpty(origin) && !PublicUrls.IsAllowedOrigin(origin, allowedMcpOrigins))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        var selected = main;
        if (!demoAuthEnabled && context.User.Identity?.IsAuthenticated != true)
        {
            if (anonymous is null || !settings.Get().AnonymousConnectionEnabled || context.Request.Headers.ContainsKey("Authorization"))
            {
                var error = context.Request.Headers.ContainsKey("Authorization") ? "error=\"invalid_token\", " : string.Empty;
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.Headers.WWWAuthenticate =
                    $"Bearer {error}resource_metadata=\"{PublicUrls.Base(context.Request)}/.well-known/oauth-protected-resource{path}\"";
                return;
            }

            context.User = McpToolCalls.CreateAnonymousReader();
            selected = anonymous;
        }

        McpRequestContext.Url = PublicUrls.Endpoint(context.Request);
        using var scope = selected.App.Services.CreateScope();
        context.RequestServices = scope.ServiceProvider;
        await selected.Pipeline(context);
    }));
}

McpPipeline BuildMcpPipeline<TTools>(string capability, string scenario, ScenarioStore pipelineStore)
    where TTools : class
{
    var mcpBuilder = WebApplication.CreateBuilder();
    mcpBuilder.Services.AddSingleton(pipelineStore);
    mcpBuilder.Services.AddSingleton(activity);
    var serverBuilder = mcpBuilder.Services.AddMcpServer(options =>
        {
            options.ServerInfo = McpServerText.ServerInfo(capability, scenario);
            options.ServerInstructions = McpServerText.Instructions(capability, scenario);
        })
        .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
        .WithRequestFilters(filters => filters.AddCallToolFilter(McpServerText.RequireArguments))
        .WithTools<TTools>();
    if (capability == "readonly")
    {
        switch (scenario)
        {
            case "itsm":
                serverBuilder.WithResources<ItsmResources>().WithPrompts<ItsmPrompts>();
                break;
            case "crm":
                serverBuilder.WithResources<CrmResources>().WithPrompts<CrmPrompts>();
                break;
            case "projects":
                serverBuilder.WithResources<ProjectResources>().WithPrompts<ProjectPrompts>();
                break;
        }
    }

    var mcpApp = mcpBuilder.Build();
    mcpApp.UseRouting();
#pragma warning disable ASP0014
    mcpApp.UseEndpoints(endpoints => endpoints.MapMcp());
#pragma warning restore ASP0014
    return new McpPipeline(mcpApp, ((IApplicationBuilder)mcpApp).Build());
}

static bool Authorized(ClaimsPrincipal caller, string requiredRole) =>
    caller.IsInRole(requiredRole) || caller.IsInRole("DemoAdmin") ||
    requiredRole == "DemoViewer" && caller.IsInRole("DemoEditor");

public partial class Program;

public static class McpCatalog
{
    public static readonly string[] Tools =
    [
        "readonly_itsm_list_tickets", "readonly_itsm_get_ticket", "readonly_itsm_list_employees", "readonly_itsm_list_teams",
        "readonly_itsm_list_assets", "readonly_itsm_search_knowledge", "readonly_itsm_get_dashboard",
        "readwrite_itsm_create_ticket", "readwrite_itsm_update_ticket", "readwrite_itsm_assign_ticket", "readwrite_itsm_add_comment",
        "readwrite_itsm_resolve_ticket", "readwrite_itsm_close_ticket", "readwrite_itsm_delete_ticket",
        "readonly_crm_list_accounts", "readonly_crm_get_account", "readonly_crm_list_contacts", "readonly_crm_list_leads",
        "readonly_crm_list_opportunities", "readonly_crm_get_pipeline_summary", "readonly_crm_list_activities", "readonly_crm_search_records",
        "readwrite_crm_create_account", "readwrite_crm_update_account", "readwrite_crm_create_contact", "readwrite_crm_update_contact",
        "readwrite_crm_create_lead", "readwrite_crm_qualify_lead", "readwrite_crm_create_opportunity", "readwrite_crm_update_opportunity",
        "readwrite_crm_log_activity", "readwrite_crm_delete_record",
        "readonly_pm_list_portfolios", "readonly_pm_list_projects", "readonly_pm_get_project", "readonly_pm_list_tasks",
        "readonly_pm_list_milestones", "readonly_pm_list_risks", "readonly_pm_get_project_health", "readonly_pm_get_portfolio_summary",
        "readwrite_pm_create_project", "readwrite_pm_update_project", "readwrite_pm_create_task", "readwrite_pm_update_task",
        "readwrite_pm_assign_task", "readwrite_pm_complete_task", "readwrite_pm_create_milestone", "readwrite_pm_update_milestone",
        "readwrite_pm_create_risk", "readwrite_pm_update_risk", "readwrite_pm_add_status_update", "readwrite_pm_delete_record"
    ];
}
