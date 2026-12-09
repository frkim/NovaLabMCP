"use client";

import { Box } from "@mui/material";
import type { ReactNode } from "react";

export function HighlightedJson({
  value,
  maxHeight,
}: {
  value: unknown;
  maxHeight?: number;
}) {
  const json = JSON.stringify(value, null, 2) ?? "undefined";
  const tokens = json.matchAll(
    /"(?:\\.|[^"\\])*"|-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?|\b(?:true|false|null)\b/g,
  );
  const highlighted: ReactNode[] = [];
  let end = 0;
  for (const token of tokens) {
    const part = token[0];
    highlighted.push(json.slice(end, token.index));
    end = token.index + part.length;
    const isKey = part.startsWith('"') && json.slice(end).startsWith(":");
    const color = isKey
      ? "primary.main"
      : part.startsWith('"')
        ? "success.main"
        : "secondary.main";
    highlighted.push(
      <Box
        component="span"
        key={token.index}
        sx={{ color, fontWeight: isKey ? 700 : 600 }}
      >
        {part}
      </Box>,
    );
  }
  highlighted.push(json.slice(end));

  return (
    <Box
      component="pre"
      sx={{
        whiteSpace: "pre-wrap",
        overflowWrap: "anywhere",
        p: 2,
        m: 0,
        bgcolor: "action.hover",
        borderRadius: 2,
        fontFamily: "monospace",
        ...(maxHeight ? { maxHeight, overflow: "auto" } : {}),
      }}
    >
      {highlighted}
    </Box>
  );
}
