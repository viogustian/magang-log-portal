"""Unit tests untuk perintah CLI `magang-portal run`."""

from __future__ import annotations

import json
from pathlib import Path

import pytest

from magang_log.cli import main
from magang_log.store import LedgerStore


def test_cli_run_weekend_libur(tmp_path: Path, capsys: pytest.CaptureFixture[str]) -> None:
    db_path = tmp_path / "test_run.db"
    # 2026-10-25 adalah hari Minggu
    exit_code = main(["run", "--date", "2026-10-25", "--db", str(db_path)])
    assert exit_code == 0

    captured = capsys.readouterr()
    payload = json.loads(captured.out)
    assert payload["state"] == "LIBUR"
    assert payload["status"] == "LIBUR"
    assert payload["exit_code"] == 0


def test_cli_run_perlu_review_when_non_interactive(
    tmp_path: Path, capsys: pytest.CaptureFixture[str]
) -> None:
    db_path = tmp_path / "test_run.db"
    store = LedgerStore(db_path=db_path)

    # Simpan catatan atau bukti kuat agar lolos tahap collect
    from magang_log.models import EvidenceItem

    store.save_evidence(
        [
            EvidenceItem(
                id="e1",
                work_date=tmp_path.name and __import__("datetime").date(2026, 10, 27),
                source="git",
                kind="commit",
                ts="2026-10-27T10:00:00",
                title="feat: test commit",
                strength="strong",
            )
        ]
    )

    # 2026-10-27 adalah hari Selasa (hari kerja)
    # Tanpa --auto-approve dan non-interaktif, harus berhenti di PERLU_REVIEW dengan exit code 10
    exit_code = main(["run", "--date", "2026-10-27", "--db", str(db_path), "--dry-run"])
    assert exit_code == 10

    captured = capsys.readouterr()
    payload = json.loads(captured.out)
    assert payload["state"] == "PERLU_REVIEW"
    assert payload["status"] == "PERLU_REVIEW"
    assert payload["exit_code"] == 10


def test_cli_run_dry_run_with_auto_approve(
    tmp_path: Path, capsys: pytest.CaptureFixture[str]
) -> None:
    db_path = tmp_path / "test_run.db"
    store = LedgerStore(db_path=db_path)

    from magang_log.models import EvidenceItem

    target = __import__("datetime").date(2026, 10, 27)
    store.save_evidence(
        [
            EvidenceItem(
                id="e1",
                work_date=target,
                source="git",
                kind="commit",
                ts="2026-10-27T10:00:00",
                title="feat: test commit",
                strength="strong",
            )
        ]
    )

    exit_code = main(
        ["run", "--date", "2026-10-27", "--db", str(db_path), "--dry-run", "--auto-approve"]
    )
    assert exit_code == 0

    captured = capsys.readouterr()
    payload = json.loads(captured.out)
    assert payload["state"] == "DRYRUN"
    assert payload["status"] == "DRYRUN"
    assert payload["exit_code"] == 0


def test_build_agy_drafter_stage_uses_llm_settings_without_gemini_key(
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    from magang_log.cli import _build_agy_drafter_stage
    from magang_log.drafter import AgyCliModelClient
    from magang_log.settings import AppConfig, LLMSettings

    monkeypatch.delenv("GEMINI_API_KEY", raising=False)

    cfg_auto = AppConfig(llm=LLMSettings(provider="agy", model="", timeout_seconds=150))
    stage_auto = _build_agy_drafter_stage(cfg_auto)
    assert isinstance(stage_auto.drafter.model_client, AgyCliModelClient)
    assert stage_auto.drafter.model_client.model == ""
    assert stage_auto.drafter.model_client.timeout_seconds == 150
    assert stage_auto.drafter.model_name == "agy-default"

    cfg_named = AppConfig(
        llm=LLMSettings(provider="agy", model="gemini-4-neon-high", timeout_seconds=90)
    )
    stage_named = _build_agy_drafter_stage(cfg_named)
    assert stage_named.drafter.model_client.model == "gemini-4-neon-high"
    assert stage_named.drafter.model_client.timeout_seconds == 90
    assert stage_named.drafter.model_name == "gemini-4-neon-high"
