export type JsonSchema = {
  type?: string | string[];
  description?: string;
  properties?: Record<string, JsonSchema>;
  required?: string[];
  default?: unknown;
  enum?: unknown[];
};

export type ArgumentSuggestion = {
  label: string;
  arguments: Record<string, unknown>;
};

type Example = [label: string, args: Record<string, unknown>];

// Seed-aware examples that exercise the richer list arguments and realistic payloads.
const EXAMPLES: Record<string, Example[]> = {
  readonly_itsm_list_tickets: [
    [
      "Open P1 incidents, soonest due first",
      { filterBy: "priority", filter: "P1", sort: "dueAt", order: "asc" },
    ],
    [
      "In-progress tickets, 25 per page",
      { filterBy: "status", filter: "In Progress", page: 1, pageSize: 25 },
    ],
    ["Search VPN tickets", { query: "VPN", sort: "title", order: "asc" }],
  ],
  readonly_itsm_get_ticket: [
    ["Get ticket INC-41000", { id: "itsm-tickets-001" }],
  ],
  readonly_itsm_list_employees: [
    [
      "Engineering employees by name",
      { filterBy: "department", filter: "Engineering", sort: "name" },
    ],
    ["Employees in London", { filterBy: "location", filter: "London" }],
  ],
  readonly_itsm_list_teams: [["Teams by name", { sort: "name", order: "asc" }]],
  readonly_itsm_list_assets: [
    [
      "Laptops by asset tag",
      { filterBy: "type", filter: "Laptop", sort: "assetTag" },
    ],
    ["Microsoft devices", { filterBy: "manufacturer", filter: "Microsoft" }],
  ],
  readonly_itsm_search_knowledge: [
    ["VPN articles", { query: "VPN" }],
    [
      "Endpoint articles about BitLocker",
      { query: "BitLocker", filterBy: "category", filter: "Endpoint" },
    ],
  ],
  readwrite_itsm_create_ticket: [
    [
      "Create a P1 incident",
      {
        ticket: {
          title: "Payroll export failing for EMEA",
          description:
            "Payroll export validation fails for all EMEA employees.",
          type: "Incident",
          status: "New",
          priority: "P1",
          category: "Business Applications",
          requesterId: "itsm-employees-001",
          supportTeamId: "itsm-teams-005",
          impactStatement: "Payroll cannot be submitted for 180 employees.",
        },
      },
    ],
  ],
  readwrite_itsm_update_ticket: [
    [
      "Move a ticket to In Progress",
      { id: "itsm-tickets-002", changes: { status: "In Progress" } },
    ],
  ],
  readwrite_itsm_assign_ticket: [
    [
      "Assign to Identity & Access",
      {
        id: "itsm-tickets-001",
        employeeId: "itsm-employees-006",
        teamId: "itsm-teams-002",
      },
    ],
  ],
  readwrite_itsm_add_comment: [
    [
      "Add an internal comment",
      {
        ticketId: "itsm-tickets-001",
        body: "Investigating with Network Operations.",
        visibility: "Internal",
      },
    ],
  ],
  readwrite_itsm_resolve_ticket: [
    [
      "Resolve with a summary",
      {
        id: "itsm-tickets-002",
        resolutionSummary: "Renewed the VPN certificate and confirmed access.",
      },
    ],
  ],
  readwrite_itsm_close_ticket: [
    ["Close a resolved ticket", { id: "itsm-tickets-004", confirm: true }],
  ],
  readwrite_itsm_delete_ticket: [
    ["Delete a ticket (confirmed)", { id: "itsm-tickets-040", confirm: true }],
  ],
  readonly_crm_list_accounts: [
    [
      "Financial Services accounts by name",
      { filterBy: "industry", filter: "Financial Services", sort: "name" },
    ],
    [
      "Current customers",
      { filterBy: "relationshipStatus", filter: "Customer" },
    ],
  ],
  readonly_crm_get_account: [["Get an account", { id: "crm-accounts-001" }]],
  readonly_crm_list_contacts: [
    [
      "Decision makers",
      { filterBy: "buyingCommitteeRole", filter: "Decision maker" },
    ],
    ["Contacts for one account", { query: "crm-accounts-001" }],
  ],
  readonly_crm_list_leads: [
    [
      "Qualified leads, highest score first",
      {
        filterBy: "qualificationStatus",
        filter: "Qualified",
        sort: "score",
        order: "desc",
      },
    ],
  ],
  readonly_crm_list_opportunities: [
    [
      "Negotiation stage, largest first",
      {
        filterBy: "stage",
        filter: "Negotiation",
        sort: "amount",
        order: "desc",
      },
    ],
    ["Commit forecast", { filterBy: "forecastCategory", filter: "Commit" }],
  ],
  readonly_crm_list_activities: [
    [
      "Open activities by due date",
      { filterBy: "status", filter: "Open", sort: "dueDate" },
    ],
  ],
  readonly_crm_search_records: [["Search Northstar", { query: "Northstar" }]],
  readwrite_crm_create_account: [
    [
      "Create a prospect account",
      {
        account: {
          name: "Adatum Robotics",
          industry: "Manufacturing",
          headquarters: "Seattle",
          relationshipStatus: "Prospect",
          ownerId: "itsm-employees-001",
        },
      },
    ],
  ],
  readwrite_crm_update_account: [
    [
      "Mark an account for expansion",
      { id: "crm-accounts-001", changes: { relationshipStatus: "Expansion" } },
    ],
  ],
  readwrite_crm_create_contact: [
    [
      "Create a contact",
      {
        contact: {
          name: "Avery Chen",
          email: "avery.chen@example.com",
          jobTitle: "VP Operations",
          accountId: "crm-accounts-001",
        },
      },
    ],
  ],
  readwrite_crm_update_contact: [
    [
      "Update a job title",
      {
        id: "crm-contacts-001",
        changes: { jobTitle: "Chief Operating Officer" },
      },
    ],
  ],
  readwrite_crm_create_lead: [
    [
      "Create a website lead",
      {
        lead: {
          name: "Jordan Lee · Adatum Robotics",
          company: "Adatum Robotics",
          source: "Website enquiry",
          qualificationStatus: "New",
          score: 70,
        },
      },
    ],
  ],
  readwrite_crm_qualify_lead: [
    [
      "Qualify a lead",
      {
        id: "crm-leads-002",
        accountId: "crm-accounts-002",
        contactId: "crm-contacts-002",
        confirm: true,
      },
    ],
  ],
  readwrite_crm_create_opportunity: [
    [
      "Create a qualification-stage opportunity",
      {
        opportunity: {
          name: "Copilot rollout · Northstar Components",
          accountId: "crm-accounts-001",
          ownerId: "itsm-employees-001",
          amount: 120000,
          currency: "USD",
          stage: "Qualification",
          probability: 10,
          expectedCloseDate: "2026-12-15",
        },
      },
    ],
  ],
  readwrite_crm_update_opportunity: [
    [
      "Update the next step",
      {
        id: "crm-opportunities-004",
        changes: { nextStep: "Send the revised proposal to procurement." },
      },
    ],
  ],
  readwrite_crm_log_activity: [
    [
      "Log a discovery call",
      {
        entry: {
          name: "Discovery call · Northstar Components",
          type: "Call",
          subject: "Confirm modernization priorities",
          dueDate: "2026-12-20",
          status: "Open",
          accountId: "crm-accounts-001",
          ownerId: "itsm-employees-001",
        },
      },
    ],
  ],
  readwrite_crm_delete_record: [
    [
      "Delete a lead (confirmed)",
      { entity: "leads", id: "crm-leads-035", confirm: true },
    ],
  ],
  readonly_pm_list_portfolios: [["Portfolios by name", { sort: "name" }]],
  readonly_pm_list_projects: [
    [
      "Red projects, largest budget first",
      { filterBy: "health", filter: "Red", sort: "budget", order: "desc" },
    ],
    ["Projects in planning", { filterBy: "status", filter: "Planning" }],
  ],
  readonly_pm_get_project: [["Get a project", { id: "projects-projects-001" }]],
  readonly_pm_list_tasks: [
    ["Blocked tasks", { filterBy: "status", filter: "Blocked" }],
    [
      "Critical tasks by due date",
      { filterBy: "priority", filter: "Critical", sort: "dueDate" },
    ],
    ["Tasks for one project", { query: "projects-projects-001", pageSize: 25 }],
  ],
  readonly_pm_list_milestones: [
    [
      "In-progress milestones by planned date",
      { filterBy: "status", filter: "In Progress", sort: "plannedDate" },
    ],
  ],
  readonly_pm_list_risks: [
    [
      "Open risks, highest score first",
      { filterBy: "status", filter: "Open", sort: "score", order: "desc" },
    ],
  ],
  readonly_pm_get_project_health: [
    ["Health of a Red project", { id: "projects-projects-003" }],
  ],
  readwrite_pm_create_project: [
    [
      "Create a planning project",
      {
        project: {
          name: "Field Service Mobility",
          portfolioId: "projects-portfolios-001",
          status: "Planning",
          health: "Green",
          budget: 450000,
          currency: "USD",
          startDate: "2026-12-01",
          endDate: "2027-06-30",
        },
      },
    ],
  ],
  readwrite_pm_update_project: [
    [
      "Set project health to Amber",
      { id: "projects-projects-003", changes: { health: "Amber" } },
    ],
  ],
  readwrite_pm_create_task: [
    [
      "Create a high-priority task",
      {
        task: {
          name: "Draft cutover plan",
          projectId: "projects-projects-001",
          priority: "High",
          status: "To Do",
          assigneeId: "projects-team-members-002",
          dueDate: "2026-12-31",
        },
      },
    ],
  ],
  readwrite_pm_update_task: [
    [
      "Start a task",
      { id: "projects-tasks-003", changes: { status: "In Progress" } },
    ],
  ],
  readwrite_pm_assign_task: [
    [
      "Reassign a task",
      { id: "projects-tasks-003", assigneeId: "projects-team-members-005" },
    ],
  ],
  readwrite_pm_complete_task: [
    ["Complete an unblocked task", { id: "projects-tasks-002", confirm: true }],
  ],
  readwrite_pm_create_milestone: [
    [
      "Create a go-live milestone",
      {
        milestone: {
          name: "Go-live readiness",
          projectId: "projects-projects-001",
          plannedDate: "2026-12-15",
          status: "Planned",
        },
      },
    ],
  ],
  readwrite_pm_update_milestone: [
    [
      "Start a milestone",
      { id: "projects-milestones-002", changes: { status: "In Progress" } },
    ],
  ],
  readwrite_pm_create_risk: [
    [
      "Create a supplier risk",
      {
        risk: {
          name: "Vendor delivery delay",
          projectId: "projects-projects-001",
          probability: 3,
          impact: 4,
          status: "Open",
          mitigation: "Agree a fallback supplier with procurement.",
        },
      },
    ],
  ],
  readwrite_pm_update_risk: [
    [
      "Update a mitigation",
      {
        id: "projects-risks-002",
        changes: { mitigation: "Escalate to the sponsor weekly." },
      },
    ],
  ],
  readwrite_pm_add_status_update: [
    [
      "Add a weekly status update",
      {
        update: {
          name: "Weekly delivery update",
          projectId: "projects-projects-001",
          reportingPeriod: "2026-W50",
          summary: "Integration testing is on track.",
          health: "Green",
        },
      },
    ],
  ],
  readwrite_pm_delete_record: [
    [
      "Delete a status update (confirmed)",
      {
        entity: "status-updates",
        id: "projects-status-updates-020",
        confirm: true,
      },
    ],
  ],
};

function schemaType(schema: JsonSchema | undefined) {
  const type = Array.isArray(schema?.type)
    ? schema.type.find((item) => item !== "null")
    : schema?.type;
  return type ?? "string";
}

function placeholder(name: string, schema: JsonSchema | undefined): unknown {
  if (schema?.default !== undefined && schema.default !== null)
    return schema.default;
  if (schema?.enum?.length) return schema.enum[0];
  switch (schemaType(schema)) {
    case "integer":
    case "number":
      return name === "pageSize" ? 10 : 1;
    case "boolean":
      return false;
    case "object":
      return {};
    case "array":
      return [];
    default:
      return name === "order" ? "asc" : "";
  }
}

export function schemaProperties(schema: unknown) {
  const value = schema as JsonSchema | undefined;
  const required = new Set(value?.required ?? []);
  return Object.entries(value?.properties ?? {}).map(([name, property]) => ({
    name,
    type: schemaType(property),
    description: property.description ?? "",
    required: required.has(name),
  }));
}

export function schemaTemplate(schema: unknown, requiredOnly: boolean) {
  const value = schema as JsonSchema | undefined;
  const required = new Set(value?.required ?? []);
  return Object.fromEntries(
    Object.entries(value?.properties ?? {})
      .filter(([name]) => !requiredOnly || required.has(name))
      .map(([name, property]) => [name, placeholder(name, property)]),
  );
}

export function argumentSuggestions(
  toolName: string,
  schema: unknown,
): ArgumentSuggestion[] {
  const curated = (EXAMPLES[toolName] ?? []).map(([label, args]) => ({
    label,
    arguments: args,
  }));
  const required = schemaTemplate(schema, true);
  const all = schemaTemplate(schema, false);
  const generic: ArgumentSuggestion[] = [];
  if (Object.keys(all).length === 0) {
    generic.push({ label: "No arguments", arguments: {} });
  } else {
    if (Object.keys(required).length > 0 || curated.length === 0) {
      generic.push({ label: "Required arguments only", arguments: required });
    }
    if (Object.keys(all).length > Object.keys(required).length) {
      generic.push({ label: "All arguments (template)", arguments: all });
    }
  }
  return [...curated, ...generic];
}
