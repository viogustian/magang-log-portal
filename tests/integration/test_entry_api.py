"""Integration tests for LocalDashboard entry editing, drafting, and approval API."""

from __future__ import annotations

import json
from datetime import date
from pathlib import Path
from unittest.mock import MagicMock, patch

import pytest
from fastapi.testclient import TestClient

from magang_log.drafter.models import LogEntryDraft
from magang_log.models import EntryRecord
from magang_log.server.app import create_app
from magang_log.store import LedgerStore


@pytest.fixture
def temp_db(tmp_path: Path) -> Path:
    return tmp_path / "test_api_entry.db"


@pytest.fixture
def client(temp_db: Path) -> TestClient:
    app = create_app()
    return TestClient(app)


def test_get_entry_today_not_found(client: TestClient, temp_db: Path) -> None:
    # No entry in DB
    response = client.get(f"/api/entry/today?db={temp_db}")
    assert response.status_code == 404
    data = response.json()
    assert "detail" in data


def test_get_entry_today_success(client: TestClient, temp_db: Path) -> None:
    store = LedgerStore(db_path=temp_db)
    today = date.today()
    draft_data = {
        "kehadiran": "Hadir",
        "aktivitas": (
            "Mengembangkan implementasi modul autentikasi portal magang dengan pengujian unit "
            "komprehensif untuk memastikan kepatuhan standar keamanan instansi pemerintah terkait [ev1]."
        ),
        "pembelajaran": (
            "Memahami arsitektur penanganan sesi login portal berbasis token serta penerapan "
            "isolasi hak akses yang aman pada lingkungan produksi instansi pemerintah [ev1]."
        ),
        "kendala": (
            "Menghadapi inkonsistensi waktu timeout pada gateway autentikasi eksternal dan "
            "menyelesaikannya melalui konfigurasi mekanisme exponential backoff retry [ev1]."
        ),
        "evidence_refs": {"aktivitas": ["ev1"]},
        "prompt_version": "v1",
        "model": "gemini-2.5-flash",
    }
    store.save_entry(
        EntryRecord(
            work_date=today,
            draft_json=json.dumps(draft_data),
            prompt_version="v1",
            model="gemini-2.5-flash",
        )
    )

    response = client.get(f"/api/entry/today?db={temp_db}")
    assert response.status_code == 200
    data = response.json()
    assert data["entry_id"] == f"entry-{today.isoformat()}"
    assert data["work_date"] == today.isoformat()
    assert data["kehadiran"] == "Hadir"
    assert data["validation_passed"] is True
    assert data["validation_errors"] == []


def test_post_entry_edit_success(client: TestClient, temp_db: Path) -> None:
    today = date.today()
    payload = {
        "work_date": today.isoformat(),
        "kehadiran": "Hadir",
        "aktivitas": (
            "Mengembangkan implementasi modul autentikasi portal magang dengan pengujian unit "
            "komprehensif untuk memastikan kepatuhan standar keamanan instansi pemerintah terkait [ev1]."
        ),
        "pembelajaran": (
            "Memahami arsitektur penanganan sesi login portal berbasis token serta penerapan "
            "isolasi hak akses yang aman pada lingkungan produksi instansi pemerintah [ev1]."
        ),
        "kendala": (
            "Menghadapi inkonsistensi waktu timeout pada gateway autentikasi eksternal dan "
            "menyelesaikannya melalui konfigurasi mekanisme exponential backoff retry [ev1]."
        ),
    }

    response = client.post(f"/api/entry/edit?db={temp_db}", json=payload)
    assert response.status_code == 200
    data = response.json()
    assert data["success"] is True
    assert data["validation_passed"] is True
    assert data["updated_entry"]["work_date"] == today.isoformat()


def test_post_entry_edit_validation_failure(client: TestClient, temp_db: Path) -> None:
    today = date.today()
    # Missing required field
    payload = {
        "work_date": today.isoformat(),
        "kehadiran": "Hadir",
        "aktivitas": "",
        "pembelajaran": "pendek",
        "kendala": "pendek",
    }
    response = client.post(f"/api/entry/edit?db={temp_db}", json=payload)
    assert response.status_code == 422


def test_post_entry_draft_success(client: TestClient, temp_db: Path) -> None:
    today = date.today()
    mock_client = MagicMock()
    mock_draft = LogEntryDraft(
        work_date=today,
        kehadiran="Hadir",
        aktivitas=(
            "Mengembangkan implementasi modul autentikasi portal magang dengan pengujian unit "
            "komprehensif untuk memastikan kepatuhan standar keamanan instansi pemerintah terkait [ev1]."
        ),
        pembelajaran=(
            "Memahami arsitektur penanganan sesi login portal berbasis token serta penerapan "
            "isolasi hak akses yang aman pada lingkungan produksi instansi pemerintah [ev1]."
        ),
        kendala=(
            "Menghadapi inkonsistensi waktu timeout pada gateway autentikasi eksternal dan "
            "menyelesaikannya melalui konfigurasi mekanisme exponential backoff retry [ev1]."
        ),
        evidence_refs={"aktivitas": ["ev1"]},
        prompt_version="v1",
        model="gemini-2.5-flash",
    )
    mock_client.generate.return_value = mock_draft

    with patch(
        "magang_log.server.services.entry_service.GeminiModelClient",
        return_value=mock_client,
    ):
        payload = {"work_date": today.isoformat()}
        response = client.post(f"/api/entry/draft?db={temp_db}", json=payload)
        assert response.status_code == 200
        data = response.json()
        assert data["success"] is True
        assert "draft" in data
        assert data["draft"]["work_date"] == today.isoformat()
        assert len(data["draft"]["aktivitas"]) >= 100
        assert data["validation_passed"] is True


def test_post_entry_approve_no_draft(client: TestClient, temp_db: Path) -> None:
    today = date.today()
    payload = {"work_date": today.isoformat()}
    response = client.post(f"/api/entry/approve?db={temp_db}", json=payload)
    assert response.status_code == 200
    data = response.json()
    assert data["success"] is False
    assert "error_message" in data


def test_post_entry_approve_success(client: TestClient, temp_db: Path) -> None:
    store = LedgerStore(db_path=temp_db)
    today = date.today()
    valid_draft = {
        "kehadiran": "Hadir",
        "aktivitas": (
            "Mengembangkan implementasi modul autentikasi portal magang dengan pengujian unit "
            "komprehensif untuk memastikan kepatuhan standar keamanan instansi pemerintah terkait [ev1]."
        ),
        "pembelajaran": (
            "Memahami arsitektur penanganan sesi login portal berbasis token serta penerapan "
            "isolasi hak akses yang aman pada lingkungan produksi instansi pemerintah [ev1]."
        ),
        "kendala": (
            "Menghadapi inkonsistensi waktu timeout pada gateway autentikasi eksternal dan "
            "menyelesaikannya melalui konfigurasi mekanisme exponential backoff retry [ev1]."
        ),
        "evidence_refs": {"aktivitas": ["ev1"]},
        "prompt_version": "v1",
        "model": "gemini-2.5-flash",
    }
    store.save_entry(
        EntryRecord(
            work_date=today,
            draft_json=json.dumps(valid_draft),
            prompt_version="v1",
            model="gemini-2.5-flash",
        )
    )

    payload = {"work_date": today.isoformat()}
    response = client.post(f"/api/entry/approve?db={temp_db}", json=payload)
    assert response.status_code == 200
    data = response.json()
    assert data["success"] is True
    assert data["final_status"] == "BERHASIL"
    assert data["error_message"] is None

    # Check ledger verified
    saved = store.get_entry(today)
    assert saved is not None
    assert saved.portal_status == "SUDAH_TERKIRIM"


def _init_git_repo_with_commit(repo_dir: Path, message: str, commit_dt: str) -> None:
    import os
    import subprocess

    repo_dir.mkdir(parents=True, exist_ok=True)
    env = {
        **os.environ,
        "GIT_AUTHOR_NAME": "Test User",
        "GIT_AUTHOR_EMAIL": "test@example.com",
        "GIT_COMMITTER_NAME": "Test User",
        "GIT_COMMITTER_EMAIL": "test@example.com",
        "GIT_AUTHOR_DATE": commit_dt,
        "GIT_COMMITTER_DATE": commit_dt,
    }
    subprocess.run(["git", "init"], cwd=repo_dir, check=True, capture_output=True)
    (repo_dir / "app.ts").write_text("export const x = 1;\n", encoding="utf-8")
    subprocess.run(["git", "add", "app.ts"], cwd=repo_dir, check=True, capture_output=True)
    subprocess.run(
        ["git", "commit", "-m", message],
        cwd=repo_dir,
        env=env,
        check=True,
        capture_output=True,
    )


def test_post_entry_draft_collects_fresh_git_evidence_when_db_empty(
    client: TestClient,
    temp_db: Path,
    tmp_path: Path,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    from magang_log.settings import (
        AppConfig,
        AppSourceSettings,
        BrowserSourceSettings,
        GitSourceSettings,
        LLMSettings,
        NotesSourceSettings,
        SourcesSettings,
    )

    today = date.today()
    repo_dir = tmp_path / "ams-frontend"
    _init_git_repo_with_commit(
        repo_dir,
        "feat: implement audit report filters and filter chips",
        f"{today.isoformat()}T10:00:00+07:00",
    )

    cfg = AppConfig(
        llm=LLMSettings(model="gemini-3.5-flash"),
        sources=SourcesSettings(
            git=GitSourceSettings(enabled=True, repositories=[str(repo_dir)]),
            notes=NotesSourceSettings(enabled=False),
            browser=BrowserSourceSettings(enabled=False),
            app=AppSourceSettings(enabled=False),
        ),
    )

    monkeypatch.setenv("GEMINI_API_KEY", "AIzaSyTestKey1234567890")
    monkeypatch.setattr("magang_log.server.services.entry_service.load_config", lambda: cfg)
    monkeypatch.setattr("magang_log.server.routers.dashboard.load_config", lambda: cfg)

    captured_payloads: list[str] = []

    class SpyGeminiClient:
        def __init__(self, api_key: str | None = None, model: str = "gemini-3.5-flash", **kwargs):
            self.model = model

        def generate(self, system_prompt: str, user_payload: str, schema):
            captured_payloads.append(user_payload)
            if "feat: implement audit report filters and filter chips" not in user_payload:
                return LogEntryDraft(
                    work_date=today,
                    kehadiran="Hadir",
                    aktivitas=(
                        "Tidak ada data aktivitas yang ditemukan dalam bukti pendukung yang disediakan. "
                        "Silakan berikan bukti aktivitas harian seperti ringkasan tugas atau riwayat komit."
                    ),
                    pembelajaran=(
                        "Tidak ada informasi mengenai pembelajaran teknis atau konsep baru yang ditemukan "
                        "dalam bukti pendukung selama pelaksanaan pekerjaan harian."
                    ),
                    kendala=(
                        "Tidak terdapat catatan kendala teknis atau hambatan pekerjaan dalam bukti yang "
                        "disediakan apabila terdapat hambatan teknis silakan tambahkan."
                    ),
                    evidence_refs={"aktivitas": [], "pembelajaran": [], "kendala": []},
                    needs_input=["aktivitas", "kendala", "pembelajaran"],
                    prompt_version="v1",
                    model=self.model,
                )
            ev_items = LedgerStore(db_path=temp_db).get_evidence_for_date(today)
            ev_ids = [ev.id for ev in ev_items]
            return LogEntryDraft(
                work_date=today,
                kehadiran="Hadir",
                aktivitas=(
                    "Mengembangkan implementasi audit report filters dan filter chips pada repositori "
                    "ams-frontend beserta pengujian unit komponen untuk memastikan keandalan filter."
                ),
                pembelajaran=(
                    "Mempelajari pengelolaan state filter dan perancangan komponen filter chips yang "
                    "dapat digunakan ulang lintas halaman pelaporan."
                ),
                kendala=(
                    "Menghadapi sinkronisasi state multi-filter yang berhasil diatasi dengan memisahkan "
                    "state filter chips terstruktur."
                ),
                evidence_refs={"aktivitas": ev_ids, "pembelajaran": ev_ids, "kendala": []},
                needs_input=[],
                prompt_version="v1",
                model=self.model,
            )

    monkeypatch.setattr("magang_log.server.services.entry_service.GeminiModelClient", SpyGeminiClient)

    # Evidence feed shows strong git commits even when SQLite evidence table starts empty
    ev_resp = client.get(f"/api/evidence/today?date={today.isoformat()}&db={temp_db}")
    assert ev_resp.status_code == 200
    assert len(ev_resp.json()["items"]) == 1
    assert ev_resp.json()["items"][0]["strength"] == "strong"

    # Regenerate draft via POST /api/entry/draft MUST include those git commits in <bukti>
    draft_resp = client.post(
        f"/api/entry/draft?db={temp_db}",
        json={"work_date": today.isoformat()},
    )
    assert draft_resp.status_code == 200
    data = draft_resp.json()
    assert captured_payloads, "Expected GeminiModelClient.generate to be called"
    assert "feat: implement audit report filters and filter chips" in captured_payloads[0]
    assert "Tidak ada data aktivitas" not in data["draft"]["aktivitas"]
    assert data["draft"]["evidence_refs"].get("aktivitas")
    assert len(LedgerStore(db_path=temp_db).get_evidence_for_date(today)) == 1


def test_post_entry_draft_recovers_on_503_unavailable_without_fake_fallback(
    client: TestClient,
    temp_db: Path,
    tmp_path: Path,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    from magang_log.settings import (
        AppConfig,
        AppSourceSettings,
        BrowserSourceSettings,
        GitSourceSettings,
        LLMSettings,
        NotesSourceSettings,
        SourcesSettings,
    )

    today = date.today()
    repo_dir = tmp_path / "ams-frontend"
    _init_git_repo_with_commit(
        repo_dir,
        "feat: add excel export for movement report",
        f"{today.isoformat()}T11:00:00+07:00",
    )

    cfg = AppConfig(
        llm=LLMSettings(model="gemini-3.5-flash"),
        sources=SourcesSettings(
            git=GitSourceSettings(enabled=True, repositories=[str(repo_dir)]),
            notes=NotesSourceSettings(enabled=False),
            browser=BrowserSourceSettings(enabled=False),
            app=AppSourceSettings(enabled=False),
        ),
    )

    monkeypatch.setenv("GEMINI_API_KEY", "AIzaSyTestKey1234567890")
    monkeypatch.setattr("magang_log.server.services.entry_service.load_config", lambda: cfg)

    attempted_models: list[str] = []
    save_cfg_calls: list[str] = []

    class Transient503GeminiClient:
        def __init__(self, api_key: str | None = None, model: str = "gemini-3.5-flash", **kwargs):
            self.model = model

        def generate(self, system_prompt: str, user_payload: str, schema):
            attempted_models.append(self.model)
            if self.model == "gemini-3.5-flash":
                raise RuntimeError(
                    'Panggilan Gemini API gagal (HTTP 503): {"error": {"code": 503, "status": "UNAVAILABLE"}}'
                )
            return LogEntryDraft(
                work_date=today,
                kehadiran="Hadir",
                aktivitas=(
                    "Menambahkan fitur ekspor Excel pada movement report beserta proteksi batas baris "
                    "dan validasi hasil unduhan pada repositori ams-frontend."
                ),
                pembelajaran=(
                    "Memahami strategi pembatasan ekspor dataset besar pada antarmuka web agar aplikasi "
                    "peramban tetap responsif dan terhindar dari kehabisan memori."
                ),
                kendala=(
                    "Mengatasi risiko timeout saat proses ekspor massal dengan menerapkan pembatasan "
                    "maksimal sepuluh ribu baris beserta pengujian unit komprehensif."
                ),
                evidence_refs={"aktivitas": ["ev-git"], "pembelajaran": [], "kendala": []},
                needs_input=[],
                prompt_version="v1",
                model=self.model,
            )

    monkeypatch.setattr(
        "magang_log.server.services.entry_service.GeminiModelClient",
        Transient503GeminiClient,
    )
    monkeypatch.setattr(
        "magang_log.server.services.setup_service.fetch_available_gemini_models",
        lambda api_key=None: {
            "models": [
                {"id": "gemini-3.5-flash", "display_name": "Gemini 3.5 Flash", "is_recommended": True},
                {"id": "gemini-flash-latest", "display_name": "Gemini Flash Latest", "is_recommended": False},
            ]
        },
    )
    monkeypatch.setattr(
        "magang_log.server.services.setup_service.save_app_configuration",
        lambda c: save_cfg_calls.append(c.llm.model),
    )

    draft_resp = client.post(
        f"/api/entry/draft?db={temp_db}",
        json={"work_date": today.isoformat()},
    )
    assert draft_resp.status_code == 200
    data = draft_resp.json()
    assert attempted_models == ["gemini-3.5-flash", "gemini-flash-latest"]
    assert "ekspor Excel" in data["draft"]["aktivitas"]
    assert "Melakukan pengerjaan dan verifikasi aktivitas teknis" not in data["draft"]["aktivitas"]
    assert save_cfg_calls == []
    saved = LedgerStore(db_path=temp_db).get_entry(today)
    assert saved is not None
    assert saved.model == "gemini-flash-latest"


def test_post_entry_draft_includes_incremental_git_commits_after_initial_draft(
    client: TestClient,
    temp_db: Path,
    tmp_path: Path,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    import os
    import subprocess
    from magang_log.models import EvidenceItem
    from magang_log.settings import (
        AppConfig,
        AppSourceSettings,
        BrowserSourceSettings,
        GitSourceSettings,
        LLMSettings,
        NotesSourceSettings,
        SourcesSettings,
    )

    today = date.today()
    repo_dir = tmp_path / "ams-frontend"
    _init_git_repo_with_commit(
        repo_dir,
        "feat: morning commit bulk import",
        f"{today.isoformat()}T09:00:00+07:00",
    )

    # Simulate stale DB containing only an earlier evidence item
    store = LedgerStore(db_path=temp_db)
    store.save_evidence(
        [
            EvidenceItem(
                id="legacy01",
                work_date=today,
                source="git",
                kind="commit",
                ts=f"{today.isoformat()}T09:00:00+07:00",
                title="feat: morning commit bulk import",
                detail="",
                strength="strong",
            )
        ]
    )

    # Add a newer afternoon commit to the repo
    (repo_dir / "export.ts").write_text("export const y = 2;\n", encoding="utf-8")
    env = {
        **os.environ,
        "GIT_AUTHOR_NAME": "Test User",
        "GIT_AUTHOR_EMAIL": "test@example.com",
        "GIT_COMMITTER_NAME": "Test User",
        "GIT_COMMITTER_EMAIL": "test@example.com",
        "GIT_AUTHOR_DATE": f"{today.isoformat()}T16:00:00+07:00",
        "GIT_COMMITTER_DATE": f"{today.isoformat()}T16:00:00+07:00",
    }
    subprocess.run(["git", "add", "export.ts"], cwd=repo_dir, check=True, capture_output=True)
    subprocess.run(
        ["git", "commit", "-m", "feat: afternoon commit audit report filters"],
        cwd=repo_dir,
        env=env,
        check=True,
        capture_output=True,
    )

    cfg = AppConfig(
        llm=LLMSettings(model="gemini-3.5-flash"),
        sources=SourcesSettings(
            git=GitSourceSettings(enabled=True, repositories=[str(repo_dir)]),
            notes=NotesSourceSettings(enabled=False),
            browser=BrowserSourceSettings(enabled=False),
            app=AppSourceSettings(enabled=False),
        ),
    )

    monkeypatch.setenv("GEMINI_API_KEY", "AIzaSyTestKey1234567890")
    monkeypatch.setattr("magang_log.server.services.entry_service.load_config", lambda: cfg)

    captured_payloads: list[str] = []

    class CapturingGeminiClient:
        def __init__(self, api_key: str | None = None, model: str = "gemini-3.5-flash", **kwargs):
            self.model = model

        def generate(self, system_prompt: str, user_payload: str, schema):
            captured_payloads.append(user_payload)
            return LogEntryDraft(
                work_date=today,
                kehadiran="Hadir",
                aktivitas=(
                    "Mengimplementasikan fitur bulk import dan audit report filters pada repositori "
                    "ams-frontend beserta pengujian terstruktur sepanjang jam kerja."
                ),
                pembelajaran=(
                    "Mendalami pemisahan modul komponen import konfigurasi dan pengelolaan state filter "
                    "pelaporan berbasis TypeScript."
                ),
                kendala=(
                    "Menghadapi penyesuaian tata letak filter responsif yang diatasi dengan pembaruan "
                    "konstanta filter serta unit test."
                ),
                evidence_refs={"aktivitas": ["legacy01"], "pembelajaran": [], "kendala": []},
                needs_input=[],
                prompt_version="v1",
                model=self.model,
            )

    monkeypatch.setattr(
        "magang_log.server.services.entry_service.GeminiModelClient",
        CapturingGeminiClient,
    )

    resp = client.post(
        f"/api/entry/draft?db={temp_db}",
        json={"work_date": today.isoformat()},
    )
    assert resp.status_code == 200
    assert captured_payloads
    assert "feat: morning commit bulk import" in captured_payloads[0]
    assert "feat: afternoon commit audit report filters" in captured_payloads[0]
