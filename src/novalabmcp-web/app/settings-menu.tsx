"use client";

import MenuIcon from "@mui/icons-material/Menu";
import SettingsIcon from "@mui/icons-material/Settings";
import {
  Alert,
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  FormControl,
  FormControlLabel,
  IconButton,
  InputLabel,
  Menu,
  MenuItem,
  Select,
  Stack,
  Switch,
  Typography,
} from "@mui/material";
import { useState } from "react";
import { type AppSettings, useSettings } from "./providers";

export function SettingsMenu({
  canAdmin,
  getRequestHeaders,
}: {
  canAdmin: boolean;
  getRequestHeaders: () => Promise<HeadersInit>;
}) {
  const [anchor, setAnchor] = useState<HTMLElement | null>(null);
  const [open, setOpen] = useState(false);
  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState("");
  const { settings, error, save } = useSettings();

  async function update(update: Partial<AppSettings>) {
    setSaving(true);
    setSaveError("");
    try {
      await save(update, await getRequestHeaders());
    } catch (reason) {
      setSaveError(
        reason instanceof Error
          ? reason.message
          : "Settings could not be saved.",
      );
    } finally {
      setSaving(false);
    }
  }

  return (
    <>
      <IconButton
        aria-label="Open workspace menu"
        aria-controls={anchor ? "workspace-menu" : undefined}
        aria-expanded={Boolean(anchor)}
        aria-haspopup="menu"
        onClick={(event) => setAnchor(event.currentTarget)}
      >
        <MenuIcon />
      </IconButton>
      <Menu
        id="workspace-menu"
        anchorEl={anchor}
        open={Boolean(anchor)}
        onClose={() => setAnchor(null)}
      >
        <MenuItem
          onClick={() => {
            setAnchor(null);
            setOpen(true);
          }}
        >
          <SettingsIcon fontSize="small" sx={{ mr: 1 }} />
          Settings
        </MenuItem>
      </Menu>
      <Dialog
        open={open}
        onClose={() => setOpen(false)}
        fullWidth
        maxWidth="sm"
      >
        <DialogTitle>Settings</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            {(error || saveError) && (
              <Alert severity="error">{saveError || error}</Alert>
            )}
            {!canAdmin && (
              <Alert severity="info">
                Only a DemoAdmin can change workspace settings.
              </Alert>
            )}
            <Box>
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                Connection
              </Typography>
              <FormControlLabel
                control={
                  <Switch
                    checked={settings?.anonymousConnectionEnabled ?? false}
                    disabled={!canAdmin || !settings || saving}
                    onChange={(event) =>
                      void update({
                        anonymousConnectionEnabled: event.target.checked,
                      })
                    }
                  />
                }
                label="Allow anonymous connection"
              />
              <Typography variant="body2" color="text.secondary">
                Anonymous visitors can browse an isolated, read-only copy of the
                demo data. MCP endpoints and changes still require
                authorization.
              </Typography>
            </Box>
            <Box>
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                Appearance
              </Typography>
              <Typography variant="body2" color="text.secondary">
                Choose the default theme for visitors without a browser
                preference.
              </Typography>
            </Box>
            <FormControl fullWidth size="small">
              <InputLabel id="theme-preference-label">Default theme</InputLabel>
              <Select
                labelId="theme-preference-label"
                label="Default theme"
                value={settings?.defaultTheme ?? "system"}
                disabled={!canAdmin || !settings || saving}
                onChange={(event) => {
                  const value = event.target.value;
                  if (
                    value === "light" ||
                    value === "dark" ||
                    value === "system"
                  ) {
                    void update({ defaultTheme: value });
                  }
                }}
              >
                <MenuItem value="system">System</MenuItem>
                <MenuItem value="light">Light</MenuItem>
                <MenuItem value="dark">Dark</MenuItem>
              </Select>
            </FormControl>
            <Box>
              <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
                User management
              </Typography>
              <Typography variant="body2" color="text.secondary">
                Users and administrator roles are managed in Microsoft Entra.
                User management is not available in this app.
              </Typography>
            </Box>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setOpen(false)}>Close</Button>
        </DialogActions>
      </Dialog>
    </>
  );
}
