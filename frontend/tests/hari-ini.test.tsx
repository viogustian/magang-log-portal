import { act, fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { HariIniView } from "../src/components/HariIniView";
import { DEFAULT_PORTAL_URL } from "../src/lib/api";
import { POLL_INTERVAL_MS } from "../src/lib/today";

const VALID_TEXT =
  "Mengerjakan integrasi endpoint status lokal serta menyusun pengujian otomatis antarmuka agar siap diverifikasi oleh tim pengembang.";

function jsonResponse(body: unknown, status = 200) {
  return {
    ok: status >= 200 && status < 300,
    status,
    json: async () => body,
  };
}

function makeStatusPayload(overrides?: Record<string, unknown>) {
  return {
    target_date: "2026-12-31",
    status: "DRAFTED",
    is_workday: true,
    is_holiday: false,
    holiday_name: null,
    has_submitted_entry: false,
    needs_user_action: true,
    ...overrides,
  };
}

function makeEntryPayload(overrides?: Record<string, unknown>) {
  return {
    entry_id: "entry-1",
    work_date: "2026-12-31",
    kehadiran: "Hadir",
    aktivitas: VALID_TEXT,
    pembelajaran: VALID_TEXT,
    kendala: VALID_TEXT,
    status: "DRAFTED",
    evidence_refs: {},
    validation_passed: true,
    validation_errors: [],
    ...overrides,
  };
}

afterEach(() => {
  vi.useRealTimers();
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe("HariIniView status header, polling, and DraftEditorSheet", () => {
  it("shows loading state, then Indonesian date, human status pill, and intact actions", async () => {
    let resolveStatus!: (val: unknown) => void;
    const statusPromise = new Promise((res) => {
      resolveStatus = res;
    });

    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = typeof input === "string" ? input : input.toString();
      if (url.startsWith("/api/status/today")) {
        return statusPromise;
      }
      if (url.startsWith("/api/evidence/today")) {
        return jsonResponse({ items: [] });
      }
      return jsonResponse({ detail: "Not found" }, 404);
    });
    vi.stubGlobal("fetch", fetchMock);

    render(<HariIniView />);
    expect(screen.getByText("Memeriksa...")).toBeInTheDocument();

    resolveStatus(jsonResponse(makeStatusPayload({ status: "PERLU_INPUT" })));

    expect(
      await screen.findByRole("heading", { level: 1, name: /31 Desember 2026/i }),
    ).toBeInTheDocument();
    expect(screen.getByText("Perlu Catatan")).toBeInTheDocument();
    expect(screen.queryByText("PERLU_INPUT")).not.toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Perbarui Bukti & Draf" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: /Buka Portal Monev/i })).toHaveAttribute(
      "href",
      DEFAULT_PORTAL_URL,
    );
  });

  it("shows offline banner, disables draft actions, keeps portal link enabled, and recovers on retry", async () => {
    const user = userEvent.setup();
    let shouldFail = true;

    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = typeof input === "string" ? input : input.toString();
      if (shouldFail) {
        throw new Error("Koneksi ke server lokal gagal.");
      }
      if (url.startsWith("/api/status/today")) {
        return jsonResponse(makeStatusPayload({ status: "DRAFTED" }));
      }
      if (url.startsWith("/api/evidence/today")) {
        return jsonResponse({ items: [] });
      }
      return jsonResponse(makeEntryPayload());
    });
    vi.stubGlobal("fetch", fetchMock);

    render(<HariIniView />);

    expect(await screen.findAllByRole("alert")).not.toHaveLength(0);
    expect(screen.getByText("Server Offline")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Perbarui Bukti & Draf" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Simpan Draf" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Setujui & Kirim ke Portal" })).toBeDisabled();
    expect(screen.getByRole("link", { name: /Buka Portal Monev/i })).toHaveAttribute(
      "href",
      DEFAULT_PORTAL_URL,
    );

    shouldFail = false;
    await user.click(screen.getAllByRole("button", { name: "Coba Lagi" })[0]);

    expect(await screen.findByText("Siap Ditinjau")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Setujui & Kirim ke Portal" })).toBeEnabled();
  });

  it("polls status every 60 seconds and clears interval cleanly on unmount", async () => {
    vi.useFakeTimers();
    let statusCalls = 0;

    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = typeof input === "string" ? input : input.toString();
      if (url.startsWith("/api/status/today")) {
        statusCalls += 1;
        return jsonResponse(makeStatusPayload());
      }
      return jsonResponse(makeEntryPayload());
    });
    vi.stubGlobal("fetch", fetchMock);

    const { unmount } = render(<HariIniView />);
    await act(async () => {
      await Promise.resolve();
      await Promise.resolve();
    });
    expect(statusCalls).toBe(1);

    await act(async () => {
      vi.advanceTimersByTime(POLL_INTERVAL_MS);
      await Promise.resolve();
    });
    expect(statusCalls).toBe(2);

    unmount();
    await act(async () => {
      vi.advanceTimersByTime(POLL_INTERVAL_MS * 2);
      await Promise.resolve();
    });
    expect(statusCalls).toBe(2);
  });

  it("enforces 100-to-5000 trimmed character thresholds on all three fields", async () => {
    const user = userEvent.setup();
    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = typeof input === "string" ? input : input.toString();
      if (url.startsWith("/api/status/today")) {
        return jsonResponse(makeStatusPayload());
      }
      return jsonResponse({ detail: "No entry" }, 404);
    });
    vi.stubGlobal("fetch", fetchMock);

    render(<HariIniView />);
    await screen.findByRole("status");

    const submitBtn = screen.getByRole("button", { name: "Setujui & Kirim ke Portal" });
    expect(submitBtn).toBeDisabled();

    const aktivitas = screen.getByLabelText("Aktivitas Utama");
    const pembelajaran = screen.getByLabelText("Pembelajaran");
    const kendala = screen.getByLabelText("Kendala & Solusi");

    fireEvent.change(aktivitas, { target: { value: "Terlalu singkat." } });
    expect(submitBtn).toBeDisabled();
    expect(screen.getByText("16 / 5000 karakter")).toBeInTheDocument();

    fireEvent.change(aktivitas, { target: { value: `   ${"a".repeat(99)}   ` } });
    fireEvent.change(pembelajaran, { target: { value: VALID_TEXT } });
    fireEvent.change(kendala, { target: { value: VALID_TEXT } });
    expect(submitBtn).toBeDisabled();

    fireEvent.change(aktivitas, { target: { value: "a".repeat(100) } });
    expect(submitBtn).toBeEnabled();

    fireEvent.change(aktivitas, { target: { value: "a".repeat(5001) } });
    expect(submitBtn).toBeDisabled();
    expect(screen.getByText("5001 / 5000 karakter")).toBeInTheDocument();
    void user;
  });

  it("saves edits and surfaces agy failure verbatim on Buat Ulang Draf", async () => {
    const user = userEvent.setup();
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = typeof input === "string" ? input : input.toString();
      if (url.startsWith("/api/status/today")) {
        return jsonResponse(makeStatusPayload());
      }
      if (url.startsWith("/api/entry/today")) {
        return jsonResponse(makeEntryPayload());
      }
      if (url.startsWith("/api/entry/edit") && init?.method === "POST") {
        return jsonResponse({
          success: true,
          updated_entry: makeEntryPayload(),
          validation_passed: true,
          validation_errors: [],
        });
      }
      if (url.startsWith("/api/entry/draft") && init?.method === "POST") {
        return jsonResponse(
          { detail: "Antigravity CLI (agy) belum login. Jalankan agy login terlebih dahulu." },
          503,
        );
      }
      if (url.startsWith("/api/evidence/today")) {
        return jsonResponse({ items: [] });
      }
      return jsonResponse({ detail: "Not found" }, 404);
    });
    vi.stubGlobal("fetch", fetchMock);

    render(<HariIniView />);
    await waitFor(() => {
      expect(screen.getByRole("button", { name: "Simpan Draf" })).toBeEnabled();
    });

    await user.click(screen.getByRole("button", { name: "Simpan Draf" }));
    expect(await screen.findByText(/Draf tersimpan dan siap dikirim/i)).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Buat Ulang Draf" }));
    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Antigravity CLI (agy) belum login. Jalankan agy login terlebih dahulu.",
    );
  });

  it("runs edit -> approve -> refresh flow with 3-step progress readout", async () => {
    const user = userEvent.setup();
    let submitted = false;
    const callOrder: string[] = [];

    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = typeof input === "string" ? input : input.toString();
      callOrder.push(`${init?.method ?? "GET"} ${url}`);

      if (url.startsWith("/api/status/today")) {
        return jsonResponse(
          makeStatusPayload({ status: submitted ? "SUDAH_TERKIRIM" : "DRAFTED" }),
        );
      }
      if (url.startsWith("/api/entry/today")) {
        return jsonResponse(makeEntryPayload());
      }
      if (url.startsWith("/api/entry/edit")) {
        return jsonResponse({
          success: true,
          updated_entry: makeEntryPayload(),
          validation_passed: true,
          validation_errors: [],
        });
      }
      if (url.startsWith("/api/entry/approve")) {
        submitted = true;
        return jsonResponse({
          success: true,
          final_status: "SUDAH_TERKIRIM",
          error_message: null,
        });
      }
      return jsonResponse({ detail: "Not found" }, 404);
    });
    vi.stubGlobal("fetch", fetchMock);

    render(<HariIniView />);
    const approveBtn = await screen.findByRole("button", { name: "Setujui & Kirim ke Portal" });
    await waitFor(() => expect(approveBtn).toBeEnabled());
    expect(approveBtn.className).toContain("bg-[var(--teal)]");

    await user.click(approveBtn);

    expect(await screen.findByText("Mengisi formulir")).toBeInTheDocument();
    expect(screen.getByText("Mengirim ke portal")).toBeInTheDocument();
    expect(screen.getByText("Verifikasi halaman")).toBeInTheDocument();
    expect(await screen.findByText(/berhasil dikirim ke portal Monev/i)).toBeInTheDocument();
    expect(screen.getByText("Terkirim")).toBeInTheDocument();

    const approveIdx = callOrder.indexOf("POST /api/entry/approve");
    const editIdx = callOrder.indexOf("POST /api/entry/edit");
    expect(editIdx).toBeGreaterThan(-1);
    expect(approveIdx).toBeGreaterThan(editIdx);
  });
});
