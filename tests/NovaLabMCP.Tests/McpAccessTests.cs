using System.Security.Claims;
using System.Text.Json.Nodes;
using ModelContextProtocol;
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
        var entry = new McpActivityEvent("1", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, "c", "READONLY", "ITSM", "tool", "https://web/api/mcp/readonly/itsm",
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
        var error = Assert.Throws<McpException>(() => McpToolCalls.Write(store, activity, anonymous, "itsm", "tickets", "delete", "readwrite_itsm_delete_ticket", "itsm-tickets-001", confirm: true));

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
}
