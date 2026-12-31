import { fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { App } from "../src/App";
import {
  GITHUB_PROFILE_URL,
  GITHUB_REPO_URL,
} from "../src/components/AboutDialog";
import { THEME_STORAGE_KEY } from "../src/lib/theme";

function mockSetupStatus(payload: {
  configured: boolean;
  config_path?: string;
  has_wizard_progress?: boolean;
}) {
  return vi.fn(async (input: RequestInfo | URL) => {
    const url = typeof input === "string" ? input : input.toString();
    if (url.startsWith("/api/setup/status")) {
      return {
        ok: true,
        status: 200,
        json: async () => ({
          configured: payload.configured,
          config_path: payload.config_path ?? "C:\\magang-log\\config\\config.yaml",
          has_wizard_progress: payload.has_wizard_progress ?? false,
        }),
      };
    }
    if (url.startsWith("/api/status/today")) {
      return {
        ok: true,
        status: 200,
        json: async () => ({
          target_date: "2026-12-31",
          status: "DRAFTED",
          is_workday: true,
          is_holiday: false,
          holiday_name: null,
          has_submitted_entry: false,
          needs_user_action: true,
        }),
      };
    }
    return {
      ok: false,
      status: 404,
      json: async () => ({ detail: "No active entry" }),
    };
  });
}

beforeEach(() => {
  window.localStorage.clear();
  document.documentElement.setAttribute("data-theme", "light");
  window.history.replaceState({}, "", "/");
});

afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe("LocalDashboard navigation shell, theme toggle, first-run gate, and About dialog", () => {
  it("opens configured launches directly into Hari Ini with no Setup Wizard button", async () => {
    vi.stubGlobal("fetch", mockSetupStatus({ configured: true }));

    render(<App />);

    expect(await screen.findByRole("heading", { level: 1, name: /31 Desember 2026/i })).toBeInTheDocument();
    expect(screen.getByRole("complementary", { name: "Navigasi aplikasi" })).toBeInTheDocument();
    expect(screen.getByRole("main")).toBeInTheDocument();

    const todayBtn = screen.getByRole("button", { name: "Hari Ini" });
    expect(todayBtn).toHaveAttribute("aria-current", "page");
    expect(screen.queryByRole("button", { name: /setup wizard/i })).not.toBeInTheDocument();
  });

  it("routes unconfigured launches into SetupWizard without flashing LocalDashboard", async () => {
    vi.stubGlobal(
      "fetch",
      mockSetupStatus({ configured: false, has_wizard_progress: true }),
    );

    render(<App />);

    expect(
      await screen.findByRole("heading", { level: 1, name: "Pengaturan Awal MagangLog" }),
    ).toBeInTheDocument();
    expect(
      screen.getByText(/Progres pengaturan sebelumnya terdeteksi/i),
    ).toBeInTheDocument();
    expect(screen.queryByRole("navigation", { name: "Navigasi utama" })).not.toBeInTheDocument();
  });

  it("honors ?view=setup even when backend reports configured", async () => {
    window.history.replaceState({}, "", "/?view=setup");
    vi.stubGlobal("fetch", mockSetupStatus({ configured: true }));

    render(<App />);

    expect(
      await screen.findByRole("heading", { level: 1, name: "Pengaturan Awal MagangLog" }),
    ).toBeInTheDocument();
    expect(screen.queryByRole("navigation", { name: "Navigasi utama" })).not.toBeInTheDocument();
  });

  it("shows explicit error state and recovers on retry when status check fails", async () => {
    const user = userEvent.setup();
    const fetchMock = vi
      .fn()
      .mockRejectedValueOnce(new Error("Jaringan lokal terputus."))
      .mockImplementation(async (input: RequestInfo | URL) => {
        const url = typeof input === "string" ? input : input.toString();
        if (url.startsWith("/api/setup/status")) {
          return {
            ok: true,
            status: 200,
            json: async () => ({
              configured: true,
              config_path: "C:\\magang-log\\config\\config.yaml",
              has_wizard_progress: false,
            }),
          };
        }
        if (url.startsWith("/api/status/today")) {
          return {
            ok: true,
            status: 200,
            json: async () => ({
              target_date: "2026-12-31",
              status: "DRAFTED",
              is_workday: true,
              is_holiday: false,
              holiday_name: null,
              has_submitted_entry: false,
              needs_user_action: true,
            }),
          };
        }
        return {
          ok: false,
          status: 404,
          json: async () => ({ detail: "No active entry" }),
        };
      });
    vi.stubGlobal("fetch", fetchMock);

    render(<App />);

    expect(await screen.findByRole("alert")).toHaveTextContent("Jaringan lokal terputus.");
    await user.click(screen.getByRole("button", { name: "Coba Lagi" }));

    expect(await screen.findByRole("heading", { level: 1, name: /31 Desember 2026/i })).toBeInTheDocument();
  });

  it("switches cleanly between Hari Ini, Kalender Monev, and Pengaturan", async () => {
    const user = userEvent.setup();
    vi.stubGlobal("fetch", mockSetupStatus({ configured: true }));

    render(<App />);
    await screen.findByRole("heading", { level: 1, name: /31 Desember 2026/i });

    const nav = screen.getByRole("navigation", { name: "Navigasi utama" });
    await user.click(within(nav).getByRole("button", { name: "Kalender Monev" }));
    expect(screen.getByRole("heading", { level: 1, name: "Kalender Monev" })).toBeInTheDocument();
    expect(within(nav).getByRole("button", { name: "Kalender Monev" })).toHaveAttribute(
      "aria-current",
      "page",
    );

    await user.click(within(nav).getByRole("button", { name: "Pengaturan" }));
    expect(screen.getByRole("heading", { level: 1, name: "Pengaturan" })).toBeInTheDocument();
    expect(within(nav).getByRole("button", { name: "Pengaturan" })).toHaveAttribute(
      "aria-current",
      "page",
    );
  });

  it("toggles Editorial Light/Dark theme and persists to localStorage", async () => {
    const user = userEvent.setup();
    vi.stubGlobal("fetch", mockSetupStatus({ configured: true }));

    render(<App />);
    await screen.findByRole("heading", { level: 1, name: /31 Desember 2026/i });

    const toggleToDark = screen.getByRole("button", { name: "Aktifkan tema gelap" });
    expect(toggleToDark).toHaveAttribute("aria-pressed", "false");

    await user.click(toggleToDark);
    expect(document.documentElement.getAttribute("data-theme")).toBe("dark");
    expect(window.localStorage.getItem(THEME_STORAGE_KEY)).toBe("dark");

    const toggleToLight = screen.getByRole("button", { name: "Aktifkan tema terang" });
    expect(toggleToLight).toHaveAttribute("aria-pressed", "true");

    await user.click(toggleToLight);
    expect(document.documentElement.getAttribute("data-theme")).toBe("light");
    expect(window.localStorage.getItem(THEME_STORAGE_KEY)).toBe("light");
  });

  it("toggles the narrow-viewport navigation drawer and closes it on Escape", async () => {
    const user = userEvent.setup();
    vi.stubGlobal("fetch", mockSetupStatus({ configured: true }));

    render(<App />);
    await screen.findByRole("heading", { level: 1, name: /31 Desember 2026/i });

    const openBtn = screen.getByRole("button", { name: "Buka menu navigasi" });
    expect(openBtn).toHaveAttribute("aria-expanded", "false");

    await user.click(openBtn);
    expect(screen.getByRole("button", { name: "Tutup menu navigasi" })).toHaveAttribute(
      "aria-expanded",
      "true",
    );

    fireEvent.keyDown(window, { key: "Escape" });
    expect(screen.getByRole("button", { name: "Buka menu navigasi" })).toHaveAttribute(
      "aria-expanded",
      "false",
    );
  });

  it("opens and dismisses the accessible About dialog via button, Escape, and outside click", async () => {
    const user = userEvent.setup();
    vi.stubGlobal("fetch", mockSetupStatus({ configured: true }));

    render(<App />);
    await screen.findByRole("heading", { level: 1, name: /31 Desember 2026/i });

    await user.click(screen.getByRole("button", { name: "Tentang" }));

    const dialog = await screen.findByRole("dialog");
    expect(dialog).toBeVisible();
    expect(dialog).toHaveAttribute("closedby", "any");

    const logo = within(dialog).getByAltText("Logo MagangLog Portal");
    expect(logo).toHaveAttribute("width", "48");
    expect(logo).toHaveAttribute("height", "48");
    expect(within(dialog).getByText("v2.0.0")).toBeInTheDocument();
    expect(within(dialog).getByText("Vio Gustian Nur Alamsyah")).toBeInTheDocument();
    expect(within(dialog).getByText("@viogustian")).toBeInTheDocument();
    expect(within(dialog).getByText(".NET 8 WebView2")).toBeInTheDocument();
    expect(within(dialog).getByText("Python FastAPI")).toBeInTheDocument();
    expect(within(dialog).getByRole("link", { name: /Profil GitHub/i })).toHaveAttribute(
      "href",
      GITHUB_PROFILE_URL,
    );
    expect(within(dialog).getByRole("link", { name: /Repositori Proyek/i })).toHaveAttribute(
      "href",
      GITHUB_REPO_URL,
    );
    expect(dialog.textContent).not.toMatch(/\b(MIT|Apache|GPL)\b/i);

    // Close via visible Tutup button
    await user.click(within(dialog).getByRole("button", { name: "Tutup" }));
    await waitFor(() => {
      expect(dialog).not.toHaveAttribute("open");
    });

    // Reopen and close via Escape (cancel event)
    await user.click(screen.getByRole("button", { name: "Tentang" }));
    await waitFor(() => {
      expect(dialog).toHaveAttribute("open");
    });
    fireEvent(dialog, new Event("cancel", { cancelable: true }));
    await waitFor(() => {
      expect(dialog).not.toHaveAttribute("open");
    });

    // Reopen and close via outside backdrop click fallback
    await user.click(screen.getByRole("button", { name: "Tentang" }));
    await waitFor(() => {
      expect(dialog).toHaveAttribute("open");
    });
    vi.spyOn(dialog, "getBoundingClientRect").mockReturnValue({
      top: 100,
      left: 100,
      right: 500,
      bottom: 400,
      width: 400,
      height: 300,
      x: 100,
      y: 100,
      toJSON: () => ({}),
    });
    fireEvent.pointerDown(dialog, { clientX: 10, clientY: 10 });
    fireEvent.pointerUp(dialog, { clientX: 10, clientY: 10 });
    await waitFor(() => {
      expect(dialog).not.toHaveAttribute("open");
    });
  });
});
