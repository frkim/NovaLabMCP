"use client";

import {
  type AccountInfo,
  AuthError,
  InteractionRequiredAuthError,
  type IPublicClientApplication,
  PublicClientApplication,
} from "@azure/msal-browser";
import { CssBaseline, createTheme, ThemeProvider } from "@mui/material";
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";

const clientId = process.env.NEXT_PUBLIC_ENTRA_CLIENT_ID ?? "";
const tenantId = process.env.NEXT_PUBLIC_ENTRA_TENANT_ID ?? "";
const apiScope = process.env.NEXT_PUBLIC_ENTRA_API_SCOPE ?? "";
const authEnabled = Boolean(clientId && tenantId && apiScope);

type AuthContextValue = {
  enabled: boolean;
  ready: boolean;
  account: AccountInfo | null;
  roles: string[];
  error: string;
  getAccessToken: (forceRefresh?: boolean) => Promise<string | null>;
  signIn: () => Promise<void>;
  signOut: () => Promise<void>;
};

const AuthContext = createContext<AuthContextValue>({
  enabled: false,
  ready: true,
  account: null,
  roles: [],
  error: "",
  getAccessToken: async () => null,
  signIn: async () => {},
  signOut: async () => {},
});

type ThemePreference = "light" | "dark" | "system";
export type AppSettings = {
  anonymousConnectionEnabled: boolean;
  defaultTheme: ThemePreference;
};
const settingsUrl = `${(
  process.env.NEXT_PUBLIC_API_URL ??
    (process.env.NODE_ENV === "development" ? "http://localhost:5290" : "")
).replace(/\/+$/, "")}/api/v1/settings`;
const SettingsContext = createContext<{
  settings: AppSettings | null;
  error: string;
  save: (update: Partial<AppSettings>, headers: HeadersInit) => Promise<void>;
}>({
  settings: null,
  error: "",
  save: async () => {},
});

export function useSettings() {
  return useContext(SettingsContext);
}

const ThemePreferenceContext = createContext<{
  preference: ThemePreference;
  setPreference: (preference: ThemePreference) => void;
}>({ preference: "system", setPreference: () => {} });

export function useThemePreference() {
  return useContext(ThemePreferenceContext);
}

export function useAuth() {
  return useContext(AuthContext);
}

type AuthStage = "initialize" | "token" | "signIn" | "signOut";

const authStageText: Record<AuthStage, string> = {
  initialize: "completing Microsoft Entra sign-in when the page loaded",
  token: "getting an access token for the NovaLabMCP API",
  signIn: "redirecting to Microsoft Entra sign-in",
  signOut: "signing out of Microsoft Entra ID",
};

export function describeAuthError(reason: unknown, stage: AuthStage) {
  const during = authStageText[stage];
  if (!(reason instanceof AuthError)) {
    return `Microsoft Entra authentication failed while ${during}: ${
      reason instanceof Error ? reason.message : "unknown error"
    }`;
  }

  const code = [reason.errorCode, reason.subError].filter(Boolean).join(" / ");
  const details = ` (MSAL error: ${code}${
    reason.correlationId ? `, correlation ID ${reason.correlationId}` : ""
  })`;
  if (reason instanceof InteractionRequiredAuthError) {
    return `Your Microsoft Entra session needs you to sign in again before ${during}. Select Sign in again.${details}`;
  }
  switch (reason.errorCode) {
    case "timed_out":
    case "monitor_window_timeout":
    case "redirect_bridge_timeout":
      return `Microsoft Entra did not respond in time while ${during}. This happens in the browser before any NovaLabMCP API call, so it is not caused by the API being idle. Check that login.microsoftonline.com is reachable and not blocked by a VPN, proxy, browser extension, or third-party cookie setting, then select Sign in again or reload the page.${details}`;
    case "interaction_in_progress":
      return `Another Microsoft Entra sign-in is already in progress in this browser. Close other NovaLabMCP tabs or sign-in windows, then reload the page.${details}`;
    case "user_cancelled":
      return `Microsoft Entra sign-in was cancelled. Select Sign in to try again.${details}`;
    case "no_network_connectivity":
    case "post_request_failed":
    case "endpoints_resolution_error":
      return `The browser could not reach Microsoft Entra ID while ${during}. Check your network connection, then retry.${details}`;
    default:
      return `Microsoft Entra authentication failed while ${during}: ${reason.errorMessage || reason.message}${details}`;
  }
}

export function Providers({
  children,
}: Readonly<{ children: React.ReactNode }>) {
  const [preference, setPreferenceState] = useState<ThemePreference>("system");
  const [systemDark, setSystemDark] = useState(false);
  const [settings, setSettings] = useState<AppSettings | null>(null);
  const [settingsError, setSettingsError] = useState("");
  const [instance, setInstance] = useState<IPublicClientApplication | null>(
    null,
  );
  const [account, setAccount] = useState<AccountInfo | null>(null);
  const [roles, setRoles] = useState<string[]>([]);
  const [authReady, setAuthReady] = useState(!authEnabled);
  const [authError, setAuthError] = useState("");

  useEffect(() => {
    if (!authEnabled) return;
    let active = true;
    const application = new PublicClientApplication({
      auth: {
        clientId,
        authority: `https://login.microsoftonline.com/${tenantId}`,
        redirectUri: window.location.origin,
      },
      cache: { cacheLocation: "sessionStorage" },
    });

    void application
      .initialize()
      .then(() => application.handleRedirectPromise())
      .then((result) => {
        const signedIn =
          result?.account ??
          application.getActiveAccount() ??
          application.getAllAccounts()[0] ??
          null;
        if (signedIn) application.setActiveAccount(signedIn);
        if (active) {
          setInstance(application);
          setAccount(signedIn);
          setAuthReady(true);
        }
      })
      .catch((reason: unknown) => {
        if (active) {
          setInstance(application);
          setAuthError(describeAuthError(reason, "initialize"));
          setAuthReady(true);
        }
      });

    return () => {
      active = false;
    };
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    void fetch(settingsUrl, { signal: controller.signal, cache: "no-store" })
      .then(async (response) => {
        if (!response.ok)
          throw new Error(`Settings request failed (${response.status}).`);
        return (await response.json()) as AppSettings;
      })
      .then((value) => {
        setSettings(value);
        if (!window.localStorage.getItem("novalabmcp-theme")) {
          setPreferenceState(value.defaultTheme);
        }
      })
      .catch((reason: unknown) => {
        if (!controller.signal.aborted) {
          setSettingsError(
            reason instanceof Error
              ? reason.message
              : "Settings could not be loaded.",
          );
        }
      });
    return () => controller.abort();
  }, []);

  const saveSettings = useCallback(
    async (update: Partial<AppSettings>, headers: HeadersInit) => {
      const response = await fetch(settingsUrl, {
        method: "PATCH",
        headers,
        body: JSON.stringify(update),
      });
      if (!response.ok)
        throw new Error(`Settings could not be saved (${response.status}).`);
      const value = (await response.json()) as AppSettings;
      setSettings(value);
      setSettingsError("");
      if (update.defaultTheme) {
        window.localStorage.removeItem("novalabmcp-theme");
        setPreferenceState(value.defaultTheme);
      }
    },
    [],
  );
  const settingsValue = useMemo(
    () => ({ settings, error: settingsError, save: saveSettings }),
    [settings, settingsError, saveSettings],
  );

  const signIn = useCallback(async () => {
    if (!instance) return;
    try {
      setAuthError("");
      await instance.loginRedirect({ scopes: [apiScope] });
    } catch (reason) {
      setAuthError(describeAuthError(reason, "signIn"));
    }
  }, [instance]);

  const signOut = useCallback(async () => {
    if (!instance || !account) return;
    try {
      await instance.logoutRedirect({ account });
    } catch (reason) {
      setAuthError(describeAuthError(reason, "signOut"));
    }
  }, [account, instance]);

  const getAccessToken = useCallback(
    async (forceRefresh = false) => {
      if (!authEnabled || !instance || !account) return null;
      try {
        const result = await instance.acquireTokenSilent({
          account,
          scopes: [apiScope],
          forceRefresh,
        });
        const encodedClaims = result.accessToken
          .split(".")[1]
          .replaceAll("-", "+")
          .replaceAll("_", "/");
        const claims = JSON.parse(
          window.atob(
            encodedClaims.padEnd(Math.ceil(encodedClaims.length / 4) * 4, "="),
          ),
        ) as { roles?: unknown };
        setRoles(
          Array.isArray(claims.roles)
            ? claims.roles.filter(
                (claim): claim is string => typeof claim === "string",
              )
            : [],
        );
        setAuthError("");
        return result.accessToken;
      } catch (reason) {
        const message = describeAuthError(reason, "token");
        setAuthError(message);
        throw new Error(message);
      }
    },
    [account, instance],
  );

  useEffect(() => {
    const savedMode = window.localStorage.getItem("novalabmcp-theme");
    if (
      savedMode === "light" ||
      savedMode === "dark" ||
      savedMode === "system"
    ) {
      setPreferenceState(savedMode);
    }
    const media = window.matchMedia("(prefers-color-scheme: dark)");
    setSystemDark(media.matches);
    const updateSystem = (event: MediaQueryListEvent) =>
      setSystemDark(event.matches);
    media.addEventListener("change", updateSystem);
    return () => media.removeEventListener("change", updateSystem);
  }, []);

  const setPreference = useCallback((next: ThemePreference) => {
    window.localStorage.setItem("novalabmcp-theme", next);
    setPreferenceState(next);
  }, []);
  const mode =
    preference === "system" ? (systemDark ? "dark" : "light") : preference;
  const themePreferenceValue = useMemo(
    () => ({ preference, setPreference }),
    [preference, setPreference],
  );

  const theme = useMemo(
    () =>
      createTheme({
        palette: {
          mode,
          primary: { main: mode === "dark" ? "#8ab4ff" : "#2558a8" },
          secondary: { main: "#087e8b" },
          background:
            mode === "dark"
              ? { default: "#111820", paper: "#18232e" }
              : { default: "#f4f7fb", paper: "#ffffff" },
        },
        shape: { borderRadius: 10 },
        typography: {
          fontFamily: 'Inter, "Segoe UI", Arial, sans-serif',
          h4: { fontWeight: 700, letterSpacing: "-0.03em" },
          h5: { fontWeight: 700, letterSpacing: "-0.02em" },
          button: { textTransform: "none", fontWeight: 600 },
        },
        components: {
          MuiButton: { styleOverrides: { root: { borderRadius: 8 } } },
          MuiPaper: { styleOverrides: { root: { backgroundImage: "none" } } },
        },
      }),
    [mode],
  );

  const authValue = useMemo(
    () => ({
      enabled: authEnabled,
      ready: authReady,
      account,
      roles,
      error: authError,
      getAccessToken,
      signIn,
      signOut,
    }),
    [account, authError, authReady, getAccessToken, roles, signIn, signOut],
  );

  return (
    <AuthContext.Provider value={authValue}>
      <SettingsContext.Provider value={settingsValue}>
        <ThemePreferenceContext.Provider value={themePreferenceValue}>
          <ThemeProvider theme={theme}>
            <CssBaseline />
            {children}
          </ThemeProvider>
        </ThemePreferenceContext.Provider>
      </SettingsContext.Provider>
    </AuthContext.Provider>
  );
}
