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
  const suggestions = argumentSuggestions(
    "readonly_itsm_list_tickets",
    listSchema,
  );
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
