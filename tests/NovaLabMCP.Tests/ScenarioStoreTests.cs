using System.Security.Claims;
using System.Text.Json.Nodes;
using NovaLabMCP.Api;

namespace NovaLabMCP.Tests;

public sealed class ScenarioStoreTests
{
    [Fact]
    public void should_seed_all_required_entities_and_minimum_counts()
    {
        var store = new ScenarioStore();

        Assert.Equal(40, store.Count("itsm", "tickets"));
        Assert.Equal(30, store.Count("itsm", "employees"));
        Assert.Equal(5, store.Count("itsm", "teams"));
        Assert.Equal(25, store.Count("itsm", "assets"));
        Assert.Equal(60, store.Count("itsm", "comments"));
        Assert.Equal(15, store.Count("itsm", "knowledge"));
        Assert.Equal(25, store.Count("crm", "accounts"));
        Assert.Equal(50, store.Count("crm", "contacts"));
        Assert.Equal(35, store.Count("crm", "leads"));
        Assert.Equal(25, store.Count("crm", "opportunities"));
        Assert.Equal(50, store.Count("crm", "activities"));
        Assert.Equal(12, store.Count("crm", "products"));
        Assert.Equal(3, store.Count("crm", "sales-teams"));
        Assert.Equal(4, store.Count("projects", "portfolios"));
        Assert.Equal(12, store.Count("projects", "projects"));
        Assert.Equal(25, store.Count("projects", "milestones"));
        Assert.Equal(80, store.Count("projects", "tasks"));
        Assert.Equal(20, store.Count("projects", "team-members"));
        Assert.Equal(18, store.Count("projects", "risks"));
        Assert.Equal(20, store.Count("projects", "status-updates"));
    }

    [Theory]
    [InlineData("hr", "HR & Leave Management", new[] { "departments", "employees", "leave-requests" })]
    [InlineData("procurement", "Procurement & Inventory", new[] { "suppliers", "inventory", "purchase-orders" })]
    public void Scenarios_NewScenario_ExposesTitleAndEntities(string scenario, string title, string[] entities)
    {
        var store = new ScenarioStore();
        var discovered = Assert.Single(store.Scenarios()["items"]!.AsArray(), item => item!["id"]!.ToString() == scenario)!;

        Assert.Equal(title, discovered["name"]!.ToString());
        Assert.Equal(entities, ScenarioStore.Entities[scenario]);
        Assert.Equal(entities, discovered["entities"]!.AsArray().Select(entity => entity!.ToString()));
    }

    [Theory]
    [InlineData("hr", "departments", 5)]
    [InlineData("hr", "employees", 20)]
    [InlineData("hr", "leave-requests", 25)]
    [InlineData("procurement", "suppliers", 10)]
    [InlineData("procurement", "inventory", 20)]
    [InlineData("procurement", "purchase-orders", 25)]
    public void SeedData_NewEntity_HasDeterministicValidRecords(string scenario, string entity, int count)
    {
        var store = new ScenarioStore();
        var items = store.List(scenario, entity, 1, 50, null, null, null, null, null)["items"]!.AsArray();

        Assert.Equal(count, store.Count(scenario, entity));
        Assert.Equal(count, items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i]!.AsObject();
            var id = $"{scenario}-{entity}-{i + 1:000}";
            Assert.Equal(id, item["id"]!.ToString());
            Assert.False(string.IsNullOrWhiteSpace(item["name"]!.ToString()));
            Assert.NotNull(store.Update(scenario, entity, id, item));
        }
    }

    [Theory]
    [InlineData("hr", "departments")]
    [InlineData("hr", "employees")]
    [InlineData("hr", "leave-requests")]
    [InlineData("procurement", "suppliers")]
    [InlineData("procurement", "inventory")]
    [InlineData("procurement", "purchase-orders")]
    public void Crud_NewEntity_PreservesIsolationAndDefensiveCopies(string scenario, string entity)
    {
        var store = new ScenarioStore();
        var otherStore = new ScenarioStore();
        var originalCount = store.Count(scenario, entity);
        var input = store.Get(scenario, entity, $"{scenario}-{entity}-001")!;
        input["name"] = "Synthetic CRUD record";

        var created = store.Create(scenario, entity, input);
        var id = created["id"]!.ToString();
        Assert.NotEqual(input["id"]!.ToString(), id);
        input["name"] = "Changed input";
        created["name"] = "Changed result";
        var listed = store.List(scenario, entity, 1, 50, "Synthetic CRUD record", null, null, null, null)["items"]!.AsArray();
        Assert.Single(listed);
        listed[0]!["name"] = "Changed list result";
        Assert.Equal("Synthetic CRUD record", store.Get(scenario, entity, id)!["name"]!.ToString());
        Assert.Null(otherStore.Get(scenario, entity, id));
        if (entity == "employees")
        {
            Assert.Null(store.Get("itsm", "employees", id));
            Assert.Equal(30, store.Count("itsm", "employees"));
        }

        var updated = store.Update(scenario, entity, id, new JsonObject { ["name"] = "Updated CRUD record", ["id"] = "ignored" })!;
        Assert.Equal(id, updated["id"]!.ToString());
        Assert.Equal("Updated CRUD record", store.Get(scenario, entity, id)!["name"]!.ToString());
        updated["name"] = "Changed update result";
        Assert.Equal("Updated CRUD record", store.Get(scenario, entity, id)!["name"]!.ToString());
        Assert.True(store.Delete(scenario, entity, id));
        Assert.Null(store.Get(scenario, entity, id));
        Assert.False(store.Delete(scenario, entity, id));
        Assert.Equal(originalCount, store.Count(scenario, entity));
    }

    [Theory]
    [InlineData("hr", "leave-requests", "Pending", 9)]
    [InlineData("procurement", "purchase-orders", "Submitted", 6)]
    public void List_NewScenario_CombinesSearchFilterSortAndPagination(string scenario, string entity, string status, int total)
    {
        var store = new ScenarioStore();
        var page = store.List(scenario, entity, 2, 4, status.ToLowerInvariant(), "name", "desc", "status", status);
        var all = store.List(scenario, entity, 1, 50, status.ToLowerInvariant(), "name", "desc", "status", status)["items"]!.AsArray();

        Assert.Equal(total, page["totalCount"]!.GetValue<int>());
        Assert.Equal((int)Math.Ceiling(total / 4d), page["totalPages"]!.GetValue<int>());
        Assert.Equal(all.Skip(4).Take(4).Select(item => item!["id"]!.ToString()),
            page["items"]!.AsArray().Select(item => item!["id"]!.ToString()));
        Assert.All(page["items"]!.AsArray(), item => Assert.Equal(status, item!["status"]!.ToString()));
    }

    [Theory]
    [InlineData("hr", "departments", """{"name":" "}""", "name is required.")]
    [InlineData("hr", "employees", """{"name":null}""", "name is required.")]
    [InlineData("hr", "leave-requests", """{"name":""}""", "name is required.")]
    [InlineData("procurement", "suppliers", """{"name":null}""", "name is required.")]
    [InlineData("procurement", "inventory", """{"name":""}""", "name is required.")]
    [InlineData("procurement", "purchase-orders", """{"name":" "}""", "name is required.")]
    [InlineData("hr", "employees", """{"departmentId":null}""", "Employees require an existing HR department.")]
    [InlineData("hr", "employees", """{"departmentId":"itsm-teams-001"}""", "Employees require an existing HR department.")]
    [InlineData("hr", "employees", """{"active":null}""", "Employee active must be a boolean.")]
    [InlineData("hr", "employees", """{"active":"true"}""", "Employee active must be a boolean.")]
    [InlineData("hr", "leave-requests", """{"employeeId":"itsm-employees-001"}""", "Leave requests require an active HR employee.")]
    [InlineData("hr", "leave-requests", """{"employeeId":"projects-team-members-001"}""", "Leave requests require an active HR employee.")]
    [InlineData("hr", "leave-requests", """{"employeeId":"hr-employees-019"}""", "Leave requests require an active HR employee.")]
    [InlineData("hr", "leave-requests", """{"employeeId":null}""", "Leave requests require an active HR employee.")]
    [InlineData("hr", "leave-requests", """{"startDate":"2026-02-30"}""", "Leave startDate and endDate must be valid dates in yyyy-MM-dd format.")]
    [InlineData("hr", "leave-requests", """{"endDate":null}""", "Leave startDate and endDate must be valid dates in yyyy-MM-dd format.")]
    [InlineData("hr", "leave-requests", """{"endDate":"03/02/2026"}""", "Leave startDate and endDate must be valid dates in yyyy-MM-dd format.")]
    [InlineData("hr", "leave-requests", """{"startDate":"2026-04-01","endDate":"2026-03-01"}""", "Leave startDate must be on or before endDate.")]
    [InlineData("hr", "leave-requests", """{"status":"Cancelled"}""", "Leave status must be Pending, Approved, or Rejected.")]
    [InlineData("hr", "leave-requests", """{"status":null}""", "Leave status must be Pending, Approved, or Rejected.")]
    [InlineData("procurement", "inventory", """{"quantity":-1}""", "Inventory quantity and reorderLevel must be non-negative whole numbers.")]
    [InlineData("procurement", "inventory", """{"quantity":1.5}""", "Inventory quantity and reorderLevel must be non-negative whole numbers.")]
    [InlineData("procurement", "inventory", """{"quantity":null}""", "Inventory quantity and reorderLevel must be non-negative whole numbers.")]
    [InlineData("procurement", "inventory", """{"reorderLevel":-1}""", "Inventory quantity and reorderLevel must be non-negative whole numbers.")]
    [InlineData("procurement", "inventory", """{"reorderLevel":0.5}""", "Inventory quantity and reorderLevel must be non-negative whole numbers.")]
    [InlineData("procurement", "inventory", """{"reorderLevel":"invalid"}""", "Inventory quantity and reorderLevel must be non-negative whole numbers.")]
    [InlineData("procurement", "purchase-orders", """{"supplierId":"crm-accounts-001"}""", "Purchase orders require an existing procurement supplier and inventory item.")]
    [InlineData("procurement", "purchase-orders", """{"itemId":"itsm-assets-001"}""", "Purchase orders require an existing procurement supplier and inventory item.")]
    [InlineData("procurement", "purchase-orders", """{"supplierId":null}""", "Purchase orders require an existing procurement supplier and inventory item.")]
    [InlineData("procurement", "purchase-orders", """{"quantity":0}""", "Purchase order quantity must be a positive whole number.")]
    [InlineData("procurement", "purchase-orders", """{"quantity":-1}""", "Purchase order quantity must be a positive whole number.")]
    [InlineData("procurement", "purchase-orders", """{"quantity":2.5}""", "Purchase order quantity must be a positive whole number.")]
    [InlineData("procurement", "purchase-orders", """{"quantity":null}""", "Purchase order quantity must be a positive whole number.")]
    [InlineData("procurement", "purchase-orders", """{"unitPrice":-0.01}""", "Purchase order unitPrice must be non-negative.")]
    [InlineData("procurement", "purchase-orders", """{"unitPrice":"invalid"}""", "Purchase order unitPrice must be non-negative.")]
    [InlineData("procurement", "purchase-orders", """{"status":"Approved"}""", "Purchase order status must be Draft, Submitted, Received, or Cancelled.")]
    [InlineData("procurement", "purchase-orders", """{"status":null}""", "Purchase order status must be Draft, Submitted, Received, or Cancelled.")]
    public void CreateAndUpdate_InvalidNewRecord_RejectWithoutMutation(string scenario, string entity, string changesJson, string message)
    {
        var store = new ScenarioStore();
        var id = $"{scenario}-{entity}-001";
        var original = store.Get(scenario, entity, id)!;
        var count = store.Count(scenario, entity);
        var changes = JsonNode.Parse(changesJson)!.AsObject();
        var input = original.DeepClone().AsObject();
        foreach (var (key, value) in changes)
        {
            input[key] = value?.DeepClone();
        }

        Assert.Equal(message, Assert.Throws<ArgumentException>(() => store.Create(scenario, entity, input)).Message);
        Assert.Equal(message, Assert.Throws<ArgumentException>(() => store.Update(scenario, entity, id, changes)).Message);
        Assert.Equal(count, store.Count(scenario, entity));
        Assert.True(JsonNode.DeepEquals(original, store.Get(scenario, entity, id)));
    }

    [Fact]
    public void Update_EmployeeWithLeaveRequests_PreventsDeactivation()
    {
        var store = new ScenarioStore();

        var error = Assert.Throws<ArgumentException>(() =>
            store.Update("hr", "employees", "hr-employees-001", new JsonObject { ["active"] = false }));

        Assert.Equal("Employees with leave requests must remain active.", error.Message);
        Assert.True(store.Get("hr", "employees", "hr-employees-001")!["active"]!.GetValue<bool>());
        Assert.NotNull(store.Update("hr", "employees", "hr-employees-020", new JsonObject { ["active"] = true }));
    }

    [Fact]
    public void CreateAndUpdate_NewRecords_AcceptNumericAndDateBoundaries()
    {
        var store = new ScenarioStore();
        var inventory = store.Create("procurement", "inventory", new JsonObject
        {
            ["name"] = "Replacement stock", ["sku"] = "TEST-001", ["quantity"] = 0, ["reorderLevel"] = 0
        });
        var order = store.Create("procurement", "purchase-orders", new JsonObject
        {
            ["name"] = "Warranty replacement", ["supplierId"] = "procurement-suppliers-001",
            ["itemId"] = inventory["id"]!.ToString(), ["quantity"] = 1, ["unitPrice"] = 0, ["status"] = "Draft"
        });
        Assert.NotNull(store.Update("procurement", "purchase-orders", order["id"]!.ToString(), new JsonObject { ["unitPrice"] = 12.75m }));

        var leave = store.Create("hr", "leave-requests", new JsonObject
        {
            ["name"] = "One day leave", ["employeeId"] = "hr-employees-001",
            ["startDate"] = "2028-02-29", ["endDate"] = "2028-02-29", ["status"] = "Pending"
        });
        Assert.NotNull(store.Update("hr", "leave-requests", leave["id"]!.ToString(), new JsonObject { ["status"] = "Approved" }));
    }

    [Theory]
    [InlineData("hr", "departments", "employees", "departmentId", 1)]
    [InlineData("hr", "employees", "leave-requests", "employeeId", 2)]
    [InlineData("procurement", "suppliers", "purchase-orders", "supplierId", 3)]
    [InlineData("procurement", "inventory", "purchase-orders", "itemId", 4)]
    public void Delete_ReferencedParent_RequiresRemovingAllChildrenAndResetRestoresSeeds(
        string scenario, string entity, string childEntity, string referenceField, int recordNumber)
    {
        var store = new ScenarioStore();
        var id = $"{scenario}-{entity}-{recordNumber:000}";
        var count = store.Count(scenario, entity);
        var children = store.List(scenario, childEntity, 1, 50, null, null, null, referenceField, id)["items"]!.AsArray();
        Assert.NotEmpty(children);
        Assert.Throws<InvalidOperationException>(() => store.Delete(scenario, entity, id));
        Assert.Equal(count, store.Count(scenario, entity));

        foreach (var child in children)
        {
            if (childEntity == "employees")
            {
                var requests = store.List("hr", "leave-requests", 1, 50, null, null, null, "employeeId", child!["id"]!.ToString())["items"]!.AsArray();
                foreach (var request in requests)
                {
                    Assert.True(store.Delete("hr", "leave-requests", request!["id"]!.ToString()));
                }
            }

            Assert.True(store.Delete(scenario, childEntity, child!["id"]!.ToString()));
        }

        Assert.True(store.Delete(scenario, entity, id));
        store.Reset();
        Assert.Equal(count, store.Count(scenario, entity));
        Assert.NotNull(store.Get(scenario, entity, id));
        Assert.Equal(children.Count,
            store.List(scenario, childEntity, 1, 50, null, null, null, referenceField, id)["totalCount"]!.GetValue<int>());
        Assert.Throws<InvalidOperationException>(() => store.Delete(scenario, entity, id));
    }

    [Fact]
    public void should_return_defensive_copies_when_a_record_is_read()
    {
        var store = new ScenarioStore();
        var copy = store.Get("itsm", "tickets", "itsm-tickets-001")!;
        copy["title"] = "Changed by caller";

        Assert.NotEqual("Changed by caller", store.Get("itsm", "tickets", "itsm-tickets-001")!["title"]!.ToString());
    }

    [Fact]
    public void should_page_search_sort_and_reject_unsupported_sort_fields()
    {
        var store = new ScenarioStore();
        var page = store.List("crm", "accounts", 1, 1, "market", "name", "asc", null, null);

        Assert.Equal(1, page["page"]!.GetValue<int>());
        Assert.Equal(1, page["pageSize"]!.GetValue<int>());
        Assert.Equal(2, page["totalCount"]!.GetValue<int>());
        Assert.Throws<ArgumentException>(() => store.List("crm", "accounts", 1, 10, null, "DROP TABLE", "asc", null, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => store.List("crm", "accounts", 1, 500, null, null, null, null, null));
    }

    [Fact]
    public void should_require_impact_and_team_for_critical_tickets()
    {
        var store = new ScenarioStore();
        var ticket = new JsonObject
        {
            ["title"] = "Critical payroll access incident",
            ["status"] = "New",
            ["priority"] = "P1",
            ["requesterId"] = "itsm-employees-001"
        };

        var error = Assert.Throws<ArgumentException>(() => store.Create("itsm", "tickets", ticket));

        Assert.Contains("impact statement", error.Message);
    }

    [Fact]
    public void should_block_deleting_accounts_with_linked_contacts()
    {
        var store = new ScenarioStore();

        Assert.Throws<InvalidOperationException>(() => store.Delete("crm", "accounts", "crm-accounts-001"));
    }

    [Fact]
    public void should_reject_circular_or_unresolved_task_dependencies()
    {
        var store = new ScenarioStore();
        var firstTask = store.Get("projects", "tasks", "projects-tasks-001")!;
        firstTask["dependencies"] = new JsonArray("projects-tasks-001");

        Assert.Throws<ArgumentException>(() => store.Update("projects", "tasks", "projects-tasks-001", firstTask));

        var blockedTask = new JsonObject
        {
            ["name"] = "Complete validated integration",
            ["projectId"] = "projects-projects-001",
            ["status"] = "Completed",
            ["completedAt"] = "2026-03-01T12:00:00Z",
            ["dependencies"] = new JsonArray("projects-tasks-002")
        };
        Assert.Throws<ArgumentException>(() => store.Create("projects", "tasks", blockedTask));
    }

    [Fact]
    public void should_keep_read_and_write_mcp_catalogs_separate()
    {
        var readTools = McpCatalog.Tools.Where(name => name.StartsWith("read_itsm_", StringComparison.Ordinal)).ToArray();
        var writeTools = McpCatalog.Tools.Where(name => name.StartsWith("write_itsm_", StringComparison.Ordinal)).ToArray();

        Assert.Contains("read_itsm_list_tickets", readTools);
        Assert.DoesNotContain(readTools, name => name.StartsWith("write_", StringComparison.Ordinal));
        Assert.Contains("write_itsm_create_ticket", writeTools);
        Assert.DoesNotContain(writeTools, name => name.StartsWith("read_", StringComparison.Ordinal));
    }

    [Fact]
    public void should_log_one_redacted_activity_event_for_success_and_failure()
    {
        var activity = new McpActivityBuffer(10);
        var caller = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "demo-user"), new Claim(ClaimTypes.Role, "DemoViewer")], "test"));

        Assert.Equal("safe", activity.Track(caller, "READ", "itsm", "read_itsm_list_tickets", "{\"query\":\"omitted\"}", () => "safe"));
        var error = Assert.Throws<ModelContextProtocol.McpException>(() => activity.Track<string>(caller, "WRITE", "crm", "write_crm_create_lead", "{}", () => throw new ArgumentException("invalid")));
        Assert.Equal("invalid", error.Message);

        var events = activity.List();
        Assert.Equal(2, events.Count);
        Assert.Equal("ValidationError", events[0].Outcome);
        Assert.Equal("Success", events[1].Outcome);
        Assert.DoesNotContain("omitted", events[1].InputSummary, StringComparison.Ordinal);
    }

}
