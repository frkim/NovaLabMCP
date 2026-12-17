using System.ComponentModel;
using ModelContextProtocol.Server;

namespace NovaLabMCP.Api;

[McpServerResourceType]
public sealed class ItsmResources
{
    [McpServerResource(UriTemplate = "novalabmcp://itsm/glossary", Name = "IT Service Desk glossary", MimeType = "text/markdown")]
    [Description("IT Service Desk ticket statuses, priorities, and service-level guidance.")]
    public static string Glossary() => """
        # IT Service Desk glossary

        Ticket statuses: New, Open, In Progress, Pending, Resolved, and Closed.
        Priorities: P1 is critical, P2 is high, P3 is normal, and P4 is low.
        P1 incidents require an impact statement and an owning support team.
        Review assignment, affected assets, related comments, and SLA targets
        before recommending a resolution. Use READ tools for investigation.
        """;
}

[McpServerPromptType]
public sealed class ItsmPrompts
{
    [McpServerPrompt(Name = "daily_incident_review")]
    [Description("Reviews IT Service Desk incidents for the requested period.")]
    public static string DailyIncidentReview(
        [Description("The date or date range to review.")] string dateRange) => $"""
        Review IT Service Desk incidents for {dateRange}.
        First use READ tools to list tickets and retrieve relevant ticket,
        team, employee, asset, and knowledge details. Summarize priority,
        impact, SLA risk, ownership, and notable trends. Clearly separate
        observed facts from recommendations. Do not make changes; describe
        any proposed action and request user approval before using a WRITE tool.
        """;

    [McpServerPrompt(Name = "analyze_major_incident")]
    [Description("Analyzes a major IT incident without making changes.")]
    public static string AnalyzeMajorIncident(
        [Description("The incident ticket ID.")] string ticketId) => $"""
        Analyze IT Service Desk incident {ticketId}.
        Use READ tools to retrieve the ticket and investigate related
        tickets, comments, assets, support teams, and relevant knowledge.
        Summarize impact, timeline, likely contributing factors, unresolved
        questions, and recommended next steps. Do not mutate records or claim
        causality that the available evidence does not support.
        """;

    [McpServerPrompt(Name = "team_workload_summary")]
    [Description("Summarizes workload and ticket risk for an IT support team.")]
    public static string TeamWorkloadSummary(
        [Description("The support team name or ID.")] string team) => $"""
        Summarize the current IT Service Desk workload for {team}.
        Use READ tools to find the team's tickets and relevant team
        information. Report ticket counts by status and priority, overdue or
        SLA-risk work, unassigned items, and the most urgent next actions.
        Base conclusions on retrieved data and do not make changes.
        """;
}

[McpServerResourceType]
public sealed class CrmResources
{
    [McpServerResource(UriTemplate = "novalabmcp://crm/glossary", Name = "CRM & Sales glossary", MimeType = "text/markdown")]
    [Description("CRM opportunity stages, pipeline guidance, and forecast definitions.")]
    public static string Glossary() => """
        # CRM & Sales glossary

        Opportunity stages progress from Qualification through Discovery,
        Proposal, Negotiation, and Closed Won or Closed Lost. Weighted pipeline
        value is the opportunity amount multiplied by its probability. Review
        expected close date, next step, account context, and recent activities
        before assessing risk. A lead must be qualified before conversion.
        """;
}

[McpServerPromptType]
public sealed class CrmPrompts
{
    [McpServerPrompt(Name = "weekly_pipeline_review")]
    [Description("Reviews CRM pipeline and forecast for a requested period.")]
    public static string WeeklyPipelineReview(
        [Description("The date or date range to review.")] string dateRange) => $"""
        Review the Contoso CRM pipeline for {dateRange}.
        First use READ tools to inspect opportunities, stage summaries,
        accounts, and recent activities. Summarize open and weighted value by
        stage, expected closes, stalled deals, overdue next steps, and material
        forecast risks. Distinguish retrieved facts from estimates. Do not
        change records; request approval before any WRITE operation.
        """;

    [McpServerPrompt(Name = "opportunity_risk_review")]
    [Description("Assesses risks and next steps for a CRM opportunity.")]
    public static string OpportunityRiskReview(
        [Description("The opportunity ID.")] string opportunityId) => $"""
        Assess CRM opportunity {opportunityId}.
        Use READ tools to retrieve the opportunity, account, contacts, and
        recent activities. Evaluate stage, amount, probability, expected close
        date, engagement, and missing next steps. Provide evidence-based risks
        and recommended actions without changing the opportunity.
        """;

    [McpServerPrompt(Name = "prepare_account_briefing")]
    [Description("Prepares an account briefing from CRM records.")]
    public static string PrepareAccountBriefing(
        [Description("The account ID.")] string accountId) => $"""
        Prepare a concise briefing for CRM account {accountId}.
        Use READ tools to retrieve the account, its contacts, opportunities,
        and recent activities. Summarize account context, active pipeline,
        relationship coverage, recent engagement, risks, and suggested
        discussion points. Avoid inventing facts and do not modify records.
        """;
}

[McpServerResourceType]
public sealed class ProjectResources
{
    [McpServerResource(UriTemplate = "novalabmcp://projects/glossary", Name = "Project Management glossary", MimeType = "text/markdown")]
    [Description("Project health, milestone, task, and risk definitions.")]
    public static string Glossary() => """
        # Project Management glossary

        Project health is Green, Amber, or Red and reflects delivery confidence.
        Milestones track planned and actual dates. Tasks may depend on other
        tasks; blocked work should not be marked complete until dependencies
        are satisfied. Risks use probability and impact scores from 1 to 5.
        Review owner, mitigation, schedule, and budget context when assessing
        portfolio health.
        """;
}

[McpServerPromptType]
public sealed class ProjectPrompts
{
    [McpServerPrompt(Name = "portfolio_health_review")]
    [Description("Reviews project portfolio health and delivery risks.")]
    public static string PortfolioHealthReview(
        [Description("The portfolio name or ID.")] string portfolio) => $"""
        Review project portfolio {portfolio}.
        First use READ tools to inspect its projects, milestones, tasks,
        risks, and status updates. Summarize health counts, overdue milestones,
        blocked tasks, high risks, budget concerns, and projects needing
        attention. Support recommendations with retrieved evidence and do not
        make changes.
        """;

    [McpServerPrompt(Name = "project_risk_assessment")]
    [Description("Assesses delivery risks for a project.")]
    public static string ProjectRiskAssessment(
        [Description("The project ID.")] string projectId) => $"""
        Assess delivery risks for project {projectId}.
        Use READ tools to retrieve project health, milestones, tasks,
        dependencies, risks, and recent status updates. Evaluate schedule,
        scope, ownership, dependencies, and mitigation coverage. Separate
        existing risk records from newly inferred concerns. Do not create or
        update records.
        """;

    [McpServerPrompt(Name = "weekly_status_report")]
    [Description("Prepares a project status report for a reporting period.")]
    public static string WeeklyStatusReport(
        [Description("The project ID.")] string projectId,
        [Description("The week-ending date.")] string weekEnding) => $"""
        Prepare the weekly status report for project {projectId}, ending {weekEnding}.
        Use READ tools to inspect project health, milestones, tasks,
        dependencies, risks, and recent status updates. Report progress,
        completed and overdue work, upcoming milestones, blockers, risk
        changes, and decisions needed. Do not write a status update or modify
        any project record.
        """;
}

[McpServerResourceType]
public sealed class HrResources
{
    [McpServerResource(UriTemplate = "novalabmcp://hr/glossary", Name = "HR & Leave Management glossary", MimeType = "text/markdown")]
    [Description("HR department, employee, and leave request definitions.")]
    public static string Glossary() => """
        # HR & Leave Management glossary

        Employees belong to a department through departmentId and have an active flag.
        Leave requests link to an active employee through employeeId and include name,
        startDate, endDate, and status: Pending, Approved, or Rejected.
        Dates use YYYY-MM-DD; endDate must not precede startDate.
        Pending requests await a decision; only Approved requests represent approved
        absence. Use READ tools to investigate requests, employees, and departments.
        Paginate through all matching records before reporting totals or overlap.
        Do not infer leave entitlement, staffing requirements, or approval policy.
        """;
}

[McpServerPromptType]
public sealed class HrPrompts
{
    [McpServerPrompt(Name = "hr_leave_review")]
    [Description("Reviews leave requests and pending decisions for a requested period.")]
    public static string LeaveReview(
        [Description("The date or date range to review.")] string dateRange) => $"""
        Review HR leave requests for {dateRange}.
        Use READ tools to inspect leave requests, employees, and departments.
        Follow all result pages and compare startDate and endDate with the requested
        period. Summarize requests by status and department, pending decisions, and
        overlapping approved absences. Distinguish facts from potential coverage
        concerns; staffing requirements and leave entitlement are not provided.
        Do not change records; request user approval before any WRITE operation.
        """;

    [McpServerPrompt(Name = "hr_department_coverage_review")]
    [Description("Reviews department employees and approved leave overlaps without making changes.")]
    public static string DepartmentCoverageReview(
        [Description("The department name or ID.")] string department,
        [Description("The date or date range to review.")] string dateRange) => $"""
        Review potential leave coverage concerns for department {department} during {dateRange}.
        Use READ tools to identify the department and its active employees, then
        inspect their leave requests across all matching pages. Separate Approved,
        Pending, and Rejected requests and report overlapping approved absences.
        Do not assume minimum staffing levels or declare a policy violation.
        Cite relevant record IDs, identify missing context, and do not modify records.
        """;

    [McpServerPrompt(Name = "hr_leave_request_review")]
    [Description("Analyzes one leave request using its employee and department context.")]
    public static string LeaveRequestReview(
        [Description("The leave request ID.")] string requestId) => $"""
        Analyze HR leave request {requestId}.
        Use READ tools to retrieve the request, identify its employee and department,
        and inspect other requests that overlap its dates. Follow all relevant
        result pages. Summarize dates, status, employee activity, and possible
        department coverage concerns, separating evidence from assumptions.
        Do not approve, reject, delete, or otherwise change the request.
        """;
}

[McpServerResourceType]
public sealed class ProcurementResources
{
    [McpServerResource(UriTemplate = "novalabmcp://procurement/glossary", Name = "Procurement & Inventory glossary", MimeType = "text/markdown")]
    [Description("Procurement supplier, inventory, and purchase order definitions.")]
    public static string Glossary() => """
        # Procurement & Inventory glossary

        Inventory items include name, sku, quantity, and reorderLevel. Compare
        quantity with reorderLevel to identify possible replenishment needs.
        Purchase orders link supplierId to a supplier and itemId to an inventory
        item. Orders include name, a positive integer quantity, a nonnegative
        unitPrice, and status: Draft, Submitted, Received, or Cancelled.
        Order value is quantity multiplied by unitPrice. Use a record's currency
        when present; never infer a missing currency or aggregate unlike currencies.
        Draft orders are not submitted; Received and Cancelled are not outstanding.
        Do not assume changing order status adjusts inventory or infer delivery dates.
        Use READ tools and all matching pages before reporting totals or shortages.
        """;
}

[McpServerPromptType]
public sealed class ProcurementPrompts
{
    [McpServerPrompt(Name = "procurement_replenishment_review")]
    [Description("Reviews inventory against reorder levels and outstanding purchase orders.")]
    public static string ReplenishmentReview() => """
        Review procurement inventory for replenishment needs.
        Use READ tools to inspect inventory, purchase orders, and suppliers across
        all result pages. Compare quantity with reorderLevel and associate Draft
        and Submitted orders by itemId. Report low-stock items, pending quantities,
        and potential gaps without assuming delivery dates or automatic stock updates.
        Separate Draft from Submitted orders. Do not create or change orders;
        request user approval before any WRITE operation.
        """;

    [McpServerPrompt(Name = "procurement_supplier_review")]
    [Description("Summarizes a supplier's purchase orders and inventory associations.")]
    public static string SupplierReview(
        [Description("The supplier name or ID.")] string supplier) => $"""
        Review procurement supplier {supplier}.
        Use READ tools to identify the supplier, inspect its purchase orders, and
        retrieve relevant inventory through list filters. Follow all matching
        result pages. Summarize order counts, quantities, and quantity-times-unitPrice
        values by status and currency, keeping Cancelled orders separate. Report
        missing currency separately; do not infer delivery performance. Identify evidence-backed
        follow-ups without modifying records.
        """;

    [McpServerPrompt(Name = "procurement_purchase_order_review")]
    [Description("Analyzes one purchase order and its supplier and inventory context.")]
    public static string PurchaseOrderReview(
        [Description("The purchase order ID.")] string orderId) => $"""
        Analyze procurement purchase order {orderId}.
        Use READ tools to retrieve the order and inspect its linked supplier,
        inventory item, and other orders for that item. Follow all relevant pages.
        Summarize status, quantity, unitPrice, calculated order value using the
        recorded currency if present, current stock, reorder level, and potential duplicate
        replenishment. Do not infer arrival dates or automatic inventory updates.
        Do not submit, receive, cancel, delete, or otherwise change the order.
        """;
}
