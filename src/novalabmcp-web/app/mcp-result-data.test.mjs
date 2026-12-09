import assert from "node:assert/strict";
import test from "node:test";
import { prettyResult, resultRows } from "./mcp-result-data.ts";

test("extracts paged records and standalone objects from MCP text blocks", () => {
  const first = { id: "1", nested: { active: true } };
  const second = { id: "2", title: "Record" };
  assert.deepEqual(
    resultRows({
      content: [
        {
          type: "text",
          text: JSON.stringify({ items: [first, second], totalCount: 2 }),
        },
        { type: "text", text: JSON.stringify(second) },
      ],
    }),
    [[first, second], [second]],
  );
});

test("handles arrays and empty pages without inventing records", () => {
  assert.deepEqual(
    resultRows({
      content: [
        { type: "text", text: '[{"id":1}]' },
        { type: "text", text: '{"items":[]}' },
      ],
    }),
    [[{ id: 1 }], []],
  );
});

test("leaves errors and unsupported or malformed content to the raw response", () => {
  assert.deepEqual(
    resultRows({
      isError: true,
      content: [{ type: "text", text: '{"id":1}' }],
    }),
    [],
  );
  assert.deepEqual(
    resultRows({
      content: [
        { type: "text", text: "not JSON" },
        { type: "text", text: "[1,2]" },
        { type: "image", data: "example" },
      ],
    }),
    [],
  );
});

test("expands JSON text blocks for pretty display and keeps other blocks", () => {
  assert.deepEqual(
    prettyResult({
      isError: false,
      content: [
        { type: "text", text: '{"items":[{"id":1}]}' },
        { type: "text", text: "plain message" },
      ],
    }),
    {
      isError: false,
      content: [
        { type: "text", text: { items: [{ id: 1 }] } },
        { type: "text", text: "plain message" },
      ],
    },
  );
});
