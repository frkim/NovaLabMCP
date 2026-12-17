type RouteContext = {
  params: Promise<{ path: string[] }>;
};

const scenarios = ["itsm", "crm", "projects", "hr", "procurement"];

async function forward(request: Request, context: RouteContext) {
  const target = process.env.API_PROXY_TARGET;
  if (!target) {
    return Response.json(
      { title: "The API proxy is not configured." },
      { status: 503 },
    );
  }

  const { path } = await context.params;
  const isMcpRequest = path[0] === "mcp";
  const isResourceMetadata = path[0] === ".well-known";
  if (
    isResourceMetadata &&
    (path[1] !== "oauth-protected-resource" ||
      ![2, 5].includes(path.length) ||
      (path.length === 5 &&
        (path[2] !== "mcp" ||
          !["read", "write"].includes(path[3]) ||
          !scenarios.includes(path[4]))))
  ) {
    return Response.json({ title: "Not found." }, { status: 404 });
  }
  if (isResourceMetadata && request.method !== "GET") {
    return new Response(null, { status: 405, headers: { Allow: "GET" } });
  }
  if (
    isMcpRequest &&
    (path.length !== 3 ||
      !["read", "write"].includes(path[1]) ||
      !scenarios.includes(path[2]))
  ) {
    return Response.json(
      { title: "The MCP endpoint was not found." },
      { status: 404 },
    );
  }
  if (isMcpRequest && request.method !== "POST") {
    return new Response(null, { status: 405, headers: { Allow: "POST" } });
  }

  const incoming = new URL(request.url);
  const destinationPath =
    isMcpRequest || isResourceMetadata
      ? path.map(encodeURIComponent).join("/")
      : `api/${path.map(encodeURIComponent).join("/")}`;
  const destination = new URL(
    `${target.replace(/\/+$/, "")}/${destinationPath}`,
  );
  destination.search = incoming.search;

  const headers = new Headers(request.headers);
  const publicHost = request.headers.get("host") ?? incoming.host;
  for (const header of [
    "connection",
    "content-length",
    "host",
    "transfer-encoding",
  ]) {
    headers.delete(header);
  }
  // Lets the API report the public frontend URLs (activity log, OAuth resource metadata).
  headers.set("x-forwarded-host", publicHost);
  headers.set("x-forwarded-prefix", "/api");
  if (!headers.has("x-forwarded-proto")) {
    headers.set("x-forwarded-proto", incoming.protocol.replace(":", ""));
  }

  const body =
    request.method === "GET" || request.method === "HEAD"
      ? undefined
      : await request.arrayBuffer();
  const response = await fetch(destination, {
    method: request.method,
    headers,
    body,
    cache: "no-store",
    redirect: "manual",
  });
  const responseHeaders = new Headers();
  for (const header of [
    "cache-control",
    "content-type",
    "location",
    "retry-after",
    "www-authenticate",
  ]) {
    const value = response.headers.get(header);
    if (value) responseHeaders.set(header, value);
  }

  return new Response(response.body, {
    status: response.status,
    headers: responseHeaders,
  });
}

export const GET = forward;
export const POST = forward;
export const PATCH = forward;
export const DELETE = forward;
