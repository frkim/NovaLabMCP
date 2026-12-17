import assert from "node:assert/strict";
import test from "node:test";
import { argumentSuggestions, schemaTemplate } from "./mcp-suggestions.ts";

const listSchema = {
  type: "object",
  properties: {
    page: { type: "integer", default: 1 },
    pageSize: { type: "integer", default: 10 },
    query: { type: ["string", "null"], default: null },
    order: { type: ["string", "null"], default: null },
  },
};

test("offers curated, seed-aware queries before schema templates", () => {
  const suggestions = argumentSuggestions("read_itsm_list_tickets", listSchema);
  assert.deepEqual(suggestions[0].arguments, {
    filterBy: "priority",
    filter: "P1",
    sort: "dueAt",
    order: "asc",
  });
  assert.deepEqual(suggestions.at(-1), {
    label: "All arguments (template)",
    arguments: { page: 1, pageSize: 10, query: "", order: "asc" },
  });
});

test("derives required-argument templates for tools without examples", () => {
  const schema = {
    properties: { id: { type: "string" }, confirm: { type: "boolean" } },
    required: ["id"],
  };
  assert.deepEqual(argumentSuggestions("custom_tool", schema)[0], {
    label: "Required arguments only",
    arguments: { id: "" },
  });
  assert.deepEqual(schemaTemplate(schema, false), { id: "", confirm: false });
  assert.deepEqual(argumentSuggestions("custom_tool", {}), [
    { label: "No arguments", arguments: {} },
  ]);
});

test("offers complete HR and procurement workflow payloads", () => {
  const leave = argumentSuggestions("write_hr_create_leave_request", {})[0]
    .arguments.request;
  assert.equal(leave.employeeId, "hr-employees-001");
  assert.equal(leave.status, "Pending");
  assert.ok(Date.parse(leave.startDate) <= Date.parse(leave.endDate));
  assert.deepEqual(
    argumentSuggestions("write_hr_update_leave_request", {})[0].arguments,
    { id: "hr-leave-requests-001", changes: { status: "Approved" } },
  );

  const order = argumentSuggestions(
    "write_procurement_create_purchase_order",
    {},
  )[0].arguments.order;
  assert.equal(order.supplierId, "procurement-suppliers-001");
  assert.equal(order.itemId, "procurement-inventory-001");
  assert.ok(Number.isInteger(order.quantity) && order.quantity > 0);
  assert.ok(order.unitPrice >= 0);
  assert.deepEqual(
    argumentSuggestions("write_procurement_update_purchase_order", {})[0]
      .arguments,
    {
      id: "procurement-purchase-orders-001",
      changes: { status: "Submitted" },
    },
  );
});
