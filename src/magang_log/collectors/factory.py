"""Fungsi helper untuk instansiasi kolektor dan sanitasi privasi bukti harian."""

from __future__ import annotations

import logging
from datetime import date, datetime
from pathlib import Path

from ..models import EvidenceItem
from ..settings import AppConfig, find_repo_root
from ..store import LedgerStore
from .app import AppActivityCollector
from .base import Collector, Evidence, run_collectors
from .browser import BrowserHistoryCollector
from .git import GitCollector
from .notes import NotesCollector
from .privacy import PrivacyConfig, sanitize_evidence

logger = logging.getLogger(__name__)


def create_collectors(config: AppConfig, store: LedgerStore) -> list[Collector]:
    """Menginisialisasi kolektor yang aktif sesuai konfigurasi aplikasi."""
    collectors: list[Collector] = []

    # 1. Git Collector
    if config.sources.git.enabled:
        repos = config.sources.git.get_repositories()
        collectors.append(
            GitCollector(
                repos=repos,
                author_email=config.sources.git.author_email,
                include_diff=config.sources.git.include_diff,
            )
        )

    # 2. Notes Collector
    if config.sources.notes.enabled:
        collectors.append(NotesCollector(store=store))

    # 3. Browser History Collector
    browser_cfg = config.sources.get_browser()
    if browser_cfg.enabled:
        history_files = (
            [Path(f) for f in browser_cfg.history_files] if browser_cfg.history_files else None
        )
        collectors.append(
            BrowserHistoryCollector(
                history_files=history_files,
                allowlist=browser_cfg.get_allowlist(),
            )
        )

    # 4. AppActivity Collector (Desktop Applications)
    if hasattr(config.sources, "app") and config.sources.app.enabled:
        work_profile = config.sources.app.work_profile or getattr(config, "work_profile", None)
        if work_profile is not None:
            collectors.append(
                AppActivityCollector(
                    work_profile=work_profile,
                    recent_dir=config.sources.app.get_recent_dir(),
                )
            )

    return collectors


def collect_and_sanitize_evidence(
    target_date: date,
    config: AppConfig,
    store: LedgerStore,
) -> list[Evidence]:
    """Mengumpulkan bukti dari seluruh kolektor aktif dan menyaringnya melalui PrivacyFilter."""
    collectors = create_collectors(config, store)
    raw_evidence = run_collectors(collectors, target_date)

    # Susun repo_roots untuk konversi path Windows/Unix
    repo_roots = [find_repo_root()]
    for r in config.sources.git.get_repositories():
        try:
            repo_roots.append(Path(r))
        except (ValueError, TypeError):
            pass

    privacy_cfg = PrivacyConfig(repo_roots=repo_roots)
    return sanitize_evidence(raw_evidence, rules=privacy_cfg)


def _ts_sort_key(item: EvidenceItem) -> str:
    ts = item.ts
    if isinstance(ts, (datetime, date)):
        return ts.isoformat()
    return str(ts or "")


def collect_and_persist_evidence(
    target_date: date,
    config: AppConfig,
    store: LedgerStore,
    *,
    persist: bool = True,
) -> list[EvidenceItem]:
    """Collect, sanitize, optionally persist, and merge daily evidence items for ``target_date``."""
    try:
        sanitized = collect_and_sanitize_evidence(target_date, config, store)
    except Exception as exc:  # noqa: BLE001
        logger.warning("Gagal mengumpulkan bukti aktivitas untuk %s: %s", target_date, exc)
        sanitized = []

    fresh_items = [
        EvidenceItem(
            id=e.id,
            work_date=target_date,
            source=e.source,
            kind=e.kind,
            ts=e.ts,
            title=e.title,
            detail=e.detail,
            strength=e.strength,
        )
        for e in sanitized
    ]

    if persist and fresh_items:
        store.save_evidence(fresh_items)

    stored_items = store.get_evidence_for_date(target_date)
    merged_by_id: dict[str, EvidenceItem] = {item.id: item for item in stored_items}
    for item in fresh_items:
        merged_by_id[item.id] = item

    return sorted(merged_by_id.values(), key=_ts_sort_key)
