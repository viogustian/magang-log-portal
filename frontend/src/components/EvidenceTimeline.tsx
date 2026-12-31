import { useId, useMemo, useState } from "react";
import type { EvidenceItem } from "../lib/api";
import { AlertIcon, RefreshIcon } from "./Icons";

export type EvidenceFilter = "all" | "git" | "app" | "browser" | "note";

interface FilterOption {
  id: EvidenceFilter;
  label: string;
}

const FILTER_OPTIONS: readonly FilterOption[] = [
  { id: "all", label: "Semua" },
  { id: "git", label: "Git" },
  { id: "app", label: "Aplikasi" },
  { id: "browser", label: "Browser" },
  { id: "note", label: "Catatan" },
];

export function normalizeEvidenceSource(rawSource: string): Exclude<EvidenceFilter, "all"> | "other" {
  const normalized = rawSource.trim().toLowerCase();
  if (normalized === "git") {
    return "git";
  }
  if (normalized === "app" || normalized === "app_activity" || normalized === "desktop") {
    return "app";
  }
  if (normalized === "browser" || normalized === "browser_history") {
    return "browser";
  }
  if (normalized === "note" || normalized === "notes" || normalized === "manual") {
    return "note";
  }
  return "other";
}

function getSourceLabel(rawSource: string): string {
  switch (normalizeEvidenceSource(rawSource)) {
    case "git":
      return "Git";
    case "app":
      return "Aplikasi";
    case "browser":
      return "Browser";
    case "note":
      return "Catatan";
    default:
      return rawSource.trim() || "Lainnya";
  }
}

function formatEvidenceTime(ts: string): string {
  const dateOnly = /^\d{4}-\d{2}-\d{2}$/.test(ts.trim());
  if (dateOnly) {
    return "--:--";
  }
  const parsed = new Date(ts);
  if (Number.isNaN(parsed.getTime())) {
    const timeMatch = /(\d{2}:\d{2})/.exec(ts);
    return timeMatch ? timeMatch[1] : "--:--";
  }
  return new Intl.DateTimeFormat("id-ID", {
    hour: "2-digit",
    minute: "2-digit",
    hour12: false,
  })
    .format(parsed)
    .replace(".", ":");
}

export interface EvidenceTimelineProps {
  items: EvidenceItem[];
  loading: boolean;
  errorMessage: string | null;
  onRetry: () => void;
}

export function EvidenceTimeline({
  items,
  loading,
  errorMessage,
  onRetry,
}: EvidenceTimelineProps) {
  const idPrefix = useId();
  const [filter, setFilter] = useState<EvidenceFilter>("all");
  const [expandedIds, setExpandedIds] = useState<Set<string>>(() => new Set());

  const filteredItems = useMemo(() => {
    if (filter === "all") {
      return items;
    }
    return items.filter((item) => normalizeEvidenceSource(item.source) === filter);
  }, [items, filter]);

  const filtersDisabled = loading || Boolean(errorMessage);
  const activeFilterLabel =
    FILTER_OPTIONS.find((option) => option.id === filter)?.label ?? "Semua";

  const toggleExpand = (id: string) => {
    setExpandedIds((prev) => {
      const next = new Set(prev);
      if (next.has(id)) {
        next.delete(id);
      } else {
        next.add(id);
      }
      return next;
    });
  };

  return (
    <section
      aria-labelledby={`${idPrefix}-heading`}
      className="rounded-[var(--radius-sheet)] border border-[var(--border)] bg-[var(--bg-surface)] p-5 shadow-[var(--shadow-sheet)] min-w-0"
    >
      <div className="flex flex-wrap items-baseline justify-between gap-2">
        <h2
          id={`${idPrefix}-heading`}
          className="font-editorial text-xl font-medium text-[var(--ink-primary)]"
        >
          Linimasa Bukti Hari Ini
        </h2>
        {!loading && !errorMessage && (
          <span className="font-mono-tabular text-xs font-medium text-[var(--ink-muted)]">
            {filteredItems.length} item
          </span>
        )}
      </div>

      <div
        role="group"
        aria-label="Filter sumber bukti"
        className="mt-3 flex flex-wrap gap-1.5 border-b border-[var(--border)] pb-3.5"
      >
        {FILTER_OPTIONS.map((option) => {
          const isActive = filter === option.id;
          return (
            <button
              key={option.id}
              type="button"
              disabled={filtersDisabled}
              aria-pressed={isActive}
              onClick={() => setFilter(option.id)}
              className={[
                "inline-flex min-h-[34px] items-center rounded-[var(--radius-chip)] border px-2.5 text-xs font-medium whitespace-nowrap disabled:opacity-55",
                isActive
                  ? "border-[var(--navy)] bg-[var(--navy-soft)] text-[var(--navy)]"
                  : "border-[var(--border)] bg-[var(--bg-canvas)] text-[var(--ink-secondary)] hover:border-[var(--border-strong)] hover:text-[var(--ink-primary)]",
              ].join(" ")}
            >
              {option.label}
            </button>
          );
        })}
      </div>

      <div className="mt-4">
        {loading && (
          <div
            role="status"
            className="rounded-[var(--radius-control)] bg-[var(--status-info-bg)] px-4 py-3 text-sm font-medium text-[var(--status-info-ink)]"
          >
            Memuat linimasa bukti...
          </div>
        )}

        {!loading && errorMessage && (
          <div
            role="alert"
            className="space-y-3 rounded-[var(--radius-control)] bg-[var(--status-danger-bg)] px-4 py-3.5 text-sm text-[var(--status-danger-ink)]"
          >
            <div className="flex items-start gap-2.5">
              <span className="mt-0.5 shrink-0">
                <AlertIcon size={16} />
              </span>
              <span className="leading-relaxed break-words">{errorMessage}</span>
            </div>
            <button
              type="button"
              onClick={onRetry}
              className="inline-flex min-h-[34px] items-center gap-1.5 rounded-[var(--radius-chip)] border border-[var(--status-danger-ink)] px-3 text-xs font-semibold text-[var(--status-danger-ink)] hover:opacity-85"
            >
              <RefreshIcon size={14} />
              <span>Coba Lagi</span>
            </button>
          </div>
        )}

        {!loading && !errorMessage && items.length === 0 && (
          <div className="rounded-[var(--radius-control)] bg-[var(--bg-subtle)] px-4 py-6 text-center text-sm text-[var(--ink-secondary)]">
            Belum ada bukti aktivitas terekam hari ini.
          </div>
        )}

        {!loading && !errorMessage && items.length > 0 && filteredItems.length === 0 && (
          <div className="rounded-[var(--radius-control)] bg-[var(--bg-subtle)] px-4 py-6 text-center text-sm text-[var(--ink-secondary)]">
            Tidak ada bukti untuk sumber {activeFilterLabel}.
          </div>
        )}

        {!loading && !errorMessage && filteredItems.length > 0 && (
          <ol className="relative space-y-4 border-l border-[var(--border)] pl-4 ml-1.5">
            {filteredItems.map((item) => {
              const hasDetail = item.detail.trim().length > 0;
              const isExpanded = expandedIds.has(item.id);
              const detailId = `${idPrefix}-detail-${item.id}`;
              const isStrong = item.strength === "strong";

              return (
                <li key={item.id} className="relative min-w-0">
                  <span
                    aria-hidden="true"
                    className={`absolute -left-[21px] top-1.5 h-2.5 w-2.5 rounded-full border-2 border-[var(--bg-surface)] ${
                      isStrong ? "bg-[var(--status-success-ink)]" : "bg-[var(--status-warn-ink)]"
                    }`}
                  />

                  <div className="space-y-1.5 min-w-0">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="font-mono-tabular text-xs font-medium text-[var(--ink-muted)]">
                        {formatEvidenceTime(item.ts)}
                      </span>
                      <span className="inline-flex items-center rounded-[var(--radius-chip)] bg-[var(--bg-subtle)] px-2 py-0.5 text-[11px] font-semibold text-[var(--ink-secondary)]">
                        {getSourceLabel(item.source)}
                      </span>
                      <span
                        className={`inline-flex items-center rounded-[var(--radius-pill)] px-2 py-0.5 text-[11px] font-semibold ${
                          isStrong
                            ? "bg-[var(--status-success-bg)] text-[var(--status-success-ink)]"
                            : "bg-[var(--status-warn-bg)] text-[var(--status-warn-ink)]"
                        }`}
                      >
                        {isStrong ? "Kuat" : "Tambahan"}
                      </span>
                    </div>

                    <p className="text-sm font-medium leading-snug text-[var(--ink-primary)] break-words">
                      {item.title}
                    </p>

                    {hasDetail && (
                      <div className="space-y-2">
                        <button
                          type="button"
                          aria-expanded={isExpanded}
                          aria-controls={detailId}
                          onClick={() => toggleExpand(item.id)}
                          className="inline-flex min-h-[28px] items-center rounded-[var(--radius-chip)] text-xs font-medium text-[var(--navy)] hover:underline"
                        >
                          {isExpanded ? "Sembunyikan detail" : "Lihat detail"}
                        </button>
                        {isExpanded && (
                          <div
                            id={detailId}
                            className="rounded-[var(--radius-control)] border border-[var(--border)] bg-[var(--bg-subtle)] px-3 py-2.5 text-xs leading-relaxed text-[var(--ink-secondary)] whitespace-pre-wrap break-words"
                          >
                            {item.detail}
                          </div>
                        )}
                      </div>
                    )}
                  </div>
                </li>
              );
            })}
          </ol>
        )}
      </div>
    </section>
  );
}
