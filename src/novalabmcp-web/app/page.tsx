"use client";

import ApiOutlinedIcon from "@mui/icons-material/ApiOutlined";
import FilterListIcon from "@mui/icons-material/FilterList";
import {
  Alert,
  AppBar,
  Avatar,
  Box,
  Button,
  Card,
  CardContent,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Divider,
  Drawer,
  FormControl,
  IconButton,
  InputLabel,
  MenuItem,
  Select,
  Snackbar,
  Stack,
  Tab,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  TableSortLabel,
  Tabs,
  TextField,
  Toolbar,
  Tooltip,
  Typography,
} from "@mui/material";
import { useTheme } from "@mui/material/styles";
import {
  DataGrid,
  type GridColDef,
  type GridPaginationModel,
  type GridSortModel,
} from "@mui/x-data-grid";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { HighlightedJson } from "./JsonView";
import McpResultDisplay from "./McpResultDisplay";
import {
  argumentSuggestions,
  schemaProperties,
  schemaTemplate,
} from "./mcp-suggestions";
import { useAuth, useSettings, useThemePreference } from "./providers";
import { SettingsMenu } from "./settings-menu";

type ScenarioId = "itsm" | "crm" | "projects" | "hr" | "procurement";
type RecordData = Record<string, unknown> & { id: string };
type PageResult = {
  items: RecordData[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
};
type ActivityEvent = {
  id: string;
  startedAt: string;
  completedAt: string;
  correlationId: string;
  capability: string;
  scenario: string;
  tool: string;
  url: string;
  caller: string;
  inputSummary: string;
  outcome: string;
  durationMs: number;
  resultSummary: string;
  errorCode?: string;
};
type ActivitySortKey =
  | "startedAt"
  | "capability"
  | "scenario"
  | "tool"
  | "url"
  | "caller"
  | "durationMs"
  | "outcome";
type McpCapability = "read" | "write";
type McpAnnotations = {
  readOnlyHint?: boolean;
  destructiveHint?: boolean;
  idempotentHint?: boolean;
  openWorldHint?: boolean;
};
type McpTool = {
  name: string;
  title?: string;
  description?: string;
  inputSchema?: unknown;
  annotations?: McpAnnotations;
};
type McpOperation = McpTool & {
  capability: "READ" | "WRITE";
  endpoint: string;
  method: string;
};
type McpPreset = {
  id: string;
  label: string;
  tool: string;
  arguments: Record<string, unknown>;
};

const API = (
  process.env.NEXT_PUBLIC_API_URL ??
  (process.env.NODE_ENV === "development" ? "http://localhost:5290" : "")
).replace(/\/+$/, "");
const SCENARIOS: Record<
  ScenarioId,
  { label: string; caption: string; entities: string[] }
> = {
  itsm: {
    label: "IT Service Desk",
    caption: "Contoso IT Service Desk",
    entities: [
      "tickets",
      "employees",
      "teams",
      "assets",
      "comments",
      "knowledge",
    ],
  },
  crm: {
    label: "CRM & Sales",
    caption: "Contoso CRM & Sales",
    entities: [
      "accounts",
      "contacts",
      "leads",
      "opportunities",
      "activities",
      "products",
      "sales-teams",
    ],
  },
  projects: {
    label: "Project Management",
    caption: "Contoso Project Management",
    entities: [
      "portfolios",
      "projects",
      "milestones",
      "tasks",
      "team-members",
      "risks",
      "status-updates",
    ],
  },
  hr: {
    label: "HR & Leave Management",
    caption: "Contoso HR & Leave Management",
    entities: ["departments", "employees", "leave-requests"],
  },
  procurement: {
    label: "Procurement & Inventory",
    caption: "Contoso Procurement & Inventory",
    entities: ["suppliers", "inventory", "purchase-orders"],
  },
};

function mcpPath(scenario: ScenarioId, capability: McpCapability) {
  return `${API || "/api"}/mcp/${capability}/${scenario}`;
}

function McpConnection({
  endpoint,
  requiresToken,
  anonymousRead,
}: {
  endpoint: string;
  requiresToken: boolean;
  anonymousRead: boolean;
}) {
  const [origin, setOrigin] = useState("");
  const [copyStatus, setCopyStatus] = useState("");
  const url = origin ? new URL(endpoint, origin).href : endpoint;

  useEffect(() => setOrigin(window.location.origin), []);

  async function copyUrl() {
    try {
      await navigator.clipboard.writeText(url);
      setCopyStatus("URL copied.");
    } catch {
      setCopyStatus("Clipboard unavailable. Select and copy the URL.");
    }
  }

  return (
    <Card variant="outlined" sx={{ mb: 3 }}>
      <CardContent>
        <Stack spacing={1}>
          <Typography variant="subtitle2">MCP connection</Typography>
          <Stack direction={{ xs: "column", sm: "row" }} spacing={1}>
            <TextField
              label="MCP URL"
              value={url}
              size="small"
              fullWidth
              slotProps={{ input: { readOnly: true } }}
            />
            <Button
              variant="outlined"
              disabled={!origin}
              onClick={() => void copyUrl()}
              sx={{ whiteSpace: "nowrap" }}
            >
              Copy URL
            </Button>
          </Stack>
          <Typography variant="caption" color="text.secondary">
            Streamable HTTP
            {anonymousRead
              ? " · No token needed for the anonymous sample dataset; send a Microsoft Entra API access token to use live data."
              : requiresToken
                ? " · Requires a Microsoft Entra API access token."
                : ""}
          </Typography>
          {copyStatus && (
            <Typography role="status" variant="caption">
              {copyStatus}
            </Typography>
          )}
        </Stack>
      </CardContent>
    </Card>
  );
}
const MCP_PRESETS: Record<ScenarioId, Record<McpCapability, McpPreset[]>> = {
  itsm: {
    read: [
      {
        id: "tickets",
        label: "List recent tickets",
        tool: "read_itsm_list_tickets",
        arguments: { page: 1, pageSize: 10 },
      },
      {
        id: "dashboard",
        label: "Get service desk dashboard",
        tool: "read_itsm_get_dashboard",
        arguments: {},
      },
    ],
    write: [
      {
        id: "create-ticket",
        label: "Create a sample ticket",
        tool: "write_itsm_create_ticket",
        arguments: {
          ticket: {
            title: "MCP editor sample ticket",
            description: "Created from the MCP query editor.",
            status: "New",
            priority: "P3",
            requesterId: "itsm-employees-001",
          },
        },
      },
    ],
  },
  crm: {
    read: [
      {
        id: "accounts",
        label: "List accounts",
        tool: "read_crm_list_accounts",
        arguments: { page: 1, pageSize: 10 },
      },
      {
        id: "pipeline",
        label: "Get pipeline summary",
        tool: "read_crm_get_pipeline_summary",
        arguments: {},
      },
    ],
    write: [
      {
        id: "create-lead",
        label: "Create a sample lead",
        tool: "write_crm_create_lead",
        arguments: { lead: { name: "MCP editor sample lead" } },
      },
    ],
  },
  projects: {
    read: [
      {
        id: "projects",
        label: "List projects",
        tool: "read_pm_list_projects",
        arguments: { page: 1, pageSize: 10 },
      },
      {
        id: "portfolio",
        label: "Get portfolio summary",
        tool: "read_pm_get_portfolio_summary",
        arguments: {},
      },
    ],
    write: [
      {
        id: "create-task",
        label: "Create a sample task",
        tool: "write_pm_create_task",
        arguments: {
          task: {
            name: "MCP editor sample task",
            projectId: "projects-projects-001",
          },
        },
      },
    ],
  },
  hr: {
    read: [
      {
        id: "leave-requests",
        label: "Review pending leave requests",
        tool: "read_hr_list_leave_requests",
        arguments: { filterBy: "status", filter: "Pending", sort: "startDate" },
      },
      {
        id: "employees",
        label: "List HR employees",
        tool: "read_hr_list_employees",
        arguments: { page: 1, pageSize: 10 },
      },
    ],
    write: [
      {
        id: "create-leave-request",
        label: "Create a sample leave request",
        tool: "write_hr_create_leave_request",
        arguments: {
          request: {
            name: "Annual leave request",
            employeeId: "hr-employees-001",
            startDate: "2027-01-18",
            endDate: "2027-01-22",
            status: "Pending",
          },
        },
      },
    ],
  },
  procurement: {
    read: [
      {
        id: "purchase-orders",
        label: "Review submitted purchase orders",
        tool: "read_procurement_list_purchase_orders",
        arguments: { filterBy: "status", filter: "Submitted", sort: "name" },
      },
      {
        id: "inventory",
        label: "Browse inventory",
        tool: "read_procurement_list_inventory",
        arguments: { page: 1, pageSize: 10, sort: "name" },
      },
    ],
    write: [
      {
        id: "create-purchase-order",
        label: "Create a sample purchase order",
        tool: "write_procurement_create_purchase_order",
        arguments: {
          order: {
            name: "Office equipment replenishment",
            supplierId: "procurement-suppliers-001",
            itemId: "procurement-inventory-001",
            quantity: 10,
            unitPrice: 125,
            status: "Draft",
          },
        },
      },
    ],
  },
};

const entityLabels: Record<string, string> = {
  "sales-teams": "Sales teams",
  "team-members": "Team members",
  "status-updates": "Status updates",
  knowledge: "Knowledge articles",
  opportunities: "Opportunities",
};

function label(value: string) {
  return (
    entityLabels[value] ??
    value
      .replaceAll("-", " ")
      .replace(/\b\w/g, (letter) => letter.toUpperCase())
  );
}

function valueText(value: unknown): string {
  if (value === null || value === undefined || value === "") return "—";
  if (typeof value === "object") return JSON.stringify(value);
  return String(value);
}

function detailValue(value: unknown): string {
  return typeof value === "string"
    ? value
    : (JSON.stringify(value, null, 2) ?? "undefined");
}

function publicUrl(path: string) {
  return typeof window === "undefined"
    ? path
    : new URL(path, window.location.origin).href;
}

function operationUrl(endpoint: string) {
  return publicUrl(`${API || "/api"}${endpoint}`);
}

function compareActivity(
  left: ActivityEvent,
  right: ActivityEvent,
  key: ActivitySortKey,
) {
  if (key === "durationMs") return left.durationMs - right.durationMs;
  if (key === "startedAt") {
    return Date.parse(left.startedAt) - Date.parse(right.startedAt);
  }
  return String(left[key] ?? "").localeCompare(String(right[key] ?? ""));
}

function AnnotationChips({ annotations }: { annotations?: McpAnnotations }) {
  if (!annotations) return null;
  return (
    <Stack direction="row" spacing={0.5} sx={{ flexWrap: "wrap" }}>
      {annotations.readOnlyHint && (
        <Chip size="small" variant="outlined" label="Read-only" />
      )}
      {annotations.destructiveHint && (
        <Chip
          size="small"
          color="error"
          variant="outlined"
          label="Destructive"
        />
      )}
      {annotations.idempotentHint && (
        <Chip size="small" variant="outlined" label="Idempotent" />
      )}
    </Stack>
  );
}

function recordTitle(record: RecordData | null) {
  if (!record) return "Record";
  return valueText(
    record.title ?? record.name ?? record.ticketNumber ?? record.id,
  );
}

async function mcpJsonRpc(
  endpoint: string,
  payload: Record<string, unknown>,
  headers: Record<string, string>,
) {
  const response = await fetch(endpoint, {
    method: "POST",
    headers: {
      ...headers,
      Accept: "application/json, text/event-stream",
    },
    body: JSON.stringify(payload),
  });
  if (response.status === 401) {
    throw new Error(
      "This MCP endpoint requires sign-in. Sign in with your organization account and retry.",
    );
  }
  if (response.status === 403) {
    throw new Error(
      "The MCP server refused this request (HTTP 403). Your role does not allow it, or the request origin is not trusted.",
    );
  }
  if (!response.ok) throw new Error(await responseMessage(response));

  const text = await response.text();
  let message: {
    result?: { tools?: McpTool[]; isError?: boolean };
    error?: { message?: string };
  };
  try {
    message = JSON.parse(text);
  } catch {
    const data = text
      .split("\n")
      .find((line) => line.startsWith("data: "))
      ?.slice(6);
    if (!data) throw new Error("The MCP server returned an invalid response.");
    message = JSON.parse(data);
  }
  if (message.error) {
    throw new Error(message.error.message ?? "The MCP request failed.");
  }
  return message;
}

async function responseMessage(response: Response) {
  try {
    const body = (await response.json()) as {
      detail?: string;
      title?: string;
      error?: string;
    };
    return (
      body.detail ??
      body.error ??
      body.title ??
      `Request failed (${response.status}).`
    );
  } catch {
    return `Request failed (${response.status}).`;
  }
}

export default function Home() {
  const theme = useTheme();
  const { setPreference } = useThemePreference();
  const { settings, error: settingsError } = useSettings();
  const {
    enabled: entraEnabled,
    ready: authReady,
    account,
    roles: entraRoles,
    error: authError,
    getAccessToken,
    signIn,
    signOut,
  } = useAuth();
  const [{ scenario, entity }, setView] = useState<{
    scenario: ScenarioId;
    entity: string;
  }>({ scenario: "itsm", entity: "tickets" });
  const [role, setRole] = useState("DemoEditor");
  const [rows, setRows] = useState<RecordData[]>([]);
  const [totalCount, setTotalCount] = useState<number | null>(null);
  const [pageModel, setPageModel] = useState<GridPaginationModel>({
    page: 0,
    pageSize: 10,
  });
  const [sortModel, setSortModel] = useState<GridSortModel>([]);
  const [query, setQuery] = useState("");
  const [debouncedQuery, setDebouncedQuery] = useState("");
  const [statusFilter, setStatusFilter] = useState("");
  const [loading, setLoading] = useState(false);
  const [recordError, setRecordError] = useState("");
  const [recordRefresh, setRecordRefresh] = useState(0);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [editorOpen, setEditorOpen] = useState(false);
  const [editing, setEditing] = useState<RecordData | null>(null);
  const [draft, setDraft] = useState('{\n  "name": ""\n}');
  const [deleteTarget, setDeleteTarget] = useState<RecordData | null>(null);
  const [selectedRecord, setSelectedRecord] = useState<RecordData | null>(null);
  const [detailTab, setDetailTab] = useState<"data" | "json">("data");
  const [activityRows, setActivityRows] = useState<ActivityEvent[]>([]);
  const [activityDenied, setActivityDenied] = useState(false);
  const [activityMasked, setActivityMasked] = useState(false);
  const [activityCapability, setActivityCapability] = useState("");
  const [activityOutcome, setActivityOutcome] = useState("");
  const [activityQuery, setActivityQuery] = useState("");
  const [activitySort, setActivitySort] = useState<{
    key: ActivitySortKey;
    direction: "asc" | "desc";
  }>({ key: "startedAt", direction: "desc" });
  // Events completed at or before this server timestamp are hidden by "Clear view".
  const [activityClearedAfter, setActivityClearedAfter] = useState<
    string | null
  >(null);
  const [clearLogOpen, setClearLogOpen] = useState(false);
  const [operations, setOperations] = useState<McpOperation[]>([]);
  const [operationsLoading, setOperationsLoading] = useState(false);
  const [operationsError, setOperationsError] = useState("");
  const [operationsQuery, setOperationsQuery] = useState("");
  const [operationsCapability, setOperationsCapability] = useState("");
  const [selectedOperation, setSelectedOperation] =
    useState<McpOperation | null>(null);
  const [operationArguments, setOperationArguments] = useState("{}");
  const [operationResult, setOperationResult] = useState<unknown>(null);
  const [operationError, setOperationError] = useState("");
  const [operationLoading, setOperationLoading] = useState(false);
  const [mcpCapability, setMcpCapability] = useState<McpCapability>("read");
  const [mcpTools, setMcpTools] = useState<McpTool[]>([]);
  const [mcpTool, setMcpTool] = useState(MCP_PRESETS.itsm.read[0].tool);
  const [mcpPreset, setMcpPreset] = useState(MCP_PRESETS.itsm.read[0].id);
  const [mcpArguments, setMcpArguments] = useState(
    JSON.stringify(MCP_PRESETS.itsm.read[0].arguments, null, 2),
  );
  const [mcpSuggestion, setMcpSuggestion] = useState("");
  const [mcpResult, setMcpResult] = useState("");
  const [mcpLoading, setMcpLoading] = useState(false);
  const [mcpError, setMcpError] = useState("");
  const [hideSuccesses, setHideSuccesses] = useState(false);
  const [paused, setPaused] = useState(false);
  const [streamStatus, setStreamStatus] = useState("Connecting");
  const [mobileNavOpen, setMobileNavOpen] = useState(false);
  const abortStream = useRef<AbortController | null>(null);
  const abortRecords = useRef<AbortController | null>(null);
  const isActivity = entity === "mcp-activity";
  const isMcpEditor = entity === "mcp-editor";
  const isOperations = entity === "mcp-operations";
  const isMcpView = isActivity || isMcpEditor || isOperations;
  const isAnonymous =
    entraEnabled && settings?.anonymousConnectionEnabled === true && !account;
  const awaitingSignIn =
    entraEnabled && (!authReady || (!account && !isAnonymous));
  const anonymousWrite = isAnonymous && mcpCapability === "write";
  const mcpEndpoint = mcpPath(scenario, mcpCapability);
  const connectionEndpoint = isMcpEditor
    ? mcpEndpoint
    : mcpPath(scenario, "read");
  const mcpPresets = MCP_PRESETS[scenario][mcpCapability];
  const displayedMcpPreset =
    mcpPresets.find((preset) => preset.id === mcpPreset)?.id ?? "";
  const selectedMcpTool = mcpTools.find((tool) => tool.name === mcpTool);
  const selectedMcpProperties = schemaProperties(selectedMcpTool?.inputSchema);
  const mcpSuggestions = useMemo(
    () =>
      mcpTool ? argumentSuggestions(mcpTool, selectedMcpTool?.inputSchema) : [],
    [mcpTool, selectedMcpTool],
  );
  const canAdmin = entraEnabled
    ? entraRoles.includes("DemoAdmin")
    : role === "DemoAdmin";
  const canWrite = entraEnabled
    ? canAdmin || entraRoles.includes("DemoEditor")
    : role === "DemoEditor" || canAdmin;

  const requestHeaders = useMemo(
    () => ({
      "Content-Type": "application/json",
      ...(!entraEnabled ? { "X-Demo-Role": role } : {}),
    }),
    [entraEnabled, role],
  );
  const getRequestHeaders = useCallback(
    async (forceRefresh = false) => {
      const token = await getAccessToken(forceRefresh);
      return {
        ...requestHeaders,
        ...(token ? { Authorization: ["Bearer", token].join(" ") } : {}),
      };
    },
    [getAccessToken, requestHeaders],
  );

  useEffect(() => {
    const timer = window.setTimeout(() => setDebouncedQuery(query), 300);
    return () => window.clearTimeout(timer);
  }, [query]);

  const loadRecords = useCallback(
    async (forceRefresh = false) => {
      if (isMcpView || awaitingSignIn) return;
      abortRecords.current?.abort();
      const controller = new AbortController();
      abortRecords.current = controller;
      const { signal } = controller;
      setLoading(true);
      setRecordError("");
      const parameters = new URLSearchParams({
        page: String(pageModel.page + 1),
        pageSize: String(pageModel.pageSize),
      });
      if (debouncedQuery) parameters.set("q", debouncedQuery);
      if (statusFilter) {
        parameters.set(
          "filterBy",
          entity === "opportunities" ? "stage" : "status",
        );
        parameters.set("filter", statusFilter);
      }
      if (sortModel[0]) {
        parameters.set("sort", sortModel[0].field);
        parameters.set("order", sortModel[0].sort ?? "asc");
      }
      try {
        const headers = await getRequestHeaders(forceRefresh);
        if (signal.aborted) return;
        const response = await fetch(
          `${API}/api/v1/${scenario}/${entity}?${parameters}`,
          { headers, signal },
        );
        if (entraEnabled && response.status === 403) {
          throw new Error(
            "Your account is signed in but does not have access to these records. Ask your administrator for the NovaLabMCP DemoViewer role, then retry.",
          );
        }
        if (entraEnabled && response.status === 401) {
          throw new Error(
            "The API could not verify your session. Sign out and sign in again.",
          );
        }
        if (!response.ok) throw new Error(await responseMessage(response));
        const data = (await response.json()) as PageResult;
        if (signal.aborted) return;
        setRows(data.items);
        setTotalCount(data.totalCount);
      } catch (reason) {
        if (signal.aborted) return;
        setRecordError(
          reason instanceof Error
            ? reason.message
            : "The service could not be reached.",
        );
        setRows([]);
        setTotalCount(null);
      } finally {
        if (!signal.aborted) setLoading(false);
      }
    },
    [
      awaitingSignIn,
      debouncedQuery,
      entraEnabled,
      entity,
      getRequestHeaders,
      isMcpView,
      pageModel,
      scenario,
      sortModel,
      statusFilter,
    ],
  );

  // biome-ignore lint/correctness/useExhaustiveDependencies: Successful mutations reload the current view.
  useEffect(() => {
    if (isMcpView || awaitingSignIn) {
      setLoading(false);
      return;
    }
    void loadRecords();
    return () => abortRecords.current?.abort();
  }, [awaitingSignIn, isMcpView, loadRecords, recordRefresh]);

  function resetEditor(
    nextScenario: ScenarioId,
    nextCapability: McpCapability,
  ) {
    const preset = MCP_PRESETS[nextScenario][nextCapability][0];
    setMcpCapability(nextCapability);
    setMcpPreset(preset.id);
    setMcpTool(preset.tool);
    setMcpArguments(JSON.stringify(preset.arguments, null, 2));
    setMcpSuggestion("");
    setMcpResult("");
    setMcpError("");
  }

  function selectMcpTool(name: string) {
    const tool = mcpTools.find((item) => item.name === name);
    const first = argumentSuggestions(name, tool?.inputSchema)[0];
    setMcpTool(name);
    setMcpSuggestion("");
    if (first) setMcpArguments(JSON.stringify(first.arguments, null, 2));
  }

  function addAllArguments() {
    let current: Record<string, unknown> = {};
    try {
      const parsed = JSON.parse(mcpArguments) as unknown;
      if (parsed && typeof parsed === "object" && !Array.isArray(parsed)) {
        current = parsed as Record<string, unknown>;
      }
    } catch {
      setMcpError("Fix the JSON arguments before adding optional arguments.");
      return;
    }
    setMcpError("");
    setMcpSuggestion("");
    setMcpArguments(
      JSON.stringify(
        { ...schemaTemplate(selectedMcpTool?.inputSchema, false), ...current },
        null,
        2,
      ),
    );
  }

  useEffect(() => {
    if (!isMcpEditor || awaitingSignIn || anonymousWrite) {
      setMcpTools([]);
      return;
    }
    let active = true;
    async function loadTools() {
      setMcpLoading(true);
      setMcpError("");
      try {
        const message = await mcpJsonRpc(
          mcpEndpoint,
          { jsonrpc: "2.0", id: 1, method: "tools/list", params: {} },
          await getRequestHeaders(),
        );
        if (active) {
          const tools = message.result?.tools ?? [];
          setMcpTools(tools);
          setMcpTool((current) =>
            tools.some((tool) => tool.name === current)
              ? current
              : (tools[0]?.name ?? ""),
          );
        }
      } catch (reason) {
        if (active) {
          setMcpTools([]);
          setMcpError(
            reason instanceof Error
              ? reason.message
              : "The MCP tool catalog could not be loaded.",
          );
        }
      } finally {
        if (active) setMcpLoading(false);
      }
    }
    void loadTools();
    return () => {
      active = false;
    };
  }, [
    anonymousWrite,
    awaitingSignIn,
    getRequestHeaders,
    isMcpEditor,
    mcpEndpoint,
  ]);

  useEffect(() => {
    if (!isOperations || awaitingSignIn) return;
    const controller = new AbortController();
    async function loadOperations() {
      setOperationsLoading(true);
      setOperationsError("");
      try {
        const response = await fetch(
          `${API}/api/v1/mcp/operations/${scenario}`,
          { headers: await getRequestHeaders(), signal: controller.signal },
        );
        if (response.status === 401) {
          throw new Error(
            "Sign in to list MCP operations. Anonymous access is disabled in workspace settings.",
          );
        }
        if (response.status === 403) {
          throw new Error(
            "Your account needs the NovaLabMCP DemoViewer role to list MCP operations.",
          );
        }
        if (!response.ok) throw new Error(await responseMessage(response));
        const data = (await response.json()) as {
          operations: McpOperation[];
        };
        if (!controller.signal.aborted) setOperations(data.operations);
      } catch (reason) {
        if (controller.signal.aborted) return;
        setOperations([]);
        setOperationsError(
          reason instanceof Error
            ? reason.message
            : "MCP operations could not be loaded.",
        );
      } finally {
        if (!controller.signal.aborted) setOperationsLoading(false);
      }
    }
    void loadOperations();
    return () => controller.abort();
  }, [awaitingSignIn, getRequestHeaders, isOperations, scenario]);

  function navigate(nextScenario: ScenarioId, nextEntity: string) {
    setMobileNavOpen(false);
    if (scenario === nextScenario && entity === nextEntity) return;
    abortRecords.current?.abort();
    if (scenario !== nextScenario) resetEditor(nextScenario, mcpCapability);
    setView({ scenario: nextScenario, entity: nextEntity });
    setRows([]);
    setTotalCount(null);
    setRecordError("");
    setPageModel({ page: 0, pageSize: 10 });
    setSortModel([]);
    setStatusFilter("");
    setSelectedRecord(null);
  }

  function changeScenario(nextScenario: ScenarioId) {
    navigate(
      nextScenario,
      scenario === nextScenario || isMcpView
        ? entity
        : SCENARIOS[nextScenario].entities[0],
    );
  }

  function canCallOperation(operation: McpOperation) {
    return operation.capability === "READ" ? !awaitingSignIn : canWrite;
  }

  function openOperation(operation: McpOperation) {
    setSelectedOperation(operation);
    setOperationResult(null);
    setOperationError("");
    const first = argumentSuggestions(operation.name, operation.inputSchema)[0];
    setOperationArguments(JSON.stringify(first?.arguments ?? {}, null, 2));
  }

  function openOperationInEditor(operation: McpOperation, args: string) {
    const capability = operation.capability.toLowerCase() as McpCapability;
    setSelectedOperation(null);
    setMcpCapability(capability);
    setMcpPreset("");
    setMcpTool(operation.name);
    setMcpArguments(args);
    setMcpSuggestion("");
    setMcpResult("");
    setMcpError("");
    navigate(scenario, "mcp-editor");
  }

  async function callMcpTool(
    capability: McpCapability,
    tool: string,
    argumentsJson: string,
  ) {
    let args: unknown;
    try {
      args = JSON.parse(argumentsJson);
    } catch {
      throw new Error("Tool arguments are not valid JSON.");
    }
    if (!args || typeof args !== "object" || Array.isArray(args)) {
      throw new Error("Tool arguments must be a JSON object.");
    }
    const message = await mcpJsonRpc(
      mcpPath(scenario, capability),
      {
        jsonrpc: "2.0",
        id: Date.now(),
        method: "tools/call",
        params: { name: tool, arguments: args },
      },
      await getRequestHeaders(),
    );
    return message.result ?? message;
  }

  async function runOperation() {
    if (!selectedOperation) return;
    setOperationLoading(true);
    setOperationError("");
    setOperationResult(null);
    try {
      setOperationResult(
        await callMcpTool(
          selectedOperation.capability.toLowerCase() as McpCapability,
          selectedOperation.name,
          operationArguments,
        ),
      );
    } catch (reason) {
      setOperationError(
        reason instanceof Error ? reason.message : "The MCP call failed.",
      );
    } finally {
      setOperationLoading(false);
    }
  }

  useEffect(() => {
    if (!isActivity || awaitingSignIn) {
      abortStream.current?.abort();
      return;
    }

    const controller = new AbortController();
    abortStream.current = controller;
    let active = true;
    setActivityDenied(false);

    async function connect() {
      while (active && !controller.signal.aborted) {
        try {
          const history = await fetch(
            `${API}/api/v1/mcp-activity?page=1&pageSize=50`,
            {
              headers: await getRequestHeaders(),
              signal: controller.signal,
            },
          );
          if (history.status === 403 || history.status === 401) {
            if (active) setActivityDenied(true);
            return;
          }
          if (!history.ok) throw new Error(await responseMessage(history));
          const retained = (await history.json()) as {
            items: ActivityEvent[];
            masked?: boolean;
          };
          if (active) {
            setActivityRows(retained.items);
            setActivityMasked(retained.masked === true);
          }
          const response = await fetch(`${API}/api/v1/mcp-activity/stream`, {
            headers: await getRequestHeaders(),
            signal: controller.signal,
          });
          if (!response.ok || !response.body)
            throw new Error("The activity stream is unavailable.");
          if (active) setStreamStatus("Live");
          const reader = response.body.getReader();
          const decoder = new TextDecoder();
          let buffer = "";
          while (active && !controller.signal.aborted) {
            const { value, done } = await reader.read();
            if (done) break;
            buffer += decoder.decode(value, { stream: true });
            const messages = buffer.split("\n\n");
            buffer = messages.pop() ?? "";
            for (const message of messages) {
              const payload = message
                .split("\n")
                .find((line) => line.startsWith("data: "))
                ?.slice(6);
              if (!payload || paused) continue;
              const entry = JSON.parse(payload) as ActivityEvent;
              setActivityRows((current) =>
                [
                  entry,
                  ...current.filter((item) => item.id !== entry.id),
                ].slice(0, 100),
              );
            }
          }
        } catch (reason) {
          if (!controller.signal.aborted && active) {
            setStreamStatus("Reconnecting");
            setError(
              reason instanceof Error
                ? reason.message
                : "Activity stream disconnected.",
            );
            await new Promise((resolve) => window.setTimeout(resolve, 2000));
          }
        }
      }
    }

    void connect();
    return () => {
      active = false;
      controller.abort();
      setStreamStatus("Disconnected");
    };
  }, [awaitingSignIn, getRequestHeaders, isActivity, paused]);

  const columns = useMemo<GridColDef<RecordData>[]>(() => {
    const fields =
      rows.length > 0
        ? Object.keys(rows[0]).filter((field) => field !== "id")
        : [];
    return [
      { field: "id", headerName: "Record ID", minWidth: 160, flex: 0.8 },
      ...fields.map((field) => ({
        field,
        headerName: label(field),
        minWidth: field === "title" || field === "name" ? 280 : 140,
        flex: field === "title" || field === "name" ? 1.5 : 0.8,
        type: "string" as const,
        sortable: true,
        renderCell: (parameters: { value?: unknown }) => (
          <Typography
            variant="body2"
            noWrap
            title={valueText(parameters.value)}
          >
            {valueText(parameters.value)}
          </Typography>
        ),
      })),
    ];
  }, [rows]);

  const filteredActivity = useMemo(() => {
    const clearedAfter = activityClearedAfter
      ? Date.parse(activityClearedAfter)
      : null;
    const direction = activitySort.direction === "asc" ? 1 : -1;
    return activityRows
      .filter((item) => {
        if (
          clearedAfter !== null &&
          Date.parse(item.completedAt) <= clearedAfter
        )
          return false;
        if (activityCapability && item.capability !== activityCapability)
          return false;
        if (activityOutcome && item.outcome !== activityOutcome) return false;
        if (hideSuccesses && item.outcome === "Success") return false;
        return (
          !activityQuery ||
          JSON.stringify(item)
            .toLowerCase()
            .includes(activityQuery.toLowerCase())
        );
      })
      .sort(
        (left, right) =>
          direction * compareActivity(left, right, activitySort.key),
      );
  }, [
    activityCapability,
    activityClearedAfter,
    activityOutcome,
    activityQuery,
    activityRows,
    activitySort,
    hideSuccesses,
  ]);

  function sortActivity(key: ActivitySortKey) {
    setActivitySort((current) => ({
      key,
      direction:
        current.key === key && current.direction === "asc" ? "desc" : "asc",
    }));
  }

  function clearActivityView() {
    const newest = activityRows.reduce<string | null>(
      (latest, item) =>
        latest === null || Date.parse(item.completedAt) > Date.parse(latest)
          ? item.completedAt
          : latest,
      activityClearedAfter,
    );
    setActivityClearedAfter(newest);
    setActivityRows([]);
    setSuccess("Command Center view cleared. New events will still appear.");
  }

  async function clearActivityLog() {
    setClearLogOpen(false);
    try {
      const response = await fetch(`${API}/api/v1/mcp-activity`, {
        method: "DELETE",
        headers: await getRequestHeaders(),
      });
      if (response.status === 403) {
        throw new Error("Only DemoAdmin can clear the server activity log.");
      }
      if (!response.ok) throw new Error(await responseMessage(response));
      setActivityRows([]);
      setActivityClearedAfter(null);
      setSuccess("Server MCP activity log cleared for all users.");
    } catch (reason) {
      setError(
        reason instanceof Error
          ? reason.message
          : "The activity log could not be cleared.",
      );
    }
  }

  const filteredOperations = useMemo(
    () =>
      operations.filter(
        (operation) =>
          (!operationsCapability ||
            operation.capability === operationsCapability) &&
          (!operationsQuery ||
            `${operation.name} ${operation.title ?? ""} ${operation.description ?? ""}`
              .toLowerCase()
              .includes(operationsQuery.toLowerCase())),
      ),
    [operations, operationsCapability, operationsQuery],
  );

  function openCreate() {
    setEditing(null);
    setDraft(
      JSON.stringify(
        entity === "tickets"
          ? {
              title: "",
              description: "",
              status: "New",
              priority: "P3",
              requesterId: "itsm-employees-001",
            }
          : scenario === "hr"
            ? entity === "leave-requests"
              ? MCP_PRESETS.hr.write[0].arguments.request
              : entity === "employees"
                ? { name: "", departmentId: "hr-departments-001", active: true }
                : { name: "" }
            : scenario === "procurement"
              ? entity === "purchase-orders"
                ? MCP_PRESETS.procurement.write[0].arguments.order
                : entity === "inventory"
                  ? { name: "", sku: "", quantity: 0, reorderLevel: 10 }
                  : { name: "" }
              : { name: "" },
        null,
        2,
      ),
    );
    setEditorOpen(true);
  }

  function openEdit(record: RecordData) {
    setEditing(record);
    setDraft(JSON.stringify(record, null, 2));
    setEditorOpen(true);
  }

  function openDetails(record: RecordData) {
    setDetailTab("data");
    setSelectedRecord(record);
  }

  async function saveRecord() {
    try {
      const payload = JSON.parse(draft) as RecordData;
      const url = editing
        ? `${API}/api/v1/${scenario}/${entity}/${encodeURIComponent(editing.id)}`
        : `${API}/api/v1/${scenario}/${entity}`;
      const response = await fetch(url, {
        method: editing ? "PATCH" : "POST",
        headers: await getRequestHeaders(),
        body: JSON.stringify(payload),
      });
      if (!response.ok) throw new Error(await responseMessage(response));
      setEditorOpen(false);
      setSuccess(editing ? "Record updated." : "Record created.");
      setRecordRefresh((current) => current + 1);
    } catch (reason) {
      setError(
        reason instanceof Error
          ? reason.message
          : "Check the record data and try again.",
      );
    }
  }

  async function deleteRecord() {
    if (!deleteTarget) return;
    try {
      const response = await fetch(
        `${API}/api/v1/${scenario}/${entity}/${encodeURIComponent(deleteTarget.id)}?confirm=true`,
        {
          method: "DELETE",
          headers: await getRequestHeaders(),
        },
      );
      if (!response.ok) throw new Error(await responseMessage(response));
      setDeleteTarget(null);
      setSuccess("Record deleted.");
      setRecordRefresh((current) => current + 1);
    } catch (reason) {
      setDeleteTarget(null);
      setError(
        reason instanceof Error
          ? reason.message
          : "The record could not be deleted.",
      );
    }
  }

  async function resetDemo() {
    try {
      const response = await fetch(`${API}/api/v1/demo/reset`, {
        method: "POST",
        headers: await getRequestHeaders(),
      });
      if (!response.ok) throw new Error(await responseMessage(response));
      setSuccess("Seed data and MCP activity were reset.");
      setRecordRefresh((current) => current + 1);
    } catch (reason) {
      setError(
        reason instanceof Error
          ? reason.message
          : "The demo could not be reset.",
      );
    }
  }

  function setThemeMode() {
    const mode = theme.palette.mode === "dark" ? "light" : "dark";
    setPreference(mode);
  }

  async function copyEvent(item: ActivityEvent) {
    await navigator.clipboard.writeText(JSON.stringify(item, null, 2));
    setSuccess("Event JSON copied.");
  }

  async function runMcpQuery() {
    setMcpLoading(true);
    setMcpError("");
    setMcpResult("");
    try {
      const result = await callMcpTool(mcpCapability, mcpTool, mcpArguments);
      setMcpResult(JSON.stringify(result, null, 2));
    } catch (reason) {
      setMcpError(
        reason instanceof Error ? reason.message : "The MCP call failed.",
      );
    } finally {
      setMcpLoading(false);
    }
  }

  function renderOperations() {
    return (
      <Card variant="outlined">
        <CardContent>
          <Stack
            direction={{ xs: "column", md: "row" }}
            spacing={1.5}
            sx={{ mb: 2 }}
          >
            <TextField
              fullWidth
              size="small"
              label="Search operations"
              value={operationsQuery}
              onChange={(event) => setOperationsQuery(event.target.value)}
            />
            <FormControl size="small" sx={{ minWidth: 170 }}>
              <InputLabel id="operations-capability">Capability</InputLabel>
              <Select
                labelId="operations-capability"
                label="Capability"
                value={operationsCapability}
                onChange={(event) =>
                  setOperationsCapability(event.target.value)
                }
              >
                <MenuItem value="">All capabilities</MenuItem>
                <MenuItem value="READ">READ</MenuItem>
                <MenuItem value="WRITE">WRITE</MenuItem>
              </Select>
            </FormControl>
          </Stack>
          {operationsError && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {operationsError}
            </Alert>
          )}
          {operationsLoading && <CircularProgress size={20} sx={{ mb: 2 }} />}
          <TableContainer>
            <Table size="small" aria-label="MCP operations">
              <TableHead>
                <TableRow>
                  <TableCell>Operation</TableCell>
                  <TableCell>Capability</TableCell>
                  <TableCell>Endpoint URL</TableCell>
                  <TableCell>Arguments</TableCell>
                  <TableCell align="right">Actions</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {filteredOperations.map((operation) => {
                  const callable = canCallOperation(operation);
                  return (
                    <TableRow
                      key={`${operation.capability}-${operation.name}`}
                      hover
                    >
                      <TableCell sx={{ maxWidth: 360 }}>
                        <Typography variant="body2" sx={{ fontWeight: 600 }}>
                          {operation.title ?? operation.name}
                        </Typography>
                        <Typography
                          component="code"
                          variant="caption"
                          sx={{ fontFamily: "monospace", display: "block" }}
                        >
                          {operation.name}
                        </Typography>
                        <Typography variant="caption" color="text.secondary">
                          {operation.description}
                        </Typography>
                      </TableCell>
                      <TableCell>
                        <Stack spacing={0.5}>
                          <Chip
                            size="small"
                            label={operation.capability}
                            color={
                              operation.capability === "WRITE"
                                ? "warning"
                                : "primary"
                            }
                          />
                          <AnnotationChips
                            annotations={operation.annotations}
                          />
                        </Stack>
                      </TableCell>
                      <TableCell>
                        <Typography
                          component="code"
                          variant="caption"
                          sx={{
                            fontFamily: "monospace",
                            overflowWrap: "anywhere",
                          }}
                        >
                          POST {operationUrl(operation.endpoint)}
                        </Typography>
                      </TableCell>
                      <TableCell sx={{ maxWidth: 260 }}>
                        <Typography variant="caption">
                          {schemaProperties(operation.inputSchema)
                            .map(
                              (property) =>
                                `${property.name}${property.required ? "*" : ""}`,
                            )
                            .join(", ") || "None"}
                        </Typography>
                      </TableCell>
                      <TableCell align="right" sx={{ whiteSpace: "nowrap" }}>
                        <Button
                          size="small"
                          onClick={() => openOperation(operation)}
                        >
                          Details
                        </Button>
                        <Tooltip
                          title={
                            callable
                              ? "Call this operation"
                              : operation.capability === "WRITE"
                                ? "Sign in with the DemoEditor or DemoAdmin role to call WRITE operations."
                                : "Sign in to call this operation."
                          }
                        >
                          <span>
                            <Button
                              size="small"
                              variant="contained"
                              disabled={!callable}
                              onClick={() => openOperation(operation)}
                            >
                              Call
                            </Button>
                          </span>
                        </Tooltip>
                      </TableCell>
                    </TableRow>
                  );
                })}
                {!operationsLoading && filteredOperations.length === 0 && (
                  <TableRow>
                    <TableCell colSpan={5}>No operations match.</TableCell>
                  </TableRow>
                )}
              </TableBody>
            </Table>
          </TableContainer>
        </CardContent>
      </Card>
    );
  }

  const drawer = (
    <Box
      sx={{
        width: 252,
        p: 2,
        height: "100%",
        display: "flex",
        flexDirection: "column",
      }}
    >
      <Stack
        direction="row"
        spacing={1.5}
        sx={{ alignItems: "center", px: 1, py: 1.5, mb: 2 }}
      >
        <Avatar
          sx={{
            bgcolor: "primary.main",
            width: 39,
            height: 39,
            fontWeight: 700,
          }}
        >
          N
        </Avatar>
        <Box>
          <Typography
            variant="subtitle1"
            sx={{ fontWeight: 800, lineHeight: 1.2 }}
          >
            NovaLabMCP
          </Typography>
          <Typography variant="caption" color="text.secondary">
            Business systems simulator
          </Typography>
        </Box>
      </Stack>
      <Typography
        variant="overline"
        color="text.secondary"
        sx={{ px: 1, mb: 1 }}
      >
        SCENARIOS
      </Typography>
      {Object.entries(SCENARIOS).map(([id, value]) => (
        <Box key={id} sx={{ position: "relative", mb: 0.5 }}>
          <Button
            onClick={() => changeScenario(id as ScenarioId)}
            variant={scenario === id && !isActivity ? "contained" : "text"}
            color={scenario === id ? "primary" : "inherit"}
            sx={{
              justifyContent: "flex-start",
              width: "100%",
              pl: 1.5,
              pr: 5,
            }}
          >
            {value.label}
          </Button>
          <Tooltip title={`MCP operations for ${value.label}`}>
            <IconButton
              size="small"
              aria-label={`MCP operations for ${value.label}`}
              aria-pressed={scenario === id && isOperations}
              onClick={() => navigate(id as ScenarioId, "mcp-operations")}
              sx={{
                position: "absolute",
                right: 4,
                top: "50%",
                transform: "translateY(-50%)",
                color:
                  scenario === id && !isActivity
                    ? "primary.contrastText"
                    : "inherit",
              }}
            >
              <ApiOutlinedIcon sx={{ fontSize: 18 }} />
            </IconButton>
          </Tooltip>
        </Box>
      ))}
      <Divider sx={{ my: 2 }} />
      <Typography
        variant="overline"
        color="text.secondary"
        sx={{ px: 1, mb: 1 }}
      >
        DATA EXPLORER
      </Typography>
      <Box sx={{ flex: 1, overflowY: "auto" }}>
        {SCENARIOS[scenario].entities.map((item) => (
          <Button
            key={item}
            onClick={() => navigate(scenario, item)}
            variant={entity === item ? "contained" : "text"}
            color={entity === item ? "primary" : "inherit"}
            sx={{
              justifyContent: "flex-start",
              mb: 0.5,
              px: 1.5,
              width: "100%",
            }}
          >
            {label(item)}
          </Button>
        ))}
      </Box>
      <Button
        onClick={() => {
          if (!isActivity) setActivityRows([]);
          navigate(scenario, "mcp-activity");
        }}
        variant={isActivity ? "contained" : "text"}
        color={isActivity ? "primary" : "inherit"}
        sx={{ justifyContent: "flex-start", px: 1.5 }}
      >
        MCP Command Center
      </Button>
      <Button
        onClick={() => navigate(scenario, "mcp-editor")}
        variant={isMcpEditor ? "contained" : "text"}
        color={isMcpEditor ? "primary" : "inherit"}
        sx={{ justifyContent: "flex-start", px: 1.5 }}
      >
        MCP Editor
      </Button>
      <Box sx={{ mt: 2, p: 1.5, bgcolor: "action.hover", borderRadius: 2 }}>
        <Typography variant="caption" sx={{ fontWeight: 700 }}>
          DEMO MODE
        </Typography>
        <Typography
          variant="caption"
          sx={{ display: "block" }}
          color="text.secondary"
        >
          In-memory data resets when service restarts.
        </Typography>
      </Box>
    </Box>
  );

  return (
    <Box sx={{ minHeight: "100vh", display: "flex" }}>
      <Drawer
        variant="permanent"
        sx={{
          display: { xs: "none", md: "block" },
          width: 252,
          flexShrink: 0,
          "& .MuiDrawer-paper": {
            width: 252,
            boxSizing: "border-box",
            borderRightColor: "divider",
          },
        }}
      >
        {drawer}
      </Drawer>
      <Drawer
        variant="temporary"
        open={mobileNavOpen}
        onClose={() => setMobileNavOpen(false)}
        sx={{
          display: { xs: "block", md: "none" },
          "& .MuiDrawer-paper": { width: 280 },
        }}
      >
        {drawer}
      </Drawer>
      <Box component="main" sx={{ flex: 1, minWidth: 0 }}>
        <AppBar
          position="sticky"
          color="inherit"
          elevation={0}
          sx={{ borderBottom: 1, borderColor: "divider" }}
        >
          <Toolbar sx={{ gap: 1.5, flexWrap: "wrap" }}>
            <Box sx={{ display: { xs: "block", md: "none" } }}>
              <Tooltip title="Open navigation">
                <IconButton
                  aria-label="Open navigation"
                  onClick={() => setMobileNavOpen(true)}
                >
                  <span>☰</span>
                </IconButton>
              </Tooltip>
            </Box>
            <Box sx={{ flex: 1, minWidth: 120 }}>
              <Typography variant="caption" color="text.secondary">
                CONTOSO / {SCENARIOS[scenario].caption.toUpperCase()}
              </Typography>
              <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>
                Enterprise operations workspace
              </Typography>
            </Box>
            {entraEnabled ? (
              <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
                {account && (
                  <Typography variant="body2">
                    {account.name ?? account.username}
                  </Typography>
                )}
                <Button
                  onClick={() => void (account ? signOut() : signIn())}
                  disabled={!authReady}
                >
                  {account ? "Sign out" : "Sign in"}
                </Button>
              </Box>
            ) : (
              <FormControl size="small" sx={{ minWidth: 145 }}>
                <InputLabel id="role-label">Demo role</InputLabel>
                <Select
                  labelId="role-label"
                  label="Demo role"
                  value={role}
                  onChange={(event) => setRole(event.target.value)}
                >
                  <MenuItem value="DemoViewer">Viewer</MenuItem>
                  <MenuItem value="DemoEditor">Editor</MenuItem>
                  <MenuItem value="DemoAdmin">Admin</MenuItem>
                </Select>
              </FormControl>
            )}
            {canAdmin && (
              <Button color="warning" onClick={() => void resetDemo()}>
                Reset demo
              </Button>
            )}
            <Tooltip
              title={`Switch to ${theme.palette.mode === "dark" ? "light" : "dark"} mode`}
            >
              <IconButton
                aria-label="Toggle color theme"
                onClick={setThemeMode}
              >
                <span>{theme.palette.mode === "dark" ? "☀" : "◐"}</span>
              </IconButton>
            </Tooltip>
            <SettingsMenu
              canAdmin={canAdmin}
              getRequestHeaders={getRequestHeaders}
            />
          </Toolbar>
        </AppBar>

        <Box sx={{ p: { xs: 2, md: 4 }, maxWidth: 1600, mx: "auto" }}>
          {settingsError && (
            <Alert severity="error" sx={{ mb: 3 }}>
              Settings could not be loaded: {settingsError}
            </Alert>
          )}
          {authError && (
            <Alert
              severity="error"
              sx={{ mb: 3 }}
              action={
                <Stack direction="row" spacing={1}>
                  {entraEnabled && (
                    <Button
                      color="inherit"
                      size="small"
                      onClick={() => void signIn()}
                    >
                      Sign in again
                    </Button>
                  )}
                  <Button
                    color="inherit"
                    size="small"
                    onClick={() => window.location.reload()}
                  >
                    Reload
                  </Button>
                </Stack>
              }
            >
              {authError}
            </Alert>
          )}
          <Stack
            direction={{ xs: "column", sm: "row" }}
            spacing={2}
            sx={{
              justifyContent: "space-between",
              alignItems: { xs: "flex-start", sm: "center" },
              mb: 3,
            }}
          >
            <Box>
              <Typography variant="h4">
                {isActivity
                  ? "MCP Command Center"
                  : isMcpEditor
                    ? "MCP Editor"
                    : isOperations
                      ? "MCP operations"
                      : label(entity)}
              </Typography>
              <Typography color="text.secondary" sx={{ mt: 0.5 }}>
                {isActivity
                  ? "Inspect live, bounded MCP activity across all five domains."
                  : isMcpEditor
                    ? "Discover tools and run prebuilt or custom MCP queries across all five domains."
                    : isOperations
                      ? `Browse every MCP tool exposed for ${SCENARIOS[scenario].caption}, with endpoints and arguments, and call them.`
                      : `${isAnonymous ? "Browse" : "Browse and manage"} ${label(entity).toLowerCase()} in ${SCENARIOS[scenario].caption}.`}
              </Typography>
            </Box>
            {!isMcpView && canWrite && (
              <Button variant="contained" onClick={openCreate}>
                Create {label(entity).replace(/s$/, "")}
              </Button>
            )}
          </Stack>

          <McpConnection
            key={connectionEndpoint}
            endpoint={connectionEndpoint}
            requiresToken={entraEnabled}
            anonymousRead={
              entraEnabled &&
              settings?.anonymousConnectionEnabled === true &&
              connectionEndpoint.includes("/read/")
            }
          />

          {awaitingSignIn && (
            <Alert severity="info" sx={{ mb: 3 }}>
              {authReady
                ? "Sign in with your organization account to load records and use MCP tools."
                : "Connecting to Microsoft Entra ID…"}
            </Alert>
          )}

          {!awaitingSignIn && !isMcpView && (
            <Alert severity="info" icon={false} sx={{ mb: 3 }}>
              {isAnonymous ? (
                <>
                  <strong>Anonymous read-only access.</strong> You are viewing
                  sample records and can call READ MCP tools against them. Sign
                  in to use WRITE tools or make changes.
                </>
              ) : (
                <>
                  <strong>In-memory demo data</strong> — resets when the service
                  restarts. Each scenario is isolated; changes made in this
                  browser do not create MCP command events.
                </>
              )}
            </Alert>
          )}

          {awaitingSignIn ? null : isMcpEditor ? (
            <Card variant="outlined">
              <CardContent>
                <Stack spacing={2}>
                  <Stack direction={{ xs: "column", sm: "row" }} spacing={2}>
                    <FormControl fullWidth size="small">
                      <InputLabel id="mcp-capability-label">
                        Capability
                      </InputLabel>
                      <Select
                        labelId="mcp-capability-label"
                        label="Capability"
                        value={mcpCapability}
                        onChange={(event) =>
                          resetEditor(
                            scenario,
                            event.target.value as McpCapability,
                          )
                        }
                      >
                        <MenuItem value="read">READ</MenuItem>
                        <MenuItem value="write">
                          {isAnonymous ? "WRITE (sign-in required)" : "WRITE"}
                        </MenuItem>
                      </Select>
                    </FormControl>
                    <FormControl fullWidth size="small">
                      <InputLabel id="mcp-scenario-label">Area</InputLabel>
                      <Select
                        labelId="mcp-scenario-label"
                        label="Area"
                        value={scenario}
                        onChange={(event) =>
                          changeScenario(event.target.value as ScenarioId)
                        }
                      >
                        {Object.entries(SCENARIOS).map(([id, value]) => (
                          <MenuItem key={id} value={id}>
                            {value.label}
                          </MenuItem>
                        ))}
                      </Select>
                    </FormControl>
                    <FormControl fullWidth size="small">
                      <InputLabel id="mcp-preset-label">
                        Prebuilt query
                      </InputLabel>
                      <Select
                        labelId="mcp-preset-label"
                        label="Prebuilt query"
                        value={displayedMcpPreset}
                        onChange={(event) => {
                          const preset = mcpPresets.find(
                            (item) => item.id === event.target.value,
                          );
                          if (!preset) return;
                          setMcpPreset(preset.id);
                          setMcpTool(preset.tool);
                          setMcpSuggestion("");
                          setMcpArguments(
                            JSON.stringify(preset.arguments, null, 2),
                          );
                        }}
                      >
                        <MenuItem value="">Custom query</MenuItem>
                        {mcpPresets.map((preset) => (
                          <MenuItem key={preset.id} value={preset.id}>
                            {preset.label}
                          </MenuItem>
                        ))}
                      </Select>
                    </FormControl>
                  </Stack>
                  <Stack direction={{ xs: "column", md: "row" }} spacing={2}>
                    <FormControl fullWidth size="small">
                      <InputLabel id="mcp-tool-label">MCP tool</InputLabel>
                      <Select
                        labelId="mcp-tool-label"
                        label="MCP tool"
                        value={mcpTool}
                        onChange={(event) => {
                          setMcpPreset("");
                          selectMcpTool(event.target.value);
                        }}
                        disabled={mcpLoading || mcpTools.length === 0}
                      >
                        {mcpTool &&
                          !mcpTools.some((tool) => tool.name === mcpTool) && (
                            <MenuItem value={mcpTool}>{mcpTool}</MenuItem>
                          )}
                        {mcpTools.map((tool) => (
                          <MenuItem key={tool.name} value={tool.name}>
                            {tool.title
                              ? `${tool.title} · ${tool.name}`
                              : tool.name}
                          </MenuItem>
                        ))}
                      </Select>
                    </FormControl>
                    <FormControl fullWidth size="small">
                      <InputLabel id="mcp-suggestion-label">
                        Suggested arguments
                      </InputLabel>
                      <Select
                        labelId="mcp-suggestion-label"
                        label="Suggested arguments"
                        value={mcpSuggestion}
                        disabled={!mcpTool}
                        onChange={(event) => {
                          const suggestion = mcpSuggestions.find(
                            (item) => item.label === event.target.value,
                          );
                          if (!suggestion) return;
                          setMcpSuggestion(suggestion.label);
                          setMcpPreset("");
                          setMcpArguments(
                            JSON.stringify(suggestion.arguments, null, 2),
                          );
                        }}
                      >
                        {mcpSuggestions.map((suggestion) => (
                          <MenuItem
                            key={suggestion.label}
                            value={suggestion.label}
                          >
                            {suggestion.label}
                          </MenuItem>
                        ))}
                      </Select>
                    </FormControl>
                    <Tooltip title="Add every optional argument this tool accepts (sort, order, filterBy, filter…) while keeping your current values">
                      <span>
                        <Button
                          variant="outlined"
                          startIcon={<FilterListIcon />}
                          disabled={!selectedMcpTool?.inputSchema}
                          onClick={addAllArguments}
                          sx={{ whiteSpace: "nowrap", height: "100%" }}
                        >
                          All arguments
                        </Button>
                      </span>
                    </Tooltip>
                  </Stack>
                  <Typography variant="caption" color="text.secondary">
                    {anonymousWrite
                      ? "Sign in with a DemoEditor account to list and call WRITE tools."
                      : (selectedMcpTool?.description ??
                        "Loading tools from the selected MCP endpoint.")}
                  </Typography>
                  {selectedMcpProperties.length > 0 && (
                    <Stack
                      direction="row"
                      spacing={0.5}
                      useFlexGap
                      sx={{ flexWrap: "wrap" }}
                    >
                      {selectedMcpProperties.map((property) => (
                        <Tooltip
                          key={property.name}
                          title={property.description || property.type}
                        >
                          <Chip
                            size="small"
                            variant={property.required ? "filled" : "outlined"}
                            label={`${property.name}${property.required ? "*" : ""}: ${property.type}`}
                          />
                        </Tooltip>
                      ))}
                    </Stack>
                  )}
                  {mcpCapability === "write" && (
                    <Alert severity="warning">
                      WRITE calls can change the in-memory demo data. The sample
                      query creates a new record.
                    </Alert>
                  )}
                  {mcpError && <Alert severity="error">{mcpError}</Alert>}
                  <TextField
                    fullWidth
                    multiline
                    minRows={9}
                    label="Tool arguments (JSON)"
                    value={mcpArguments}
                    onChange={(event) => setMcpArguments(event.target.value)}
                    slotProps={{
                      htmlInput: {
                        spellCheck: false,
                        "aria-label": "MCP tool arguments JSON",
                      },
                    }}
                  />
                  <Stack
                    direction="row"
                    spacing={1}
                    sx={{ alignItems: "center" }}
                  >
                    <Button
                      variant="contained"
                      onClick={() => void runMcpQuery()}
                      disabled={mcpLoading || !mcpTool || anonymousWrite}
                    >
                      {mcpLoading ? "Running…" : "Run query"}
                    </Button>
                    {mcpLoading && <CircularProgress size={18} />}
                  </Stack>
                  {mcpResult && (
                    <McpResultDisplay result={JSON.parse(mcpResult)} />
                  )}
                </Stack>
              </CardContent>
            </Card>
          ) : isActivity && activityDenied ? (
            <Alert severity="warning">
              You do not have access to the MCP Command Center. Sign in with an
              account that has a NovaLabMCP DemoViewer, DemoEditor, or DemoAdmin
              role, or ask an administrator to enable anonymous access in
              workspace settings.
            </Alert>
          ) : isOperations ? (
            renderOperations()
          ) : isActivity ? (
            <Card variant="outlined">
              <CardContent>
                <Stack
                  direction={{ xs: "column", lg: "row" }}
                  spacing={1.5}
                  sx={{
                    alignItems: { lg: "center" },
                    justifyContent: "space-between",
                    mb: 2,
                  }}
                >
                  <Stack
                    direction="row"
                    spacing={1}
                    sx={{ alignItems: "center" }}
                  >
                    <Chip
                      size="small"
                      color={streamStatus === "Live" ? "success" : "warning"}
                      label={`${streamStatus}${paused ? " · Paused" : ""}`}
                    />
                    <Typography variant="body2" color="text.secondary">
                      Showing newest retained events · buffer limit 2,000 ·
                      ephemeral
                    </Typography>
                  </Stack>
                  <Stack
                    direction={{ xs: "column", sm: "row" }}
                    spacing={1}
                    sx={{ flexWrap: "wrap" }}
                  >
                    <TextField
                      size="small"
                      label="Search events"
                      value={activityQuery}
                      onChange={(event) => setActivityQuery(event.target.value)}
                    />
                    <FormControl size="small" sx={{ minWidth: 135 }}>
                      <InputLabel id="capability-filter">Capability</InputLabel>
                      <Select
                        labelId="capability-filter"
                        label="Capability"
                        value={activityCapability}
                        onChange={(event) =>
                          setActivityCapability(event.target.value)
                        }
                      >
                        <MenuItem value="">All capabilities</MenuItem>
                        <MenuItem value="READ">READ</MenuItem>
                        <MenuItem value="WRITE">WRITE</MenuItem>
                      </Select>
                    </FormControl>
                    <FormControl size="small" sx={{ minWidth: 130 }}>
                      <InputLabel id="outcome-filter">Outcome</InputLabel>
                      <Select
                        labelId="outcome-filter"
                        label="Outcome"
                        value={activityOutcome}
                        onChange={(event) =>
                          setActivityOutcome(event.target.value)
                        }
                      >
                        <MenuItem value="">All outcomes</MenuItem>
                        <MenuItem value="Success">Success</MenuItem>
                        <MenuItem value="ValidationError">
                          Validation error
                        </MenuItem>
                        <MenuItem value="Forbidden">Forbidden</MenuItem>
                        <MenuItem value="Error">Error</MenuItem>
                      </Select>
                    </FormControl>
                    <Button
                      onClick={() => setHideSuccesses((current) => !current)}
                    >
                      {hideSuccesses ? "Show successes" : "Hide successes"}
                    </Button>
                    <Button onClick={() => setPaused((current) => !current)}>
                      {paused ? "Resume" : "Pause"}
                    </Button>
                    <Button
                      onClick={() => {
                        setActivityCapability("");
                        setActivityOutcome("");
                        setActivityQuery("");
                        setHideSuccesses(false);
                      }}
                    >
                      Clear filters
                    </Button>
                    <Tooltip title="Hide the events currently listed in this browser. New events still appear.">
                      <Button onClick={clearActivityView}>Clear view</Button>
                    </Tooltip>
                    {canAdmin && (
                      <Button
                        color="error"
                        onClick={() => setClearLogOpen(true)}
                      >
                        Clear server log
                      </Button>
                    )}
                  </Stack>
                </Stack>
                {activityMasked && (
                  <Alert severity="info" sx={{ mb: 2 }}>
                    Caller names are hidden in this view. Sign in with the
                    NovaLabMCP DemoEditor or DemoAdmin role to see them.
                  </Alert>
                )}
                <Divider sx={{ mb: 1 }} />
                {filteredActivity.length === 0 ? (
                  <Box sx={{ py: 8, textAlign: "center" }}>
                    <Typography variant="h6">No MCP activity yet</Typography>
                    <Typography color="text.secondary">
                      Invoke a tool through one of the READ or WRITE endpoints
                      to see its event here.
                    </Typography>
                  </Box>
                ) : (
                  <Box sx={{ overflowX: "auto" }}>
                    <table className="activity-table">
                      <thead>
                        <tr>
                          {(
                            [
                              ["startedAt", "Time"],
                              ["capability", "Capability"],
                              ["scenario", "Scenario"],
                              ["tool", "Tool"],
                              ["url", "URL"],
                              ["caller", "Caller"],
                              ["durationMs", "Duration"],
                              ["outcome", "Outcome"],
                            ] as [ActivitySortKey, string][]
                          ).map(([key, title]) => (
                            <th
                              key={key}
                              aria-sort={
                                activitySort.key === key
                                  ? activitySort.direction === "asc"
                                    ? "ascending"
                                    : "descending"
                                  : "none"
                              }
                            >
                              <TableSortLabel
                                active={activitySort.key === key}
                                direction={
                                  activitySort.key === key
                                    ? activitySort.direction
                                    : "asc"
                                }
                                onClick={() => sortActivity(key)}
                              >
                                {title}
                              </TableSortLabel>
                            </th>
                          ))}
                          <th />
                        </tr>
                      </thead>
                      <tbody>
                        {filteredActivity.map((item) => (
                          <tr
                            key={item.id}
                            onClick={() =>
                              openDetails(item as unknown as RecordData)
                            }
                          >
                            <td>
                              {new Date(item.startedAt).toLocaleTimeString()}
                            </td>
                            <td>
                              <Chip
                                size="small"
                                label={item.capability}
                                color={
                                  item.capability === "WRITE"
                                    ? "warning"
                                    : "primary"
                                }
                              />
                            </td>
                            <td>{item.scenario}</td>
                            <td>
                              <code>{item.tool}</code>
                            </td>
                            <td>
                              <Typography
                                component="code"
                                variant="body2"
                                title={item.url}
                                sx={{
                                  display: "block",
                                  maxWidth: 320,
                                  overflow: "hidden",
                                  textOverflow: "ellipsis",
                                  whiteSpace: "nowrap",
                                  fontFamily: "monospace",
                                }}
                              >
                                {item.url || "—"}
                              </Typography>
                            </td>
                            <td>{item.caller}</td>
                            <td>{item.durationMs} ms</td>
                            <td>
                              <Chip
                                size="small"
                                label={item.outcome}
                                color={
                                  item.outcome === "Success"
                                    ? "success"
                                    : "error"
                                }
                              />
                            </td>
                            <td>
                              <Button
                                size="small"
                                onClick={(event) => {
                                  event.stopPropagation();
                                  void copyEvent(item);
                                }}
                              >
                                Copy
                              </Button>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </Box>
                )}
              </CardContent>
            </Card>
          ) : (
            <>
              <Stack
                direction={{ xs: "column", sm: "row" }}
                spacing={2}
                sx={{ mb: 2 }}
              >
                <Card variant="outlined" sx={{ flex: 1 }}>
                  <CardContent>
                    <Typography variant="overline" color="text.secondary">
                      RECORDS
                    </Typography>
                    <Typography variant="h5">
                      {totalCount === null ? "—" : totalCount.toLocaleString()}
                    </Typography>
                    <Typography variant="caption" color="text.secondary">
                      Matching {label(entity).toLowerCase()}
                    </Typography>
                  </CardContent>
                </Card>
                <Card variant="outlined" sx={{ flex: 1 }}>
                  <CardContent>
                    <Typography variant="overline" color="text.secondary">
                      SCENARIO
                    </Typography>
                    <Typography variant="h6">
                      {SCENARIOS[scenario].label}
                    </Typography>
                    <Typography variant="caption" color="text.secondary">
                      Isolated in-memory dataset
                    </Typography>
                  </CardContent>
                </Card>
                <Card variant="outlined" sx={{ flex: 1 }}>
                  <CardContent>
                    <Typography variant="overline" color="text.secondary">
                      MCP SURFACES
                    </Typography>
                    <Typography variant="h6">READ + WRITE</Typography>
                    <Typography variant="caption" color="text.secondary">
                      Separate endpoints · Streamable HTTP
                    </Typography>
                  </CardContent>
                </Card>
              </Stack>

              <Card variant="outlined">
                <CardContent>
                  <Stack
                    direction={{ xs: "column", md: "row" }}
                    spacing={1.5}
                    sx={{ mb: 2 }}
                  >
                    <TextField
                      fullWidth
                      size="small"
                      label={`Search ${label(entity).toLowerCase()}`}
                      value={query}
                      onChange={(event) => {
                        setQuery(event.target.value);
                        setPageModel((current) => ({ ...current, page: 0 }));
                      }}
                    />
                    {rows.some((item) => "status" in item) && (
                      <FormControl size="small" sx={{ minWidth: 170 }}>
                        <InputLabel id="status-filter">
                          {entity === "opportunities" ? "Stage" : "Status"}
                        </InputLabel>
                        <Select
                          labelId="status-filter"
                          label={
                            entity === "opportunities" ? "Stage" : "Status"
                          }
                          value={statusFilter}
                          onChange={(event) => {
                            setStatusFilter(event.target.value);
                            setPageModel((current) => ({
                              ...current,
                              page: 0,
                            }));
                          }}
                        >
                          <MenuItem value="">All</MenuItem>
                          {[
                            ...new Set(
                              rows
                                .map((item) =>
                                  valueText(
                                    item[
                                      entity === "opportunities"
                                        ? "stage"
                                        : "status"
                                    ],
                                  ),
                                )
                                .filter((value) => value !== "—"),
                            ),
                          ].map((value) => (
                            <MenuItem key={value} value={value}>
                              {value}
                            </MenuItem>
                          ))}
                        </Select>
                      </FormControl>
                    )}
                    <Button
                      onClick={() => {
                        setQuery("");
                        setStatusFilter("");
                        setSortModel([]);
                        setPageModel({ page: 0, pageSize: 10 });
                      }}
                    >
                      Clear filters
                    </Button>
                  </Stack>
                  {recordError && (
                    <Alert
                      severity="error"
                      sx={{ mb: 2 }}
                      action={
                        <Button
                          color="inherit"
                          size="small"
                          onClick={() => void loadRecords(true)}
                        >
                          Retry
                        </Button>
                      }
                    >
                      {recordError}
                    </Alert>
                  )}
                  <Box sx={{ height: 560, width: "100%" }}>
                    <DataGrid
                      rows={rows}
                      columns={columns}
                      getRowId={(record) => record.id}
                      rowCount={totalCount ?? 0}
                      loading={loading}
                      paginationMode="server"
                      sortingMode="server"
                      paginationModel={pageModel}
                      onPaginationModelChange={setPageModel}
                      onSortModelChange={setSortModel}
                      sortModel={sortModel}
                      pageSizeOptions={[10, 25, 50]}
                      disableRowSelectionOnClick
                      onRowClick={(parameters) => openDetails(parameters.row)}
                      localeText={{
                        noRowsLabel: recordError
                          ? "Unable to load records"
                          : "No records match these filters.",
                      }}
                      sx={{
                        border: 0,
                        "& .MuiDataGrid-columnHeaders": {
                          bgcolor: "action.hover",
                        },
                        "& .MuiDataGrid-row:hover": { cursor: "pointer" },
                      }}
                    />
                  </Box>
                </CardContent>
              </Card>
            </>
          )}

          <Box sx={{ mt: 3, display: { xs: "block", md: "none" } }}>
            <FormControl fullWidth size="small">
              <InputLabel id="mobile-entity">Navigate entities</InputLabel>
              <Select
                labelId="mobile-entity"
                label="Navigate entities"
                value={entity}
                onChange={(event) => navigate(scenario, event.target.value)}
              >
                {SCENARIOS[scenario].entities.map((item) => (
                  <MenuItem key={item} value={item}>
                    {label(item)}
                  </MenuItem>
                ))}
                <MenuItem value="mcp-operations">MCP operations</MenuItem>
                <MenuItem value="mcp-activity">MCP Command Center</MenuItem>
                <MenuItem value="mcp-editor">MCP Editor</MenuItem>
              </Select>
            </FormControl>
          </Box>
        </Box>
      </Box>

      <Dialog
        open={editorOpen}
        onClose={() => setEditorOpen(false)}
        fullWidth
        maxWidth="md"
      >
        <DialogTitle>
          {editing
            ? `Edit ${recordTitle(editing)}`
            : `Create ${label(entity).replace(/s$/, "")}`}
        </DialogTitle>
        <DialogContent>
          <Typography color="text.secondary" variant="body2" sx={{ mb: 1.5 }}>
            Provide the record fields as JSON. The API validates relationships
            and business rules before saving.
          </Typography>
          <TextField
            autoFocus
            fullWidth
            multiline
            minRows={12}
            label="Record data"
            value={draft}
            onChange={(event) => setDraft(event.target.value)}
            slotProps={{
              htmlInput: { spellCheck: false, "aria-label": "Record JSON" },
            }}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setEditorOpen(false)}>Cancel</Button>
          <Button variant="contained" onClick={() => void saveRecord()}>
            Save record
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={deleteTarget !== null}
        onClose={() => setDeleteTarget(null)}
      >
        <DialogTitle>Delete this record?</DialogTitle>
        <DialogContent>
          <Typography>
            Delete <strong>{recordTitle(deleteTarget)}</strong>? This action
            cannot be undone. Related records may prevent deletion.
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setDeleteTarget(null)}>Cancel</Button>
          <Button
            color="error"
            variant="contained"
            onClick={() => void deleteRecord()}
          >
            Confirm delete
          </Button>
        </DialogActions>
      </Dialog>

      <Dialog
        open={selectedRecord !== null}
        onClose={() => setSelectedRecord(null)}
        fullWidth
        maxWidth="md"
      >
        <DialogTitle>
          {isActivity ? "MCP activity details" : recordTitle(selectedRecord)}
        </DialogTitle>
        <DialogContent>
          <Tabs
            value={detailTab}
            onChange={(_, value: "data" | "json") => setDetailTab(value)}
            aria-label="Record details view"
            sx={{ mb: 2 }}
          >
            <Tab
              label="Data"
              value="data"
              id="details-tab-data"
              aria-controls="details-panel-data"
            />
            <Tab
              label="JSON"
              value="json"
              id="details-tab-json"
              aria-controls="details-panel-json"
            />
          </Tabs>
          <Box
            role="tabpanel"
            id="details-panel-data"
            aria-labelledby="details-tab-data"
            hidden={detailTab !== "data"}
          >
            {selectedRecord && detailTab === "data" && (
              <TableContainer>
                <Table size="small" aria-label="Record properties">
                  <TableHead>
                    <TableRow>
                      <TableCell>Property</TableCell>
                      <TableCell>Value</TableCell>
                    </TableRow>
                  </TableHead>
                  <TableBody>
                    {Object.entries(selectedRecord).map(([field, value]) => (
                      <TableRow key={field}>
                        <TableCell
                          component="th"
                          scope="row"
                          sx={{ verticalAlign: "top", width: "30%" }}
                        >
                          {field}
                        </TableCell>
                        <TableCell>
                          <TextField
                            fullWidth
                            size="small"
                            multiline
                            maxRows={8}
                            value={detailValue(value)}
                            slotProps={{
                              input: { readOnly: true },
                              htmlInput: { "aria-label": `${field} value` },
                            }}
                          />
                        </TableCell>
                      </TableRow>
                    ))}
                  </TableBody>
                </Table>
              </TableContainer>
            )}
          </Box>
          <Box
            role="tabpanel"
            id="details-panel-json"
            aria-labelledby="details-tab-json"
            hidden={detailTab !== "json"}
          >
            {selectedRecord && detailTab === "json" && (
              <HighlightedJson value={selectedRecord} />
            )}
          </Box>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setSelectedRecord(null)}>Close</Button>
          {!isActivity && canWrite && selectedRecord && (
            <Button
              onClick={() => {
                openEdit(selectedRecord);
                setSelectedRecord(null);
              }}
            >
              Edit
            </Button>
          )}
          {!isActivity && canWrite && selectedRecord && (
            <Button
              color="error"
              onClick={() => {
                setDeleteTarget(selectedRecord);
                setSelectedRecord(null);
              }}
            >
              Delete
            </Button>
          )}
          {isActivity && selectedRecord && (
            <Button
              onClick={() =>
                void copyEvent(selectedRecord as unknown as ActivityEvent)
              }
            >
              Copy event JSON
            </Button>
          )}
        </DialogActions>
      </Dialog>

      <Dialog
        open={selectedOperation !== null}
        onClose={() => setSelectedOperation(null)}
        fullWidth
        maxWidth="md"
      >
        <DialogTitle>
          {selectedOperation?.title ?? selectedOperation?.name ?? "Operation"}
        </DialogTitle>
        {selectedOperation && (
          <DialogContent>
            <Stack spacing={2}>
              <Typography color="text.secondary" variant="body2">
                {selectedOperation.description}
              </Typography>
              <Stack direction="row" spacing={1} sx={{ alignItems: "center" }}>
                <Chip
                  size="small"
                  label={selectedOperation.capability}
                  color={
                    selectedOperation.capability === "WRITE"
                      ? "warning"
                      : "primary"
                  }
                />
                <AnnotationChips annotations={selectedOperation.annotations} />
              </Stack>
              <TextField
                label="Endpoint URL"
                size="small"
                fullWidth
                value={operationUrl(selectedOperation.endpoint)}
                slotProps={{ input: { readOnly: true } }}
              />
              <Typography variant="subtitle2">JSON-RPC request</Typography>
              <HighlightedJson
                maxHeight={240}
                value={{
                  jsonrpc: "2.0",
                  id: 1,
                  method: selectedOperation.method,
                  params: {
                    name: selectedOperation.name,
                    arguments: (() => {
                      try {
                        return JSON.parse(operationArguments) as unknown;
                      } catch {
                        return "<invalid JSON>";
                      }
                    })(),
                  },
                }}
              />
              <Typography variant="subtitle2">Input schema</Typography>
              <HighlightedJson
                maxHeight={240}
                value={selectedOperation.inputSchema ?? {}}
              />
              <FormControl fullWidth size="small">
                <InputLabel id="operation-suggestion-label">
                  Suggested arguments
                </InputLabel>
                <Select
                  labelId="operation-suggestion-label"
                  label="Suggested arguments"
                  value=""
                  onChange={(event) => {
                    const suggestion = argumentSuggestions(
                      selectedOperation.name,
                      selectedOperation.inputSchema,
                    ).find((item) => item.label === event.target.value);
                    if (suggestion) {
                      setOperationArguments(
                        JSON.stringify(suggestion.arguments, null, 2),
                      );
                    }
                  }}
                >
                  {argumentSuggestions(
                    selectedOperation.name,
                    selectedOperation.inputSchema,
                  ).map((suggestion) => (
                    <MenuItem key={suggestion.label} value={suggestion.label}>
                      {suggestion.label}
                    </MenuItem>
                  ))}
                </Select>
              </FormControl>
              <TextField
                fullWidth
                multiline
                minRows={6}
                label="Arguments (JSON)"
                value={operationArguments}
                onChange={(event) => setOperationArguments(event.target.value)}
                slotProps={{
                  htmlInput: {
                    spellCheck: false,
                    "aria-label": "Operation arguments JSON",
                  },
                }}
              />
              {selectedOperation.capability === "WRITE" && (
                <Alert severity="warning">
                  WRITE operations change the in-memory demo data.
                </Alert>
              )}
              {operationError && (
                <Alert severity="error">{operationError}</Alert>
              )}
              {operationResult !== null && (
                <McpResultDisplay result={operationResult} />
              )}
            </Stack>
          </DialogContent>
        )}
        <DialogActions>
          <Button onClick={() => setSelectedOperation(null)}>Close</Button>
          {selectedOperation && (
            <Button
              onClick={() =>
                openOperationInEditor(selectedOperation, operationArguments)
              }
            >
              Open in MCP Editor
            </Button>
          )}
          {selectedOperation && (
            <Button
              variant="contained"
              disabled={
                operationLoading || !canCallOperation(selectedOperation)
              }
              onClick={() => void runOperation()}
            >
              {operationLoading ? "Calling…" : "Call operation"}
            </Button>
          )}
        </DialogActions>
      </Dialog>

      <Dialog open={clearLogOpen} onClose={() => setClearLogOpen(false)}>
        <DialogTitle>Clear the server activity log?</DialogTitle>
        <DialogContent>
          <Typography>
            This removes every retained MCP event for all users. Live events
            recorded afterwards will still appear.
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setClearLogOpen(false)}>Cancel</Button>
          <Button
            color="error"
            variant="contained"
            onClick={() => void clearActivityLog()}
          >
            Clear log
          </Button>
        </DialogActions>
      </Dialog>

      <Snackbar
        open={Boolean(success)}
        autoHideDuration={3500}
        onClose={() => setSuccess("")}
        message={success}
      />
      <Snackbar
        open={Boolean(error) && !loading}
        autoHideDuration={6500}
        onClose={() => setError("")}
        anchorOrigin={{ vertical: "bottom", horizontal: "right" }}
      >
        <Alert
          severity="error"
          onClose={() => setError("")}
          sx={{ width: "100%" }}
        >
          {error}
        </Alert>
      </Snackbar>
      {loading && (
        <CircularProgress
          size={18}
          sx={{ position: "fixed", right: 20, bottom: 20 }}
        />
      )}
    </Box>
  );
}
