using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace NovaLabMCP.Api;

internal static class ToolText
{
    public const string Page = "1-based page number (default 1).";
    public const string PageSize = "Number of records per page, from 1 to 50 (default 10).";
    public const string Query = "Optional case-insensitive text matched against every field of each record.";
    public const string RequiredQuery = "Case-insensitive search text matched against every field of each record.";
    public const string Sort = "Optional record field to sort by, for example name, status, or createdAt.";
    public const string Order = "Optional sort direction: asc (default) or desc.";
    public const string FilterBy = "Optional record field for an exact, case-insensitive match; use with filter, for example status.";
    public const string Filter = "Value that the filterBy field must equal, for example Open.";
    public const string Confirm = "Must be true to explicitly confirm this operation.";
    public const string Changes = "JSON object containing only the fields to change; id and createdAt are ignored.";
}

[McpServerToolType]
public sealed class ItsmReadOnlyTools
{
    [McpServerTool(Name = "readonly_itsm_list_tickets", Title = "List IT tickets", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists IT service tickets with bounded pagination, search, sorting, and filtering.")]
    public static string ListTickets(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "itsm", "tickets", "readonly_itsm_list_tickets", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_itsm_get_ticket", Title = "Get IT ticket", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Retrieves an IT service ticket by ID.")]
    public static string GetTicket(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Ticket ID, for example itsm-tickets-001.")] string id) =>
        McpToolCalls.Get(store, activity, caller, "itsm", "tickets", id, "readonly_itsm_get_ticket");

    [McpServerTool(Name = "readonly_itsm_list_employees", Title = "List service desk employees", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists service desk employees.")]
    public static string ListEmployees(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "itsm", "employees", "readonly_itsm_list_employees", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_itsm_list_teams", Title = "List support teams", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists support teams.")]
    public static string ListTeams(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "itsm", "teams", "readonly_itsm_list_teams", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_itsm_list_assets", Title = "List managed assets", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists managed service desk assets.")]
    public static string ListAssets(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "itsm", "assets", "readonly_itsm_list_assets", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_itsm_search_knowledge", Title = "Search knowledge articles", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Searches published service desk knowledge articles.")]
    public static string SearchKnowledge(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.RequiredQuery)] string query,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "itsm", "knowledge", "readonly_itsm_search_knowledge", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_itsm_get_dashboard", Title = "Get service desk dashboard", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Returns service desk ticket counts by status and priority.")]
    public static string GetDashboard(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller) =>
        activity.Track(caller, "READONLY", "itsm", "readonly_itsm_get_dashboard", "{}", () =>
        {
            McpToolCalls.RequireViewer(caller);

            var tickets = store.List("itsm", "tickets", 1, 50, null, null, null, null, null)["items"]!.AsArray();
            return McpActivityBuffer.Summary(new
            {
                total = store.Count("itsm", "tickets"),
                open = tickets.Count(ticket => ticket?["status"]?.ToString() is not "Resolved" and not "Closed"),
                critical = tickets.Count(ticket => ticket?["priority"]?.ToString() == "P1")
            });
        });
}

[McpServerToolType]
public sealed class ItsmReadWriteTools
{
    [McpServerTool(Name = "readwrite_itsm_create_ticket", Title = "Create IT ticket", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Creates a ticket after validation.")]
    public static string CreateTicket(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Ticket fields: title, status (New, Open, In Progress, Pending, Resolved, Closed), priority (P1-P4), and requesterId are required; optional description, type, category, supportTeamId, assigneeId, relatedAssetId, dueAt. P1 requires impactStatement and supportTeamId.")] JsonObject ticket) =>
        McpToolCalls.Write(store, activity, caller, "itsm", "tickets", "create", "readwrite_itsm_create_ticket", fields: ticket);

    [McpServerTool(Name = "readwrite_itsm_update_ticket", Title = "Update IT ticket", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Updates a ticket after validation.")]
    public static string UpdateTicket(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Ticket ID, for example itsm-tickets-001.")] string id,
        [Description(ToolText.Changes + " Ticket fields include title, description, status, priority, category, assigneeId, supportTeamId, impactStatement, resolutionSummary.")] JsonObject changes) =>
        McpToolCalls.Write(store, activity, caller, "itsm", "tickets", "update", "readwrite_itsm_update_ticket", id, changes);

    [McpServerTool(Name = "readwrite_itsm_assign_ticket", Title = "Assign IT ticket", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Assigns an incident to an active employee and support team.")]
    public static string AssignTicket(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Ticket ID, for example itsm-tickets-001.")] string id,
        [Description("Active employee ID, for example itsm-employees-001.")] string employeeId,
        [Description("Support team ID, for example itsm-teams-001.")] string teamId) =>
        McpToolCalls.Write(store, activity, caller, "itsm", "tickets", "assign", "readwrite_itsm_assign_ticket", id, new JsonObject { ["employeeId"] = employeeId, ["teamId"] = teamId });

    [McpServerTool(Name = "readwrite_itsm_add_comment", Title = "Add ticket comment", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Adds a public or internal ticket comment.")]
    public static string AddComment(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Ticket ID, for example itsm-tickets-001.")] string ticketId,
        [Description("Comment text.")] string body,
        [Description("Comment visibility: Public (default) or Internal.")] string visibility = "Public") =>
        McpToolCalls.Write(store, activity, caller, "itsm", "comments", "create", "readwrite_itsm_add_comment",
            fields: new JsonObject { ["ticketId"] = ticketId, ["body"] = body, ["author"] = caller.Identity?.Name ?? "Demo editor", ["visibility"] = visibility });

    [McpServerTool(Name = "readwrite_itsm_resolve_ticket", Title = "Resolve IT ticket", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false), Description("READWRITE: Resolves a ticket with a required resolution summary.")]
    public static string ResolveTicket(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Ticket ID, for example itsm-tickets-001.")] string id,
        [Description("Summary of how the ticket was resolved.")] string resolutionSummary) =>
        McpToolCalls.Write(store, activity, caller, "itsm", "tickets", "resolve", "readwrite_itsm_resolve_ticket", id,
            new JsonObject { ["resolutionSummary"] = resolutionSummary });

    [McpServerTool(Name = "readwrite_itsm_close_ticket", Title = "Close IT ticket", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Closes a resolved ticket; explicit confirmation is required.")]
    public static string CloseTicket(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("ID of a resolved ticket, for example itsm-tickets-001.")] string id,
        [Description(ToolText.Confirm)] bool confirm) =>
        McpToolCalls.Write(store, activity, caller, "itsm", "tickets", "close", "readwrite_itsm_close_ticket", id, confirm: confirm);

    [McpServerTool(Name = "readwrite_itsm_delete_ticket", Title = "Delete IT ticket", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Deletes a ticket after explicit confirmation.")]
    public static string DeleteTicket(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Ticket ID, for example itsm-tickets-001.")] string id,
        [Description(ToolText.Confirm)] bool confirm) =>
        McpToolCalls.Write(store, activity, caller, "itsm", "tickets", "delete", "readwrite_itsm_delete_ticket", id, confirm: confirm);
}

[McpServerToolType]
public sealed class CrmReadOnlyTools
{
    [McpServerTool(Name = "readonly_crm_list_accounts", Title = "List CRM accounts", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists CRM accounts.")]
    public static string ListAccounts(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "crm", "accounts", "readonly_crm_list_accounts", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_crm_get_account", Title = "Get CRM account", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Retrieves a CRM account by ID.")]
    public static string GetAccount(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Account ID, for example crm-accounts-001.")] string id) =>
        McpToolCalls.Get(store, activity, caller, "crm", "accounts", id, "readonly_crm_get_account");

    [McpServerTool(Name = "readonly_crm_list_contacts", Title = "List CRM contacts", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists CRM contacts.")]
    public static string ListContacts(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "crm", "contacts", "readonly_crm_list_contacts", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_crm_list_leads", Title = "List CRM leads", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists CRM leads.")]
    public static string ListLeads(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "crm", "leads", "readonly_crm_list_leads", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_crm_list_opportunities", Title = "List CRM opportunities", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists CRM opportunities.")]
    public static string ListOpportunities(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "crm", "opportunities", "readonly_crm_list_opportunities", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_crm_get_pipeline_summary", Title = "Get pipeline summary", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Summarizes sales pipeline totals by stage.")]
    public static string GetPipelineSummary(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller) =>
        activity.Track(caller, "READONLY", "crm", "readonly_crm_get_pipeline_summary", "{}", () =>
        {
            McpToolCalls.RequireViewer(caller);
            var opportunities = store.List("crm", "opportunities", 1, 50, null, null, null, null, null)["items"]!.AsArray();
            return McpActivityBuffer.Summary(opportunities.GroupBy(item => item?["stage"]?.ToString() ?? "Unknown")
                .Select(group => new { stage = group.Key, count = group.Count(), value = group.Sum(item => decimal.TryParse(item?["amount"]?.ToString(), out var amount) ? amount : 0) }));
        });

    [McpServerTool(Name = "readonly_crm_list_activities", Title = "List CRM activities", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists account and opportunity activities.")]
    public static string ListActivities(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "crm", "activities", "readonly_crm_list_activities", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_crm_search_records", Title = "Search CRM records", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Searches CRM accounts, contacts, leads, and opportunities.")]
    public static string SearchRecords(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.RequiredQuery)] string query,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10) =>
        activity.Track(caller, "READONLY", "crm", "readonly_crm_search_records", McpActivityBuffer.Summary(new { page, pageSize, queryLength = query.Length }), () =>
        {
            McpToolCalls.RequireViewer(caller);
            var results = new JsonArray();
            foreach (var entity in new[] { "accounts", "contacts", "leads", "opportunities" })
            {
                var records = store.List("crm", entity, 1, 50, query, null, null, null, null)["items"]!.AsArray();
                foreach (var item in records)
                {
                    results.Add(new JsonObject { ["entity"] = entity, ["record"] = item?.DeepClone() });
                }
            }

            return new JsonObject { ["items"] = new JsonArray(results.Skip((page - 1) * pageSize).Take(pageSize).Select(item => item?.DeepClone()).ToArray()), ["totalCount"] = results.Count }.ToJsonString();
        });
}

[McpServerToolType]
public sealed class CrmReadWriteTools
{
    [McpServerTool(Name = "readwrite_crm_create_account", Title = "Create CRM account", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Creates a CRM account.")]
    public static string CreateAccount(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Account fields: name is required; optional company, industry, website, headquarters, employeeRange, annualRevenueBand, ownerId, relationshipStatus.")] JsonObject account) =>
        McpToolCalls.Write(store, activity, caller, "crm", "accounts", "create", "readwrite_crm_create_account", fields: account);

    [McpServerTool(Name = "readwrite_crm_update_account", Title = "Update CRM account", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Updates a CRM account.")]
    public static string UpdateAccount(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Account ID, for example crm-accounts-001.")] string id,
        [Description(ToolText.Changes + " Account fields include name, industry, website, headquarters, ownerId, relationshipStatus.")] JsonObject changes) =>
        McpToolCalls.Write(store, activity, caller, "crm", "accounts", "update", "readwrite_crm_update_account", id, changes);

    [McpServerTool(Name = "readwrite_crm_create_contact", Title = "Create CRM contact", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Creates a contact linked to an existing account.")]
    public static string CreateContact(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Contact fields: name is required; optional accountId, email, jobTitle, phone, buyingCommitteeRole, contactPreference.")] JsonObject contact) =>
        McpToolCalls.Write(store, activity, caller, "crm", "contacts", "create", "readwrite_crm_create_contact", fields: contact);

    [McpServerTool(Name = "readwrite_crm_update_contact", Title = "Update CRM contact", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Updates a CRM contact.")]
    public static string UpdateContact(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Contact ID, for example crm-contacts-001.")] string id,
        [Description(ToolText.Changes + " Contact fields include name, email, jobTitle, phone, accountId, buyingCommitteeRole.")] JsonObject changes) =>
        McpToolCalls.Write(store, activity, caller, "crm", "contacts", "update", "readwrite_crm_update_contact", id, changes);

    [McpServerTool(Name = "readwrite_crm_create_lead", Title = "Create CRM lead", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Creates a CRM lead.")]
    public static string CreateLead(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Lead fields: name is required; optional source, company, email, qualificationStatus, score, ownerId, nextAction.")] JsonObject lead) =>
        McpToolCalls.Write(store, activity, caller, "crm", "leads", "create", "readwrite_crm_create_lead", fields: lead);

    [McpServerTool(Name = "readwrite_crm_qualify_lead", Title = "Qualify CRM lead", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false), Description("READWRITE: Qualifies a lead and records its conversion associations.")]
    public static string QualifyLead(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Lead ID, for example crm-leads-001.")] string id,
        [Description("Existing account ID to associate, for example crm-accounts-001.")] string accountId,
        [Description("Existing contact ID to associate, for example crm-contacts-001.")] string contactId,
        [Description(ToolText.Confirm)] bool confirm) =>
        McpToolCalls.Write(store, activity, caller, "crm", "leads", "qualify", "readwrite_crm_qualify_lead", id,
            new JsonObject { ["accountId"] = accountId, ["contactId"] = contactId }, confirm: confirm);

    [McpServerTool(Name = "readwrite_crm_create_opportunity", Title = "Create CRM opportunity", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Creates an opportunity linked to an account and active owner.")]
    public static string CreateOpportunity(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Opportunity fields: name, accountId (existing account), ownerId (active employee), and amount (non-negative) are required; optional stage, probability, expectedCloseDate, primaryContactId, nextStep. Closed stages require closeDate; Closed Lost also requires lossReason.")] JsonObject opportunity) =>
        McpToolCalls.Write(store, activity, caller, "crm", "opportunities", "create", "readwrite_crm_create_opportunity", fields: opportunity);

    [McpServerTool(Name = "readwrite_crm_update_opportunity", Title = "Update CRM opportunity", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Updates an opportunity.")]
    public static string UpdateOpportunity(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Opportunity ID, for example crm-opportunities-001.")] string id,
        [Description(ToolText.Changes + " Opportunity fields include stage, amount, probability, expectedCloseDate, closeDate, lossReason, nextStep, ownerId.")] JsonObject changes) =>
        McpToolCalls.Write(store, activity, caller, "crm", "opportunities", "update", "readwrite_crm_update_opportunity", id, changes);

    [McpServerTool(Name = "readwrite_crm_log_activity", Title = "Log CRM activity", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Logs a sales activity.")]
    public static string LogActivity(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Activity fields: name is required; optional type (Call, Meeting, Email, Task), subject, notes, dueDate, status, ownerId, accountId, opportunityId.")] JsonObject entry) =>
        McpToolCalls.Write(store, activity, caller, "crm", "activities", "create", "readwrite_crm_log_activity", fields: entry);

    [McpServerTool(Name = "readwrite_crm_delete_record", Title = "Delete CRM record", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Deletes a CRM record after checking relationships and explicit confirmation.")]
    public static string DeleteRecord(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("CRM entity: accounts, contacts, leads, opportunities, activities, products, or sales-teams.")] string entity,
        [Description("Record ID, for example crm-leads-001.")] string id,
        [Description(ToolText.Confirm)] bool confirm) =>
        McpToolCalls.Write(store, activity, caller, "crm", entity, "delete", "readwrite_crm_delete_record", id, confirm: confirm);
}

[McpServerToolType]
public sealed class ProjectReadOnlyTools
{
    [McpServerTool(Name = "readonly_pm_list_portfolios", Title = "List portfolios", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists project portfolios.")]
    public static string ListPortfolios(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "projects", "portfolios", "readonly_pm_list_portfolios", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_pm_list_projects", Title = "List projects", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists projects.")]
    public static string ListProjects(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "projects", "projects", "readonly_pm_list_projects", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_pm_get_project", Title = "Get project", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Retrieves one project by ID.")]
    public static string GetProject(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Project ID, for example projects-projects-001.")] string id) =>
        McpToolCalls.Get(store, activity, caller, "projects", "projects", id, "readonly_pm_get_project");

    [McpServerTool(Name = "readonly_pm_list_tasks", Title = "List project tasks", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists project tasks and dependencies.")]
    public static string ListTasks(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "projects", "tasks", "readonly_pm_list_tasks", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_pm_list_milestones", Title = "List project milestones", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists project milestones.")]
    public static string ListMilestones(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "projects", "milestones", "readonly_pm_list_milestones", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_pm_list_risks", Title = "List project risks", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Lists project risks and mitigations.")]
    public static string ListRisks(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "projects", "risks", "readonly_pm_list_risks", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "readonly_pm_get_project_health", Title = "Get project health", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Returns a project's health, task progress, and open risks.")]
    public static string GetProjectHealth(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Project ID, for example projects-projects-001.")] string id) =>
        activity.Track(caller, "READONLY", "projects", "readonly_pm_get_project_health", McpActivityBuffer.Summary(new { id }), () =>
        {
            McpToolCalls.RequireViewer(caller);
            var project = store.Get("projects", "projects", id) ?? throw new KeyNotFoundException("Project not found.");
            var tasks = store.List("projects", "tasks", 1, 50, null, null, null, "projectId", id)["items"]!.AsArray();
            var risks = store.List("projects", "risks", 1, 50, null, null, null, "projectId", id)["items"]!.AsArray();
            return McpActivityBuffer.Summary(new { project, openTasks = tasks.Count(task => task?["status"]?.ToString() != "Completed"), openRisks = risks.Count(risk => risk?["status"]?.ToString() != "Closed") });
        });

    [McpServerTool(Name = "readonly_pm_get_portfolio_summary", Title = "Get portfolio summary", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READONLY: Summarizes portfolio project count and health.")]
    public static string GetPortfolioSummary(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller) =>
        activity.Track(caller, "READONLY", "projects", "readonly_pm_get_portfolio_summary", "{}", () =>
        {
            McpToolCalls.RequireViewer(caller);
            var projects = store.List("projects", "projects", 1, 50, null, null, null, null, null)["items"]!.AsArray();
            return McpActivityBuffer.Summary(new { totalProjects = projects.Count, byHealth = projects.GroupBy(project => project?["health"]?.ToString()).Select(group => new { health = group.Key, count = group.Count() }) });
        });
}

[McpServerToolType]
public sealed class ProjectReadWriteTools
{
    [McpServerTool(Name = "readwrite_pm_create_project", Title = "Create project", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Creates a project in an existing portfolio.")]
    public static string CreateProject(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Project fields: name is required; optional code, description, portfolioId, projectManagerId, sponsorId, status, health (Green, Amber, Red), startDate, endDate, budget, currency.")] JsonObject project) =>
        McpToolCalls.Write(store, activity, caller, "projects", "projects", "create", "readwrite_pm_create_project", fields: project);

    [McpServerTool(Name = "readwrite_pm_update_project", Title = "Update project", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Updates a project.")]
    public static string UpdateProject(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Project ID, for example projects-projects-001.")] string id,
        [Description(ToolText.Changes + " Project fields include name, description, status, health, startDate, endDate, budget, projectManagerId.")] JsonObject changes) =>
        McpToolCalls.Write(store, activity, caller, "projects", "projects", "update", "readwrite_pm_update_project", id, changes);

    [McpServerTool(Name = "readwrite_pm_create_task", Title = "Create project task", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Creates a task with validated project and dependencies.")]
    public static string CreateTask(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Task fields: name and projectId (existing project) are required; optional milestoneId, description, assigneeId, priority, status, startDate, dueDate, estimateHours, dependencies (array of task IDs without cycles).")] JsonObject task) =>
        McpToolCalls.Write(store, activity, caller, "projects", "tasks", "create", "readwrite_pm_create_task", fields: task);

    [McpServerTool(Name = "readwrite_pm_update_task", Title = "Update project task", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Updates a project task.")]
    public static string UpdateTask(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Task ID, for example projects-tasks-001.")] string id,
        [Description(ToolText.Changes + " Task fields include name, description, status, priority, assigneeId, dueDate, estimateHours, actualHours, dependencies.")] JsonObject changes) =>
        McpToolCalls.Write(store, activity, caller, "projects", "tasks", "update", "readwrite_pm_update_task", id, changes);

    [McpServerTool(Name = "readwrite_pm_assign_task", Title = "Assign project task", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Assigns a task to a team member.")]
    public static string AssignTask(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Task ID, for example projects-tasks-001.")] string id,
        [Description("Team member ID, for example projects-team-members-001.")] string assigneeId) =>
        McpToolCalls.Write(store, activity, caller, "projects", "tasks", "update", "readwrite_pm_assign_task", id, new JsonObject { ["assigneeId"] = assigneeId });

    [McpServerTool(Name = "readwrite_pm_complete_task", Title = "Complete project task", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Completes an unblocked task; explicit confirmation is required.")]
    public static string CompleteTask(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("ID of a task whose dependencies are completed, for example projects-tasks-001.")] string id,
        [Description(ToolText.Confirm)] bool confirm) =>
        McpToolCalls.Write(store, activity, caller, "projects", "tasks", "complete", "readwrite_pm_complete_task", id, confirm: confirm);

    [McpServerTool(Name = "readwrite_pm_create_milestone", Title = "Create project milestone", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Creates a milestone in an existing project.")]
    public static string CreateMilestone(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Milestone fields: name is required; optional projectId, description, plannedDate, actualDate, status, ownerId.")] JsonObject milestone) =>
        McpToolCalls.Write(store, activity, caller, "projects", "milestones", "create", "readwrite_pm_create_milestone", fields: milestone);

    [McpServerTool(Name = "readwrite_pm_update_milestone", Title = "Update project milestone", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Updates a project milestone.")]
    public static string UpdateMilestone(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Milestone ID, for example projects-milestones-001.")] string id,
        [Description(ToolText.Changes + " Milestone fields include name, description, plannedDate, actualDate, status, ownerId.")] JsonObject changes) =>
        McpToolCalls.Write(store, activity, caller, "projects", "milestones", "update", "readwrite_pm_update_milestone", id, changes);

    [McpServerTool(Name = "readwrite_pm_create_risk", Title = "Create project risk", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Creates a project risk with 1-5 probability and impact.")]
    public static string CreateRisk(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Risk fields: name, probability (1-5), and impact (1-5) are required; optional projectId, description, ownerId, mitigation, status.")] JsonObject risk) =>
        McpToolCalls.Write(store, activity, caller, "projects", "risks", "create", "readwrite_pm_create_risk", fields: risk);

    [McpServerTool(Name = "readwrite_pm_update_risk", Title = "Update project risk", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Updates a project risk and mitigation.")]
    public static string UpdateRisk(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Risk ID, for example projects-risks-001.")] string id,
        [Description(ToolText.Changes + " Risk fields include description, probability (1-5), impact (1-5), ownerId, mitigation, status.")] JsonObject changes) =>
        McpToolCalls.Write(store, activity, caller, "projects", "risks", "update", "readwrite_pm_update_risk", id, changes);

    [McpServerTool(Name = "readwrite_pm_add_status_update", Title = "Add project status update", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("READWRITE: Adds a project status update.")]
    public static string AddStatusUpdate(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Status update fields: name is required; optional projectId, reportingPeriod, summary, accomplishments, nextSteps, blockers, health, authorId.")] JsonObject update) =>
        McpToolCalls.Write(store, activity, caller, "projects", "status-updates", "create", "readwrite_pm_add_status_update", fields: update);

    [McpServerTool(Name = "readwrite_pm_delete_record", Title = "Delete project record", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("READWRITE: Deletes a project record after relationship validation and explicit confirmation.")]
    public static string DeleteRecord(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Project entity: portfolios, projects, milestones, tasks, team-members, risks, or status-updates.")] string entity,
        [Description("Record ID, for example projects-risks-001.")] string id,
        [Description(ToolText.Confirm)] bool confirm) =>
        McpToolCalls.Write(store, activity, caller, "projects", entity, "delete", "readwrite_pm_delete_record", id, confirm: confirm);
}
