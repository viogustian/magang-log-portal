"""FastAPI application initialization with router configuration, OpenAPI docs, and static SPA serving."""

from __future__ import annotations

import os
from pathlib import Path

from fastapi import FastAPI, HTTPException, Request
from fastapi.responses import FileResponse, JSONResponse
from starlette.exceptions import HTTPException as StarletteHTTPException
from starlette.responses import Response

from .._paths import find_app_root
from .routers.calendar import router as calendar_router
from .routers.dashboard import router as dashboard_router
from .routers.entry import router as entry_router
from .routers.health import router as health_router
from .routers.portal import router as portal_router
from .routers.setup import router as setup_router

_RESERVED_EXACT_PATHS = frozenset({"api", "docs", "redoc", "openapi.json"})


def _resolve_static_dir(explicit_dir: Path | None) -> Path | None:
    if explicit_dir is not None:
        return Path(explicit_dir).resolve()
    env_dir = os.environ.get("MAGANG_LOG_STATIC_DIR", "").strip()
    if env_dir:
        return Path(env_dir).resolve()
    return (find_app_root() / "frontend" / "dist").resolve()


def _mount_spa_routes(app: FastAPI, static_dir: Path, asset_root: Path) -> None:
    index_file = static_dir / "index.html"
    if not static_dir.is_dir() or not index_file.is_file():
        return

    @app.get("/", include_in_schema=False)
    def serve_spa_root() -> FileResponse:
        return FileResponse(index_file)

    @app.get("/icon.png", include_in_schema=False)
    def serve_icon_png() -> FileResponse:
        bundled = static_dir / "icon.png"
        if bundled.is_file():
            return FileResponse(bundled)
        root_icon = asset_root / "icon.png"
        if root_icon.is_file():
            return FileResponse(root_icon)
        raise HTTPException(status_code=404, detail="Not Found")

    @app.get("/favicon.ico", include_in_schema=False)
    def serve_favicon_ico() -> FileResponse:
        bundled = static_dir / "favicon.ico"
        if bundled.is_file():
            return FileResponse(bundled)
        root_icon = asset_root / "favicon.ico"
        if root_icon.is_file():
            return FileResponse(root_icon)
        raise HTTPException(status_code=404, detail="Not Found")

    @app.exception_handler(StarletteHTTPException)
    async def spa_fallback_handler(request: Request, exc: StarletteHTTPException) -> Response:
        if exc.status_code != 404 or request.method not in {"GET", "HEAD"}:
            return JSONResponse(status_code=exc.status_code, content={"detail": exc.detail})

        normalized = request.url.path.lstrip("/")
        if normalized in _RESERVED_EXACT_PATHS or normalized.startswith("api/"):
            return JSONResponse(status_code=404, content={"detail": exc.detail})

        candidate = (static_dir / normalized).resolve()
        if candidate.is_relative_to(static_dir) and candidate.is_file():
            return FileResponse(candidate)

        if normalized.startswith("assets/"):
            return JSONResponse(status_code=404, content={"detail": "Not Found"})

        return FileResponse(index_file)


def create_app(
    *,
    static_dir: Path | None = None,
    asset_root: Path | None = None,
) -> FastAPI:
    """Create and configure the local FastAPI application."""
    app = FastAPI(
        title="Magang Log Local Desktop API",
        description="Local REST API backend for Magang Log desktop application.",
        version="0.1.0",
        docs_url="/docs",
        redoc_url="/redoc",
    )

    app.include_router(health_router, prefix="/api")
    app.include_router(setup_router, prefix="/api")
    app.include_router(portal_router, prefix="/api")
    app.include_router(dashboard_router, prefix="/api")
    app.include_router(entry_router, prefix="/api")
    app.include_router(calendar_router, prefix="/api")

    resolved_static = _resolve_static_dir(static_dir)
    if resolved_static is not None:
        resolved_asset_root = (
            Path(asset_root).resolve() if asset_root is not None else find_app_root().resolve()
        )
        _mount_spa_routes(app, resolved_static, resolved_asset_root)

    return app

