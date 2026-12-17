using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace NovaLabMCP.Api;

[McpServerToolType]
public sealed class HrReadOnlyTools
{
    [McpServerTool(Name = "read_hr_list_departments", Title = "List HR departments", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READ: Lists HR departments with bounded pagination, search, sorting, and filtering.")]
    public static string ListDepartments(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "hr", "departments", "read_hr_list_departments", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "read_hr_list_employees", Title = "List HR employees", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READ: Lists HR employees and their department and active status.")]
    public static string ListEmployees(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "hr", "employees", "read_hr_list_employees", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "read_hr_list_leave_requests", Title = "List leave requests", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READ: Lists employee leave requests with bounded pagination, search, sorting, and filtering.")]
    public static string ListLeaveRequests(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "hr", "leave-requests", "read_hr_list_leave_requests", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "read_hr_get_leave_request", Title = "Get leave request", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READ: Retrieves an employee leave request by ID.")]
    public static string GetLeaveRequest(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Leave request ID, for example hr-leave-requests-001.")] string id) =>
        McpToolCalls.Get(store, activity, caller, "hr", "leave-requests", id, "read_hr_get_leave_request");
}

[McpServerToolType]
public sealed class HrReadWriteTools
{
    [McpServerTool(Name = "write_hr_create_leave_request", Title = "Create leave request", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("WRITE: Creates a leave request after validating its employee, dates, and status.")]
    public static string CreateLeaveRequest(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Leave request fields: name, employeeId (active employee, for example hr-employees-001), startDate, endDate, and status (Pending, Approved, Rejected). Dates use YYYY-MM-DD and endDate must not precede startDate.")] JsonObject request) =>
        McpToolCalls.Write(store, activity, caller, "hr", "leave-requests", "create", "write_hr_create_leave_request", fields: request);

    [McpServerTool(Name = "write_hr_update_leave_request", Title = "Update leave request", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("WRITE: Updates a leave request after validating its employee, dates, and status.")]
    public static string UpdateLeaveRequest(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Leave request ID, for example hr-leave-requests-001.")] string id,
        [Description(ToolText.Changes + " Leave request fields: name, employeeId (active employee), startDate and endDate (YYYY-MM-DD, endDate must not precede startDate), status (Pending, Approved, Rejected).")] JsonObject changes) =>
        McpToolCalls.Write(store, activity, caller, "hr", "leave-requests", "update", "write_hr_update_leave_request", id, changes);

    [McpServerTool(Name = "write_hr_delete_leave_request", Title = "Delete leave request", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("WRITE: Deletes a leave request after explicit confirmation.")]
    public static string DeleteLeaveRequest(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Leave request ID, for example hr-leave-requests-001.")] string id,
        [Description(ToolText.Confirm)] bool confirm) =>
        McpToolCalls.Write(store, activity, caller, "hr", "leave-requests", "delete", "write_hr_delete_leave_request", id, confirm: confirm);
}

[McpServerToolType]
public sealed class ProcurementReadOnlyTools
{
    [McpServerTool(Name = "read_procurement_list_suppliers", Title = "List procurement suppliers", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READ: Lists procurement suppliers with bounded pagination, search, sorting, and filtering.")]
    public static string ListSuppliers(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "procurement", "suppliers", "read_procurement_list_suppliers", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "read_procurement_list_inventory", Title = "List inventory", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READ: Lists inventory items including SKU, quantity, and reorder level.")]
    public static string ListInventory(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "procurement", "inventory", "read_procurement_list_inventory", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "read_procurement_list_purchase_orders", Title = "List purchase orders", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READ: Lists purchase orders with bounded pagination, search, sorting, and filtering.")]
    public static string ListPurchaseOrders(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description(ToolText.Page)] int page = 1, [Description(ToolText.PageSize)] int pageSize = 10, [Description(ToolText.Query)] string? query = null,
        [Description(ToolText.Sort)] string? sort = null, [Description(ToolText.Order)] string? order = null,
        [Description(ToolText.FilterBy)] string? filterBy = null, [Description(ToolText.Filter)] string? filter = null) =>
        McpToolCalls.List(store, activity, caller, "procurement", "purchase-orders", "read_procurement_list_purchase_orders", page, pageSize, query, sort, order, filterBy, filter);

    [McpServerTool(Name = "read_procurement_get_purchase_order", Title = "Get purchase order", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false), Description("READ: Retrieves a purchase order by ID.")]
    public static string GetPurchaseOrder(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Purchase order ID, for example procurement-purchase-orders-001.")] string id) =>
        McpToolCalls.Get(store, activity, caller, "procurement", "purchase-orders", id, "read_procurement_get_purchase_order");
}

[McpServerToolType]
public sealed class ProcurementReadWriteTools
{
    [McpServerTool(Name = "write_procurement_create_purchase_order", Title = "Create purchase order", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false), Description("WRITE: Creates a purchase order with validated supplier, inventory item, quantity, price, and status.")]
    public static string CreatePurchaseOrder(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Purchase order fields: name, supplierId (for example procurement-suppliers-001), itemId (for example procurement-inventory-001), quantity (positive integer), unitPrice (nonnegative), status (Draft, Submitted, Received, Cancelled).")] JsonObject order) =>
        McpToolCalls.Write(store, activity, caller, "procurement", "purchase-orders", "create", "write_procurement_create_purchase_order", fields: order);

    [McpServerTool(Name = "write_procurement_update_purchase_order", Title = "Update purchase order", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("WRITE: Updates a purchase order with validated supplier, inventory item, quantity, price, and status.")]
    public static string UpdatePurchaseOrder(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Purchase order ID, for example procurement-purchase-orders-001.")] string id,
        [Description(ToolText.Changes + " Purchase order fields: name, supplierId, itemId, quantity (positive integer), unitPrice (nonnegative), status (Draft, Submitted, Received, Cancelled).")] JsonObject changes) =>
        McpToolCalls.Write(store, activity, caller, "procurement", "purchase-orders", "update", "write_procurement_update_purchase_order", id, changes);

    [McpServerTool(Name = "write_procurement_delete_purchase_order", Title = "Delete purchase order", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false), Description("WRITE: Deletes a purchase order after explicit confirmation.")]
    public static string DeletePurchaseOrder(ScenarioStore store, McpActivityBuffer activity, ClaimsPrincipal caller,
        [Description("Purchase order ID, for example procurement-purchase-orders-001.")] string id,
        [Description(ToolText.Confirm)] bool confirm) =>
        McpToolCalls.Write(store, activity, caller, "procurement", "purchase-orders", "delete", "write_procurement_delete_purchase_order", id, confirm: confirm);
}
