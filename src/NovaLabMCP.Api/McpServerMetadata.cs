using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace NovaLabMCP.Api;

public sealed record McpPipeline(WebApplication App, RequestDelegate Pipeline);

public sealed record McpOperationAnnotations(bool? ReadOnlyHint, bool? DestructiveHint, bool? IdempotentHint, bool? OpenWorldHint);

public sealed record McpOperation(
    string Name,
    string Title,
    string? Description,
    string Capability,
    string Endpoint,
    string Method,
    JsonElement InputSchema,
    McpOperationAnnotations Annotations)
{
    public static McpOperation From(Tool tool, string capability, string endpoint) => new(
        tool.Name,
        tool.Title ?? tool.Annotations?.Title ?? tool.Name,
        tool.Description,
        capability.ToUpperInvariant(),
        endpoint,
        "tools/call",
        tool.InputSchema,
        new McpOperationAnnotations(tool.Annotations?.ReadOnlyHint, tool.Annotations?.DestructiveHint, tool.Annotations?.IdempotentHint, tool.Annotations?.OpenWorldHint));
}

public static class McpServerText
{
    // Argument binding failures happen before the tool runs and the SDK hides their message, so report missing arguments explicitly.
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> RequireArguments(McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        async (context, cancellationToken) =>
        {
            var tool = context.MatchedPrimitive as McpServerTool ??
                context.Services?.GetServices<McpServerTool>().FirstOrDefault(candidate => candidate.ProtocolTool.Name == context.Params?.Name);
            if (tool is not null && tool.ProtocolTool.InputSchema.TryGetProperty("required", out var required) && required.ValueKind == JsonValueKind.Array)
            {
                var arguments = context.Params?.Arguments;
                var missing = required.EnumerateArray()
                    .Select(item => item.GetString())
                    .Where(name => name is not null && (arguments is null || !arguments.TryGetValue(name, out var value) || value.ValueKind == JsonValueKind.Null))
                    .ToArray();
                if (missing.Length > 0)
                {
                    return new CallToolResult
                    {
                        IsError = true,
                        Content = [new TextContentBlock { Text = $"Missing required argument(s): {string.Join(", ", missing)}." }]
                    };
                }
            }

            return await next(context, cancellationToken);
        };

    private static readonly string Version = typeof(McpServerText).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";

    public static string ScenarioTitle(string scenario) => scenario switch
    {
        "itsm" => "IT Service Desk",
        "crm" => "CRM & Sales",
        "projects" => "Project Management",
        "hr" => "HR & Leave Management",
        "procurement" => "Procurement & Inventory",
        _ => scenario
    };

    public static Implementation ServerInfo(string capability, string scenario) => new()
    {
        Name = $"NovaLabMCP {scenario.ToUpperInvariant()} {capability.ToUpperInvariant()}",
        Title = $"NovaLabMCP {ScenarioTitle(scenario)} ({capability.ToUpperInvariant()})",
        Version = Version
    };

    public static string Instructions(string capability, string scenario) => capability == "read"
        ? $"""
          READ MCP endpoint for the NovaLabMCP {ScenarioTitle(scenario)} demo scenario with synthetic data.
          Tools never change data. List tools accept page, pageSize (1-50), query, sort, order (asc or desc), filterBy, and filter.
          Use the glossary resource and prompts for context. Propose changes to the user instead of making them;
          writes are only available on /mcp/write/{scenario} for DemoEditor callers.
          """
        : $"""
          WRITE MCP endpoint for the NovaLabMCP {ScenarioTitle(scenario)} demo scenario with synthetic data.
          Tools create, update, and delete records and require the DemoEditor role. Investigate with /mcp/read/{scenario} first,
          confirm intent with the user before any change, and pass confirm=true only after explicit approval for delete, close, and complete operations.
          Validation errors are returned as tool errors that explain how to correct the request.
          """;
}
