"""Integration tests for GET /api/setup/status and static SPA serving."""

from __future__ import annotations

from pathlib import Path
from unittest.mock import patch

from fastapi.testclient import TestClient

from magang_log.server.app import create_app


def test_setup_status_unconfigured_environment(tmp_path: Path) -> None:
    with patch("magang_log.server.services.setup_service.find_repo_root", return_value=tmp_path):
        client = TestClient(create_app(static_dir=tmp_path / "missing-dist"))
        resp = client.get("/api/setup/status")

    assert resp.status_code == 200
    data = resp.json()
    assert data["configured"] is False
    assert data["has_wizard_progress"] is False
    assert data["config_path"] == str((tmp_path / "config" / "config.yaml").resolve())


def test_setup_status_with_wizard_progress_only(tmp_path: Path) -> None:
    cfg_dir = tmp_path / "config"
    cfg_dir.mkdir(parents=True)
    (cfg_dir / "wizard-progress.yaml").write_text("current_step: 2\n", encoding="utf-8")

    with patch("magang_log.server.services.setup_service.find_repo_root", return_value=tmp_path):
        client = TestClient(create_app(static_dir=tmp_path / "missing-dist"))
        resp = client.get("/api/setup/status")

    assert resp.status_code == 200
    data = resp.json()
    assert data["configured"] is False
    assert data["has_wizard_progress"] is True


def test_setup_status_configured_environment(tmp_path: Path) -> None:
    cfg_dir = tmp_path / "config"
    cfg_dir.mkdir(parents=True)
    cfg_file = cfg_dir / "config.yaml"
    cfg_file.write_text("timezone: Asia/Jakarta\n", encoding="utf-8")

    with patch("magang_log.server.services.setup_service.find_repo_root", return_value=tmp_path):
        client = TestClient(create_app(static_dir=tmp_path / "missing-dist"))
        resp = client.get("/api/setup/status")

    assert resp.status_code == 200
    data = resp.json()
    assert data["configured"] is True
    assert data["has_wizard_progress"] is False
    assert data["config_path"] == str(cfg_file.resolve())


def test_app_starts_cleanly_in_api_only_mode_without_static_bundle(tmp_path: Path) -> None:
    client = TestClient(create_app(static_dir=tmp_path / "no-frontend-dist"))
    assert client.get("/api/health").status_code == 200
    assert client.get("/").status_code == 404


def test_app_serves_spa_assets_fallback_and_icons(tmp_path: Path) -> None:
    dist_dir = tmp_path / "dist"
    assets_dir = dist_dir / "assets"
    assets_dir.mkdir(parents=True)
    (dist_dir / "index.html").write_text(
        "<!doctype html><html lang='id'><body>MagangLog SPA</body></html>",
        encoding="utf-8",
    )
    (assets_dir / "app.js").write_text("console.log('ok');", encoding="utf-8")
    (tmp_path / "icon.png").write_bytes(b"\x89PNG\r\n\x1a\nfakeicon")
    (tmp_path / "favicon.ico").write_bytes(b"\x00\x00\x01\x00fakeico")
    (tmp_path / "secret.txt").write_text("do-not-expose", encoding="utf-8")

    client = TestClient(create_app(static_dir=dist_dir, asset_root=tmp_path))

    root_resp = client.get("/")
    assert root_resp.status_code == 200
    assert "MagangLog SPA" in root_resp.text
    assert "text/html" in root_resp.headers["content-type"]

    asset_resp = client.get("/assets/app.js")
    assert asset_resp.status_code == 200
    assert "console.log('ok');" in asset_resp.text

    missing_asset_resp = client.get("/assets/missing.js")
    assert missing_asset_resp.status_code == 404

    fallback_resp = client.get("/kalender/2026-12")
    assert fallback_resp.status_code == 200
    assert "MagangLog SPA" in fallback_resp.text

    api_missing = client.get("/api/does-not-exist")
    assert api_missing.status_code == 404
    assert "application/json" in api_missing.headers["content-type"]

    assert client.get("/api/health").json() == {"status": "ok"}

    icon_resp = client.get("/icon.png")
    assert icon_resp.status_code == 200
    assert icon_resp.content.startswith(b"\x89PNG")

    favicon_resp = client.get("/favicon.ico")
    assert favicon_resp.status_code == 200
    assert favicon_resp.content.startswith(b"\x00\x00\x01\x00")

    traversal_resp = client.get("/%2e%2e/secret.txt")
    assert "do-not-expose" not in traversal_resp.text
