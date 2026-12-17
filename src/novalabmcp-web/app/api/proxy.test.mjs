import assert from "node:assert/strict";
import test from "node:test";
import { GET, POST } from "./[...path]/route.ts";

test("proxies new scenario MCP and OAuth metadata routes", async (t) => {
  const previousTarget = process.env.API_PROXY_TARGET;
  process.env.API_PROXY_TARGET = "https://api.example.invalid";
  t.after(() => {
    if (previousTarget === undefined) delete process.env.API_PROXY_TARGET;
    else process.env.API_PROXY_TARGET = previousTarget;
  });
  const destinations = [];
  t.mock.method(globalThis, "fetch", async (url) => {
    destinations.push(String(url));
    return Response.json({ ok: true });
  });

  for (const scenario of ["hr", "procurement"]) {
    for (const capability of ["read", "write"]) {
      const path = ["mcp", capability, scenario];
      const response = await POST(
        new Request(`https://web.example/api/${path.join("/")}`, {
          method: "POST",
          body: '{"jsonrpc":"2.0","id":1,"method":"tools/list"}',
        }),
        { params: Promise.resolve({ path }) },
      );
      assert.equal(response.status, 200);
      assert.equal(
        destinations.at(-1),
        `https://api.example.invalid/mcp/${capability}/${scenario}`,
      );
      const metadata = [".well-known", "oauth-protected-resource", ...path];
      assert.equal(
        (
          await GET(
            new Request(`https://web.example/api/${metadata.join("/")}`),
            { params: Promise.resolve({ path: metadata }) },
          )
        ).status,
        200,
      );
      assert.equal(
        destinations.at(-1),
        `https://api.example.invalid/${metadata.join("/")}`,
      );
    }
  }
  assert.equal(destinations.length, 8);

  for (const path of [
    ["mcp", "read", "unknown"],
    [".well-known", "oauth-protected-resource", "mcp", "read", "unknown"],
  ]) {
    assert.equal(
      (
        await GET(new Request("https://web.example/api/invalid"), {
          params: Promise.resolve({ path }),
        })
      ).status,
      404,
    );
  }
  assert.equal(destinations.length, 8);
});
