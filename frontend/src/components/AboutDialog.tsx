import { useEffect, useId, useRef, type MouseEvent } from "react";
import { isWebViewBridgeAvailable, openExternalUrl } from "../lib/bridge";
import { CloseIcon, ExternalLinkIcon } from "./Icons";

export const APP_VERSION = "v2.0.0";
export const CREATOR_NAME = "Vio Gustian Nur Alamsyah";
export const CREATOR_HANDLE = "@viogustian";
export const GITHUB_PROFILE_URL = "https://github.com/viogustian";
export const GITHUB_REPO_URL = "https://github.com/viogustian/magang-log-portal";

const VERIFIED_STACK = [
  ".NET 8 WebView2",
  "Python FastAPI",
  "Antigravity CLI (agy)",
  "Playwright Chromium",
  "SQLite",
] as const;

export interface AboutDialogProps {
  open: boolean;
  onClose: () => void;
}

function isOutsideDialogBounds(event: PointerEvent, dialog: HTMLDialogElement): boolean {
  const rect = dialog.getBoundingClientRect();
  return (
    event.clientX < rect.left ||
    event.clientX > rect.right ||
    event.clientY < rect.top ||
    event.clientY > rect.bottom
  );
}

export function AboutDialog({ open, onClose }: AboutDialogProps) {
  const dialogRef = useRef<HTMLDialogElement | null>(null);
  const titleId = useId();

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) {
      return;
    }

    if (open) {
      if (!dialog.open) {
        if (typeof dialog.showModal === "function") {
          dialog.showModal();
        } else {
          dialog.setAttribute("open", "");
        }
      }
    } else if (dialog.open) {
      if (typeof dialog.close === "function") {
        dialog.close();
      } else {
        dialog.removeAttribute("open");
      }
    }
  }, [open]);

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) {
      return;
    }

    const handleClose = () => {
      dialog.returnValue = "";
      onClose();
    };

    const handleCancel = (event: Event) => {
      if (!open) {
        return;
      }
      event.preventDefault();
      if (typeof dialog.close === "function") {
        dialog.close();
      } else {
        onClose();
      }
    };

    dialog.addEventListener("close", handleClose);
    dialog.addEventListener("cancel", handleCancel);

    // Fallback for browsers without native <dialog closedby="any"> support.
    let cleanupLightDismiss: (() => void) | undefined;
    const supportsClosedBy =
      typeof HTMLDialogElement !== "undefined" && "closedBy" in HTMLDialogElement.prototype;

    if (!supportsClosedBy) {
      let pressedOutside = false;
      const onPointerDown = (event: PointerEvent) => {
        pressedOutside = isOutsideDialogBounds(event, dialog);
      };
      const onPointerUp = (event: PointerEvent) => {
        if (pressedOutside && isOutsideDialogBounds(event, dialog) && dialog.open) {
          if (typeof dialog.close === "function") {
            dialog.close();
          } else {
            dialog.removeAttribute("open");
            onClose();
          }
        }
        pressedOutside = false;
      };
      dialog.addEventListener("pointerdown", onPointerDown);
      dialog.addEventListener("pointerup", onPointerUp);
      cleanupLightDismiss = () => {
        dialog.removeEventListener("pointerdown", onPointerDown);
        dialog.removeEventListener("pointerup", onPointerUp);
      };
    }

    return () => {
      dialog.removeEventListener("close", handleClose);
      dialog.removeEventListener("cancel", handleCancel);
      cleanupLightDismiss?.();
    };
  }, [onClose, open]);

  const handleExternalClick = (url: string) => (event: MouseEvent<HTMLAnchorElement>) => {
    if (isWebViewBridgeAvailable()) {
      event.preventDefault();
      void openExternalUrl(url);
    }
  };

  return (
    <dialog
      ref={dialogRef}
      {...({ closedby: "any" } as Record<string, string>)}
      aria-labelledby={titleId}
      className="w-full"
    >
      <div className="flex items-start justify-between gap-4 border-b border-[var(--border)] px-6 py-5">
        <div className="flex items-center gap-3.5 min-w-0">
          <img
            src="/icon.png"
            alt="Logo MagangLog Portal"
            width={48}
            height={48}
            className="rounded-[10px] shrink-0"
          />
          <div className="min-w-0">
            <h1
              id={titleId}
              className="font-editorial text-2xl font-medium leading-tight text-[var(--ink-primary)]"
            >
              MagangLog Portal
            </h1>
            <p className="font-mono-tabular mt-1 inline-flex rounded-[var(--radius-pill)] bg-[var(--status-info-bg)] px-2.5 py-0.5 text-xs font-semibold text-[var(--status-info-ink)]">
              {APP_VERSION}
            </p>
          </div>
        </div>

        <button
          type="button"
          onClick={() => {
            const dialog = dialogRef.current;
            if (dialog && typeof dialog.close === "function" && dialog.open) {
              dialog.close();
            } else {
              onClose();
            }
          }}
          aria-label="Tutup dialog tentang"
          className="inline-flex h-9 w-9 shrink-0 items-center justify-center rounded-[var(--radius-control)] border border-transparent text-[var(--ink-secondary)] hover:border-[var(--border-strong)] hover:bg-[var(--bg-subtle)] hover:text-[var(--ink-primary)]"
        >
          <CloseIcon size={18} />
        </button>
      </div>

      <div className="space-y-5 px-6 py-5 overflow-y-auto">
        <p className="text-sm leading-relaxed text-[var(--ink-secondary)]">
          Aplikasi desktop lokal untuk membantu peserta magang menyusun, meninjau, dan mengirim
          laporan harian ke portal Monev MagangHub Kemnaker dengan bukti aktivitas yang jelas.
        </p>

        <div className="rounded-[var(--radius-control)] bg-[var(--bg-subtle)] p-4">
          <p className="text-xs font-medium text-[var(--ink-muted)]">Pengembang</p>
          <p className="mt-1 text-sm font-semibold text-[var(--ink-primary)]">{CREATOR_NAME}</p>
          <p className="font-mono-tabular text-xs text-[var(--ink-secondary)]">{CREATOR_HANDLE}</p>
        </div>

        <div className="space-y-2">
          <p className="text-xs font-medium text-[var(--ink-muted)]">Komponen Utama</p>
          <ul className="flex flex-wrap gap-2">
            {VERIFIED_STACK.map((item) => (
              <li
                key={item}
                className="font-mono-tabular rounded-[var(--radius-chip)] border border-[var(--border)] bg-[var(--bg-canvas)] px-2.5 py-1 text-xs text-[var(--ink-secondary)]"
              >
                {item}
              </li>
            ))}
          </ul>
        </div>

        <div className="flex flex-wrap gap-2.5 pt-1">
          <a
            href={GITHUB_PROFILE_URL}
            target="_blank"
            rel="noopener noreferrer"
            onClick={handleExternalClick(GITHUB_PROFILE_URL)}
            className="inline-flex min-h-[40px] items-center gap-2 rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-3.5 text-sm font-medium text-[var(--ink-primary)] hover:bg-[var(--navy-soft)] hover:text-[var(--navy)]"
          >
            <span>Profil GitHub</span>
            <ExternalLinkIcon size={15} />
          </a>
          <a
            href={GITHUB_REPO_URL}
            target="_blank"
            rel="noopener noreferrer"
            onClick={handleExternalClick(GITHUB_REPO_URL)}
            className="inline-flex min-h-[40px] items-center gap-2 rounded-[var(--radius-control)] bg-[var(--navy)] px-3.5 text-sm font-medium text-[var(--navy-ink)] hover:bg-[var(--navy-hover)]"
          >
            <span>Repositori Proyek</span>
            <ExternalLinkIcon size={15} />
          </a>
        </div>
      </div>

      <div className="flex justify-end border-t border-[var(--border)] px-6 py-3.5">
        <button
          type="button"
          onClick={() => {
            const dialog = dialogRef.current;
            if (dialog && typeof dialog.close === "function" && dialog.open) {
              dialog.close();
            } else {
              onClose();
            }
          }}
          className="inline-flex min-h-[38px] items-center rounded-[var(--radius-control)] border border-[var(--border-strong)] bg-[var(--bg-surface)] px-4 text-sm font-medium text-[var(--ink-primary)] hover:bg-[var(--bg-subtle)]"
        >
          Tutup
        </button>
      </div>
    </dialog>
  );
}
