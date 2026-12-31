import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { EvidenceTimeline } from "../src/components/EvidenceTimeline";
import { HariIniView } from "../src/components/HariIniView";
import type { EvidenceItem } from "../src/lib/api";

const SAMPLE_ITEMS: EvidenceItem[] = [
  {
    id: "ev-1",
    source: "git",
    kind: "commit",
    ts: "2026-12-31T02:15:00Z",
    title: "feat: refactor validation engine so long commit titles stay completely readable without truncation",
    detail: "Changed files: src/magang_log/validator/engine.py (+42 -12)",
    strength: "strong",
  },
  {
    id: "ev-2",
    source: "app",
    kind: "recent_file",
    ts: "2026-12-31T03:30:00Z",
    title: "Membuka rancangan laporan mingguan magang.docx",
    detail: "Aplikasi: Microsoft Word",
    strength: "weak",
  },
  {
    id: "ev-3",
    source: "browser",
    kind: "visit",
    ts: "2026-12-31T04:05:00Z",
    title: "Dokumentasi resmi FastAPI static files",
    detail: "",
    strength: "weak",
  },
];

function jsonResponse(body: unknown, status = 200) {
  return {
    ok: status >= 200 && status < 300,
    status,
    json: async () => body,
  };
}

afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe("EvidenceTimeline component", () => {
  it("shows explicit loading state and disables filter controls", () => {
    render(
      <EvidenceTimeline
        items={[]}
        loading={true}
        errorMessage={null}
        onRetry={vi.fn()}
      />,
    );

    expect(screen.getByRole("status")).toHaveTextContent("Memuat linimasa bukti...");
    const filterGroup = screen.getByRole("group", { name: "Filter sumber bukti" });
    for (const btn of within(filterGroup).getAllByRole("button")) {
      expect(btn).toBeDisabled();
    }
  });

  it("shows explicit empty state when no evidence items exist", () => {
    render(
      <EvidenceTimeline
        items={[]}
        loading={false}
        errorMessage={null}
        onRetry={vi.fn()}
      />,
    );

    expect(screen.getByText("Belum ada bukti aktivitas terekam hari ini.")).toBeInTheDocument();
  });

  it("shows explicit error state, disables filters, and triggers retry", async () => {
    const user = userEvent.setup();
    const onRetry = vi.fn();

    render(
      <EvidenceTimeline
        items={[]}
        loading={false}
        errorMessage="Gagal membaca bukti lokal."
        onRetry={onRetry}
      />,
    );

    expect(screen.getByRole("alert")).toHaveTextContent("Gagal membaca bukti lokal.");
    const filterGroup = screen.getByRole("group", { name: "Filter sumber bukti" });
    for (const btn of within(filterGroup).getAllByRole("button")) {
      expect(btn).toBeDisabled();
    }

    await user.click(screen.getByRole("button", { name: "Coba Lagi" }));
    expect(onRetry).toHaveBeenCalledTimes(1);
  });

  it("renders full titles, Indonesian source badges, strength pills, and filters cleanly", async () => {
    const user = userEvent.setup();
    render(
      <EvidenceTimeline
        items={SAMPLE_ITEMS}
        loading={false}
        errorMessage={null}
        onRetry={vi.fn()}
      />,
    );

    expect(
      screen.getByText(
        "feat: refactor validation engine so long commit titles stay completely readable without truncation",
      ),
    ).toBeInTheDocument();
    expect(screen.getByText("Kuat")).toBeInTheDocument();
    expect(screen.getAllByText("Tambahan")).toHaveLength(2);
    expect(screen.getByText("3 item")).toBeInTheDocument();

    const filterGroup = screen.getByRole("group", { name: "Filter sumber bukti" });
    await user.click(within(filterGroup).getByRole("button", { name: "Git" }));
    expect(screen.getByText("1 item")).toBeInTheDocument();
    expect(
      screen.queryByText("Membuka rancangan laporan mingguan magang.docx"),
    ).not.toBeInTheDocument();

    await user.click(within(filterGroup).getByRole("button", { name: "Catatan" }));
    expect(screen.getByText("Tidak ada bukti untuk sumber Catatan.")).toBeInTheDocument();

    await user.click(within(filterGroup).getByRole("button", { name: "Semua" }));
    expect(screen.getByText("3 item")).toBeInTheDocument();
  });

  it("toggles detail disclosure via keyboard-accessible aria-expanded button", async () => {
    const user = userEvent.setup();
    render(
      <EvidenceTimeline
        items={SAMPLE_ITEMS}
        loading={false}
        errorMessage={null}
        onRetry={vi.fn()}
      />,
    );

    const expandButtons = screen.getAllByRole("button", { name: "Lihat detail" });
    // Only the two items with non-empty detail render a disclosure button.
    expect(expandButtons).toHaveLength(2);
    expect(expandButtons[0]).toHaveAttribute("aria-expanded", "false");

    await user.click(expandButtons[0]);
    expect(
      screen.getByText("Changed files: src/magang_log/validator/engine.py (+42 -12)"),
    ).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Sembunyikan detail" })).toHaveAttribute(
      "aria-expanded",
      "true",
    );

    await user.click(screen.getByRole("button", { name: "Sembunyikan detail" }));
    expect(
      screen.queryByText("Changed files: src/magang_log/validator/engine.py (+42 -12)"),
    ).not.toBeInTheDocument();
  });

  it("loads evidence from /api/evidence/today inside HariIniView and recovers independently on retry", async () => {
    const user = userEvent.setup();
    let failEvidence = true;

    vi.stubGlobal(
      "fetch",
      vi.fn(async (input: RequestInfo | URL) => {
        const url = typeof input === "string" ? input : input.toString();
        if (url.startsWith("/api/status/today")) {
          return jsonResponse({
            target_date: "2026-12-31",
            status: "DRAFTED",
            is_workday: true,
            is_holiday: false,
            holiday_name: null,
            has_submitted_entry: false,
            needs_user_action: true,
          });
        }
        if (url.startsWith("/api/evidence/today")) {
          if (failEvidence) {
            return jsonResponse({ detail: "Kolektor bukti sibuk." }, 503);
          }
          return jsonResponse({ items: SAMPLE_ITEMS });
        }
        return jsonResponse({ detail: "Not found" }, 404);
      }),
    );

    render(<HariIniView />);
    expect(await screen.findByRole("alert")).toHaveTextContent("Kolektor bukti sibuk.");
    expect(
      screen.getByRole("heading", { level: 2, name: "Lembar Draf Harian" }),
    ).toBeInTheDocument();

    failEvidence = false;
    await user.click(screen.getByRole("button", { name: "Coba Lagi" }));

    expect(
      await screen.findByText("Dokumentasi resmi FastAPI static files"),
    ).toBeInTheDocument();
  });
});
