"use client";

import {
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  Tab,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Tabs,
  Typography,
} from "@mui/material";
import { useState } from "react";
import { type ResultRecord, resultRows } from "./mcp-result-data";

function displayValue(value: unknown): string {
  return typeof value === "string"
    ? value
    : (JSON.stringify(value, null, 2) ?? "undefined");
}

export default function McpResultDisplay({ result }: { result: unknown }) {
  const [selected, setSelected] = useState<ResultRecord | null>(null);
  const [tab, setTab] = useState<"ui" | "json">("ui");
  const tables = resultRows(result);

  return (
    <Stack spacing={2}>
      <Typography variant="subtitle2">MCP response</Typography>
      {tables.map((rows, tableIndex) => {
        const columns = [
          ...new Set(rows.flatMap((row) => Object.keys(row))),
        ].slice(0, 6);
        return (
          // Result blocks are immutable snapshots and do not have stable IDs.
          // biome-ignore lint/suspicious/noArrayIndexKey: Result blocks may be identical.
          <TableContainer key={tableIndex}>
            <Table size="small" aria-label={`Results ${tableIndex + 1}`}>
              <TableHead>
                <TableRow>
                  {columns.map((column) => (
                    <TableCell key={column}>{column}</TableCell>
                  ))}
                  <TableCell>Details</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {rows.map((row, rowIndex) => (
                  <TableRow
                    // biome-ignore lint/suspicious/noArrayIndexKey: Rows may be identical and have no ID.
                    key={rowIndex}
                    hover
                    onClick={() => {
                      setSelected(row);
                      setTab("ui");
                    }}
                    sx={{ cursor: "pointer" }}
                  >
                    {columns.map((column) => (
                      <TableCell
                        key={column}
                        sx={{ maxWidth: 240, overflowWrap: "anywhere" }}
                      >
                        {displayValue(row[column])}
                      </TableCell>
                    ))}
                    <TableCell>
                      <Button
                        onClick={(event) => {
                          event.stopPropagation();
                          setSelected(row);
                          setTab("ui");
                        }}
                        aria-label={`View result ${rowIndex + 1} details`}
                      >
                        View
                      </Button>
                    </TableCell>
                  </TableRow>
                ))}
                {rows.length === 0 && (
                  <TableRow>
                    <TableCell>No results.</TableCell>
                  </TableRow>
                )}
              </TableBody>
            </Table>
          </TableContainer>
        );
      })}
      <Typography variant="subtitle2">Raw response</Typography>
      <Box
        component="pre"
        sx={{
          whiteSpace: "pre-wrap",
          overflowWrap: "anywhere",
          p: 2,
          m: 0,
          bgcolor: "action.hover",
          borderRadius: 2,
          maxHeight: 480,
          overflow: "auto",
        }}
      >
        {JSON.stringify(result, null, 2)}
      </Box>
      <Dialog
        open={selected !== null}
        onClose={() => setSelected(null)}
        fullWidth
        maxWidth="md"
      >
        <DialogTitle>Result details</DialogTitle>
        <DialogContent>
          <Tabs
            value={tab}
            onChange={(_, value: "ui" | "json") => setTab(value)}
            aria-label="Result details view"
            sx={{ mb: 2 }}
          >
            <Tab
              label="UI"
              value="ui"
              id="mcp-result-tab-ui"
              aria-controls="mcp-result-panel-ui"
            />
            <Tab
              label="JSON"
              value="json"
              id="mcp-result-tab-json"
              aria-controls="mcp-result-panel-json"
            />
          </Tabs>
          <Box
            role="tabpanel"
            id="mcp-result-panel-ui"
            aria-labelledby="mcp-result-tab-ui"
            hidden={tab !== "ui"}
          >
            {selected && tab === "ui" && (
              <Table size="small" aria-label="Result properties">
                <TableBody>
                  {Object.entries(selected).map(([field, value]) => (
                    <TableRow key={field}>
                      <TableCell
                        component="th"
                        scope="row"
                        sx={{ verticalAlign: "top", width: "30%" }}
                      >
                        {field}
                      </TableCell>
                      <TableCell
                        sx={{
                          whiteSpace: "pre-wrap",
                          overflowWrap: "anywhere",
                        }}
                      >
                        {displayValue(value)}
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            )}
          </Box>
          <Box
            role="tabpanel"
            id="mcp-result-panel-json"
            aria-labelledby="mcp-result-tab-json"
            hidden={tab !== "json"}
          >
            {selected && tab === "json" && (
              <Box
                component="pre"
                sx={{
                  whiteSpace: "pre-wrap",
                  overflowWrap: "anywhere",
                  p: 2,
                  m: 0,
                  bgcolor: "action.hover",
                  borderRadius: 2,
                }}
              >
                {JSON.stringify(selected, null, 2)}
              </Box>
            )}
          </Box>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setSelected(null)}>Close</Button>
        </DialogActions>
      </Dialog>
    </Stack>
  );
}
