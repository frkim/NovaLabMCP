using System.Security.Claims;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using NovaLabMCP.Api;

namespace NovaLabMCP.Tests;

public sealed class McpAccessTests
{
    private static ClaimsPrincipal WithRole(string role) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Name, "Tester"), new Claim(ClaimTypes.Role, role)], "Test"));

    [Theory]
    [InlineData("https", "web.example", "/api", "https://web.example/api")]
    [InlineData("HTTPS, http", "web.example:8443, proxy", null, "https://web.example:8443")]
    [InlineData("ftp", "bad host/evil", "/api/../x?y", "http://api.local:8080")]
    [InlineData(null, null, "api", "http://api.local:8080")]
    public void Base_ForwardedHeaders_UsesOnlyValidValues(string? proto, string? host, string? prefix, string expected)
    {
        Assert.Equal(expected, PublicUrls.Base(proto, host, prefix, "http", "api.local:8080"));
    }

    [Theory]
    [InlineData("http://localhost:3000/", true)]
    [InlineData("https://admin.example", true)]
    [InlineData("https://evil.example", false)]
    public void IsAllowedOrigin_AcceptsConfiguredOriginsOnly(string origin, bool expected)
    {
        Assert.Equal(expected, PublicUrls.IsAllowedOrigin(origin, ["http://localhost:3000", "https://admin.example"]));
    }

    [Fact]
    public void Mask_HidesSignedInCallersButKeepsAnonymousVisitor()
    {
        var entry = new McpActivityEvent("1", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "c", "READ", "ITSM", "tool", "https://web/api/mcp/read/itsm",
            "Avery Chen", "{}", "Success", 1, "Completed", null);

        Assert.Equal(entry with { Caller = "Hidden" }, McpActivityBuffer.Mask(entry));
        Assert.Equal(entry with { Caller = McpToolCalls.AnonymousCaller }, McpActivityBuffer.Mask(entry with { Caller = McpToolCalls.AnonymousCaller }));
    }

    [Fact]
    public void AnonymousReader_CanReadButCannotWrite()
    {
        var store = new ScenarioStore();
        var activity = new McpActivityBuffer();
        var anonymous = McpToolCalls.CreateAnonymousReader();

        McpToolCalls.RequireViewer(anonymous);
        var error = Assert.Throws<McpException>(() => McpToolCalls.Write(store, activity, anonymous, "itsm", "tickets", "delete", "write_itsm_delete_ticket", "itsm-tickets-001", confirm: true));

        Assert.IsType<UnauthorizedAccessException>(error.InnerException);
        Assert.Throws<UnauthorizedAccessException>(() => McpToolCalls.RequireViewer(WithRole("SomethingElse")));
        Assert.Equal(McpToolCalls.AnonymousCaller, activity.List()[0].Caller);
        Assert.Equal("Forbidden", activity.List()[0].Outcome);
    }

    [Fact]
    public void List_SortOrderAndFilter_ArePassedToStore()
    {
        var result = JsonNode.Parse(McpToolCalls.List(new ScenarioStore(), new McpActivityBuffer(), WithRole("DemoViewer"), "itsm", "tickets", "tool",
            pageSize: 50, sort: "id", order: "desc", filterBy: "status", filter: "Resolved"))!;
        var ids = result["items"]!.AsArray().Select(item => item!["id"]!.ToString()).ToArray();

        Assert.NotEmpty(ids);
        Assert.Equal(ids.OrderByDescending(id => id, StringComparer.OrdinalIgnoreCase), ids);
        Assert.All(result["items"]!.AsArray(), item => Assert.Equal("Resolved", item!["status"]!.ToString()));
    }

    [Fact]
    public void List_InvalidOrder_ReturnsToolErrorAndRecordsValidationError()
    {
        var activity = new McpActivityBuffer();

        var error = Assert.Throws<McpException>(() => McpToolCalls.List(new ScenarioStore(), activity, WithRole("DemoViewer"), "itsm", "tickets", "tool", order: "up"));

        Assert.Contains("asc", error.Message);
        Assert.Equal("ValidationError", activity.List()[0].Outcome);
    }

    [Theory]
    [InlineData("hr")]
    [InlineData("procurement")]
    public void NewScenario_ReadTools_AllowAnonymousAndApplyQueryOptions(string scenario)
    {
        var store = new ScenarioStore();
        var activity = new McpActivityBuffer();
        var caller = McpToolCalls.CreateAnonymousReader();
        var tools = scenario == "hr" ? typeof(HrReadOnlyTools) : typeof(ProcurementReadOnlyTools);

        foreach (var method in tools.GetMethods().Where(method => method.Name.StartsWith("List", StringComparison.Ordinal)))
        {
            var firstPage = JsonNode.Parse((string)method.Invoke(null, [store, activity, caller, 1, 50, null, "id", "desc", null, null])!)!;
            var first = firstPage["items"]!.AsArray().First()!;
            var id = first["id"]!.ToString();
            var filtered = JsonNode.Parse((string)method.Invoke(null, [store, activity, caller, 1, 1, id, "id", "desc", "id", id])!)!;
            var ids = firstPage["items"]!.AsArray().Select(item => item!["id"]!.ToString()).ToArray();

            Assert.Equal(ids.OrderByDescending(value => value, StringComparer.OrdinalIgnoreCase), ids);
            Assert.Equal(id, Assert.Single(filtered["items"]!.AsArray())!["id"]!.ToString());
            Assert.Equal(1, filtered["totalCount"]!.GetValue<int>());
        }

        Assert.All(activity.List(), entry =>
        {
            Assert.Equal(scenario.ToUpperInvariant(), entry.Scenario);
            Assert.Equal("READ", entry.Capability);
            Assert.Equal(McpToolCalls.AnonymousCaller, entry.Caller);
            Assert.Equal("Success", entry.Outcome);
        });
    }

    [Theory]
    [InlineData("hr", "DemoViewer")]
    [InlineData("hr", McpToolCalls.AnonymousReaderRole)]
    [InlineData("procurement", "DemoViewer")]
    [InlineData("procurement", McpToolCalls.AnonymousReaderRole)]
    public void NewScenario_WriteTools_RejectNonEditorsAndLogForbidden(string scenario, string role)
    {
        var store = new ScenarioStore();
        var activity = new McpActivityBuffer();
        var caller = role == McpToolCalls.AnonymousReaderRole ? McpToolCalls.CreateAnonymousReader() : WithRole(role);
        Func<string>[] calls = scenario == "hr"
            ? [
                () => HrReadWriteTools.CreateLeaveRequest(store, activity, caller, new JsonObject()),
                () => HrReadWriteTools.UpdateLeaveRequest(store, activity, caller, "hr-leave-requests-001", new JsonObject()),
                () => HrReadWriteTools.DeleteLeaveRequest(store, activity, caller, "hr-leave-requests-001", true)
              ]
            : [
                () => ProcurementReadWriteTools.CreatePurchaseOrder(store, activity, caller, new JsonObject()),
                () => ProcurementReadWriteTools.UpdatePurchaseOrder(store, activity, caller, "procurement-purchase-orders-001", new JsonObject()),
                () => ProcurementReadWriteTools.DeletePurchaseOrder(store, activity, caller, "procurement-purchase-orders-001", true)
              ];

        foreach (var call in calls)
        {
            Assert.IsType<UnauthorizedAccessException>(Assert.Throws<McpException>(() => call()).InnerException);
        }

        Assert.Equal(3, activity.RetainedCount);
        Assert.All(activity.List(), entry =>
        {
            Assert.Equal(scenario.ToUpperInvariant(), entry.Scenario);
            Assert.Equal("WRITE", entry.Capability);
            Assert.Equal("Forbidden", entry.Outcome);
        });
    }

    [Theory]
    [InlineData("hr")]
    [InlineData("procurement")]
    public void NewScenario_PrimaryRecordTools_RoundTripAndRequireDeleteConfirmation(string scenario)
    {
        var store = new ScenarioStore();
        var activity = new McpActivityBuffer();
        var editor = WithRole("DemoEditor");
        var viewer = WithRole("DemoViewer");
        var created = JsonNode.Parse(scenario == "hr"
            ? HrReadWriteTools.CreateLeaveRequest(store, activity, editor, new JsonObject
            {
                ["name"] = "MCP leave test", ["employeeId"] = "hr-employees-001",
                ["startDate"] = "2026-12-10", ["endDate"] = "2026-12-11", ["status"] = "Pending"
            })
            : ProcurementReadWriteTools.CreatePurchaseOrder(store, activity, editor, new JsonObject
            {
                ["name"] = "MCP order test", ["supplierId"] = "procurement-suppliers-001",
                ["itemId"] = "procurement-inventory-001", ["quantity"] = 2, ["unitPrice"] = 12.50m, ["status"] = "Draft"
            }))!;
        var id = created["id"]!.ToString();
        var status = scenario == "hr" ? "Approved" : "Submitted";
        var changes = new JsonObject { ["status"] = status };

        var updated = JsonNode.Parse(scenario == "hr"
            ? HrReadWriteTools.UpdateLeaveRequest(store, activity, editor, id, changes)
            : ProcurementReadWriteTools.UpdatePurchaseOrder(store, activity, editor, id, changes))!;
        Assert.Equal(status, updated["status"]!.ToString());
        var retrieved = JsonNode.Parse(scenario == "hr"
            ? HrReadOnlyTools.GetLeaveRequest(store, activity, viewer, id)
            : ProcurementReadOnlyTools.GetPurchaseOrder(store, activity, viewer, id))!;
        Assert.Equal(updated.ToJsonString(), retrieved.ToJsonString());

        string Delete(bool confirm) => scenario == "hr"
            ? HrReadWriteTools.DeleteLeaveRequest(store, activity, editor, id, confirm)
            : ProcurementReadWriteTools.DeletePurchaseOrder(store, activity, editor, id, confirm);
        var error = Assert.Throws<McpException>(() => Delete(false));
        Assert.Contains("confirmation", error.Message);
        Assert.Equal("ValidationError", activity.List()[0].Outcome);
        Assert.NotNull(store.Get(scenario, scenario == "hr" ? "leave-requests" : "purchase-orders", id));

        Delete(true);

        Assert.Null(store.Get(scenario, scenario == "hr" ? "leave-requests" : "purchase-orders", id));
        Assert.Equal("Success", activity.List()[0].Outcome);
        Assert.Equal($"write_{scenario}_delete_{(scenario == "hr" ? "leave_request" : "purchase_order")}", activity.List()[0].Tool);
        Assert.Contains(activity.List(), entry => entry.Capability == "READ" && entry.Outcome == "Success");
    }

    [Theory]
    [InlineData("hr")]
    [InlineData("procurement")]
    public void NewScenario_ToolRegistration_SeparatesCapabilitiesAndMatchesCatalog(string scenario)
    {
        var readServices = new ServiceCollection();
        var writeServices = new ServiceCollection();
        foreach (var services in new[] { readServices, writeServices })
        {
            services.AddLogging();
            services.AddSingleton<ScenarioStore>();
            services.AddSingleton<McpActivityBuffer>();
        }

        if (scenario == "hr")
        {
            readServices.AddMcpServer().WithTools<HrReadOnlyTools>();
            writeServices.AddMcpServer().WithTools<HrReadWriteTools>();
        }
        else
        {
            readServices.AddMcpServer().WithTools<ProcurementReadOnlyTools>();
            writeServices.AddMcpServer().WithTools<ProcurementReadWriteTools>();
        }

        using var readProvider = readServices.BuildServiceProvider();
        using var writeProvider = writeServices.BuildServiceProvider();
        var readTools = readProvider.GetServices<McpServerTool>().Select(tool => tool.ProtocolTool).ToArray();
        var writeTools = writeProvider.GetServices<McpServerTool>().Select(tool => tool.ProtocolTool).ToArray();
        Assert.NotEmpty(readTools);
        Assert.NotEmpty(writeTools);
        Assert.All(readTools, tool =>
        {
            Assert.StartsWith($"read_{scenario}_", tool.Name);
            Assert.True(tool.Annotations!.ReadOnlyHint);
        });
        Assert.All(writeTools, tool =>
        {
            Assert.StartsWith($"write_{scenario}_", tool.Name);
            Assert.False(tool.Annotations!.ReadOnlyHint);
        });
        Assert.Empty(readTools.Select(tool => tool.Name).Intersect(writeTools.Select(tool => tool.Name)));
        Assert.Equal(
            McpCatalog.Tools.Where(name => name.StartsWith($"read_{scenario}_", StringComparison.Ordinal) || name.StartsWith($"write_{scenario}_", StringComparison.Ordinal)).Order(),
            readTools.Concat(writeTools).Select(tool => tool.Name).Order());
        var create = Assert.Single(writeTools, tool => tool.Name.Contains("_create_", StringComparison.Ordinal));
        var argument = scenario == "hr" ? "request" : "order";
        Assert.True(create.InputSchema.GetProperty("properties").TryGetProperty(argument, out _));
        Assert.Contains(create.InputSchema.GetProperty("required").EnumerateArray(), value => value.GetString() == argument);
    }
}
