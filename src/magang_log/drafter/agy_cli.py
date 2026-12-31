"""Utilitas runtime Antigravity CLI (`agy`) dan adapter produksi `AgyCliModelClient`."""

from __future__ import annotations

import json
import logging
import os
import re
import shutil
import subprocess
import sys
import tempfile
from collections.abc import Callable, Mapping, Sequence
from dataclasses import dataclass
from pathlib import Path
from typing import Any, Literal, Protocol

from pydantic import BaseModel, ValidationError

AGY_INSTALL_COMMAND = "irm https://antigravity.google/cli/install.ps1 | iex"
logger = logging.getLogger(__name__)
_SIGNED_IN_RE = re.compile(r"signed in as\s+([^\s()]+)", re.IGNORECASE)
_EMAIL_RE = re.compile(r"[\w.+-]+@[\w-]+\.[\w.-]+")
_AUTH_HINT_PATTERNS = (
    "not signed in",
    "not logged in",
    "login required",
    "unauthenticated",
    "please sign in",
    "please log in",
    "run 'agy login'",
    "run `agy login`",
    "belum login",
)


@dataclass(frozen=True)
class SubprocessResult:
    """Hasil eksekusi subproses untuk seam runner yang dapat diganti saat pengujian."""

    returncode: int
    stdout: str
    stderr: str


class SubprocessRunner(Protocol):
    """Protokol eksekutor subproses tanpa shell."""

    def __call__(
        self,
        args: Sequence[str],
        *,
        cwd: str | Path | None = None,
        timeout: float | None = None,
    ) -> SubprocessResult: ...


def default_subprocess_runner(
    args: Sequence[str],
    *,
    cwd: str | Path | None = None,
    timeout: float | None = None,
) -> SubprocessResult:
    """Menjalankan perintah secara aman tanpa shell dengan decoding UTF-8."""
    completed = subprocess.run(
        list(args),
        cwd=str(cwd) if cwd is not None else None,
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        timeout=timeout,
        shell=False,
        check=False,
    )
    return SubprocessResult(
        returncode=completed.returncode,
        stdout=completed.stdout or "",
        stderr=completed.stderr or "",
    )


@dataclass(frozen=True)
class AgyCliStatus:
    """Ringkasan instalasi, versi, dan status autentikasi Antigravity CLI (`agy`)."""

    installed: bool
    version: str | None
    executable_path: str | None
    authenticated: bool
    account: str | None
    status: Literal["ready", "not_authenticated", "not_installed"]
    message: str
    install_command: str = AGY_INSTALL_COMMAND


def _extract_first_line(text: str) -> str | None:
    for line in text.splitlines():
        stripped = line.strip()
        if stripped:
            return stripped
    return None


def _extract_account(text: str) -> str | None:
    match = _SIGNED_IN_RE.search(text)
    if match:
        return match.group(1).strip()
    email_match = _EMAIL_RE.search(text)
    if email_match:
        return email_match.group(0).strip()
    return None


def inspect_agy_status(
    *,
    executable_path: str | None = None,
    runner: SubprocessRunner | None = None,
    env: Mapping[str, str] | None = None,
    which: Callable[[str], str | None] = shutil.which,
    is_windows: bool | None = None,
    timeout_seconds: float = 10.0,
) -> AgyCliStatus:
    """Periksa apakah `agy` terpasang, versinya, serta status login (`agy login --status`)."""
    exe = executable_path or resolve_agy_executable(
        env=env,
        which=which,
        is_windows=is_windows,
    )
    if not exe:
        return AgyCliStatus(
            installed=False,
            version=None,
            executable_path=None,
            authenticated=False,
            account=None,
            status="not_installed",
            message=(
                "Antigravity CLI (agy) belum terpasang. Jalankan perintah berikut di PowerShell: "
                f"{AGY_INSTALL_COMMAND}"
            ),
        )

    exec_runner = runner or default_subprocess_runner

    version: str | None = None
    try:
        version_result = exec_runner([exe, "--version"], timeout=timeout_seconds)
    except FileNotFoundError:
        return AgyCliStatus(
            installed=False,
            version=None,
            executable_path=None,
            authenticated=False,
            account=None,
            status="not_installed",
            message=(
                "Antigravity CLI (agy) tidak dapat dijalankan atau belum terpasang. "
                f"Pasang melalui PowerShell: {AGY_INSTALL_COMMAND}"
            ),
        )
    except (subprocess.TimeoutExpired, OSError) as exc:
        logger.debug("Gagal membaca versi agy CLI: %s", exc)
        version = None
    else:
        if version_result.returncode == 0:
            version = _extract_first_line(version_result.stdout)

    try:
        auth_result = exec_runner([exe, "login", "--status"], timeout=timeout_seconds)
    except FileNotFoundError:
        return AgyCliStatus(
            installed=False,
            version=None,
            executable_path=None,
            authenticated=False,
            account=None,
            status="not_installed",
            message=(
                "Antigravity CLI (agy) tidak ditemukan saat memeriksa status login. "
                f"Pasang melalui PowerShell: {AGY_INSTALL_COMMAND}"
            ),
        )
    except subprocess.TimeoutExpired:
        return AgyCliStatus(
            installed=True,
            version=version,
            executable_path=exe,
            authenticated=False,
            account=None,
            status="not_authenticated",
            message=(
                "Pemeriksaan status login agy CLI melebihi batas waktu. "
                "Coba jalankan `agy login` di terminal lalu periksa ulang."
            ),
        )
    except OSError as exc:
        return AgyCliStatus(
            installed=True,
            version=version,
            executable_path=exe,
            authenticated=False,
            account=None,
            status="not_authenticated",
            message=f"Gagal memeriksa status login agy CLI: {exc}. Jalankan `agy login`.",
        )

    if auth_result.returncode == 0:
        account_source = auth_result.stdout.strip() or auth_result.stderr.strip()
        account = _extract_account(account_source)
        account_label = f" sebagai {account}" if account else ""
        version_label = f" v{version}" if version else ""
        return AgyCliStatus(
            installed=True,
            version=version,
            executable_path=exe,
            authenticated=True,
            account=account,
            status="ready",
            message=f"Antigravity CLI{version_label} siap digunakan{account_label}.",
        )

    detail = _extract_first_line(auth_result.stderr) or _extract_first_line(auth_result.stdout)
    detail_suffix = f" ({detail})" if detail else ""
    return AgyCliStatus(
        installed=True,
        version=version,
        executable_path=exe,
        authenticated=False,
        account=None,
        status="not_authenticated",
        message=(
            f"Antigravity CLI belum login{detail_suffix}. "
            "Jalankan `agy login` atau tekan tombol Login Antigravity."
        ),
    )


@dataclass(frozen=True)
class AgyModelOption:
    """Satu pilihan model dari `agy models`."""

    id: str
    display_name: str
    is_recommended: bool = False


AUTO_MODEL_OPTION = AgyModelOption(
    id="",
    display_name="Auto (Default agy CLI)",
    is_recommended=True,
)


@dataclass(frozen=True)
class AgyModelsResult:
    """Hasil pengambilan daftar model `agy` beserta sumbernya."""

    models: list[AgyModelOption]
    source: Literal["agy_cli", "fallback"]


def list_agy_models(
    *,
    executable_path: str | None = None,
    runner: SubprocessRunner | None = None,
    env: Mapping[str, str] | None = None,
    which: Callable[[str], str | None] = shutil.which,
    is_windows: bool | None = None,
    timeout_seconds: float = 15.0,
) -> AgyModelsResult:
    """Ambil daftar model via `agy models`, selalu menempatkan `Auto` di urutan pertama."""
    exe = executable_path or resolve_agy_executable(
        env=env,
        which=which,
        is_windows=is_windows,
    )
    if not exe:
        return AgyModelsResult(models=[AUTO_MODEL_OPTION], source="fallback")

    exec_runner = runner or default_subprocess_runner
    try:
        result = exec_runner([exe, "models"], timeout=timeout_seconds)
    except (FileNotFoundError, subprocess.TimeoutExpired, OSError) as exc:
        logger.debug("Gagal mengambil daftar model agy CLI; fallback ke Auto: %s", exc)
        return AgyModelsResult(models=[AUTO_MODEL_OPTION], source="fallback")

    if result.returncode != 0:
        logger.debug(
            "Perintah `agy models` gagal (exit code %d); fallback ke Auto.",
            result.returncode,
        )
        return AgyModelsResult(models=[AUTO_MODEL_OPTION], source="fallback")

    seen: set[str] = set()
    parsed: list[AgyModelOption] = []
    for raw_line in result.stdout.splitlines():
        if "\t" not in raw_line:
            continue
        model_id, display_name = raw_line.split("\t", 1)
        model_id = model_id.strip()
        display_name = display_name.strip() or model_id
        if not model_id or model_id in seen:
            continue
        seen.add(model_id)
        parsed.append(AgyModelOption(id=model_id, display_name=display_name))

    if not parsed:
        return AgyModelsResult(models=[AUTO_MODEL_OPTION], source="fallback")

    return AgyModelsResult(models=[AUTO_MODEL_OPTION, *parsed], source="agy_cli")


class AgyCliError(RuntimeError):
    """Galat dasar eksekusi Antigravity CLI (`agy`)."""


class AgyNotInstalledError(AgyCliError):
    """Dilemparkan ketika biner `agy` tidak ditemukan atau tidak dapat dijalankan."""


class AgyNotAuthenticatedError(AgyCliError):
    """Dilemparkan ketika `agy` belum terautentikasi (`agy login` diperlukan)."""


class AgyExecutionError(AgyCliError):
    """Dilemparkan ketika eksekusi `agy` timeout, exit non-zero, atau keluaran tidak valid."""


@dataclass(frozen=True)
class AgyUsage:
    """Telemetri token yang dikembalikan envelope JSON `agy`."""

    input_tokens: int = 0
    output_tokens: int = 0


def _looks_like_auth_error(text: str) -> bool:
    lowered = text.lower()
    return any(pattern in lowered for pattern in _AUTH_HINT_PATTERNS)


def _truncate_detail(text: str, limit: int = 300) -> str:
    cleaned = " ".join(text.split())
    if len(cleaned) <= limit:
        return cleaned
    return cleaned[:limit] + "..."


def _parse_token_count(value: Any) -> int:
    if isinstance(value, bool):
        return 0
    if isinstance(value, int):
        return max(0, value)
    if isinstance(value, float):
        return max(0, int(value))
    return 0


class AgyCliModelClient:
    """Satu-satunya implementasi produksi `ModelClient` berbasis Antigravity CLI (`agy`)."""

    def __init__(
        self,
        model: str = "",
        timeout_seconds: int = 120,
        *,
        executable_path: str | None = None,
        runner: SubprocessRunner | None = None,
        env: Mapping[str, str] | None = None,
        which: Callable[[str], str | None] = shutil.which,
        is_windows: bool | None = None,
    ) -> None:
        if timeout_seconds <= 0:
            raise ValueError("timeout_seconds harus lebih besar dari 0.")
        self.model = model.strip()
        self.timeout_seconds = timeout_seconds
        self.executable_path = executable_path
        self._runner = runner or default_subprocess_runner
        self._env = env
        self._which = which
        self._is_windows = is_windows
        self.last_usage: AgyUsage | None = None

    @property
    def effective_model(self) -> str:
        """Nama model efektif untuk metadata draf (`agy-default` saat mode Auto)."""
        return self.model or "agy-default"

    def _build_prompt(self, system_prompt: str, user_payload: str) -> str:
        sys_text = system_prompt.strip()
        usr_text = user_payload.strip()
        if sys_text and usr_text:
            return f"{sys_text}\n\n{usr_text}"
        return sys_text or usr_text

    def generate(
        self,
        system_prompt: str,
        user_payload: str,
        schema: type[BaseModel],
    ) -> BaseModel:
        """Menjalankan `agy -p` terstruktur dalam direktori kerja sementara yang terisolasi."""
        self.last_usage = None

        exe = self.executable_path or resolve_agy_executable(
            env=self._env,
            which=self._which,
            is_windows=self._is_windows,
        )
        if not exe:
            raise AgyNotInstalledError(
                "Antigravity CLI (agy) belum terpasang. "
                f"Pasang melalui PowerShell: {AGY_INSTALL_COMMAND}"
            )

        prompt = self._build_prompt(system_prompt, user_payload)
        schema_json = json.dumps(schema.model_json_schema(), ensure_ascii=False, indent=2)

        with tempfile.TemporaryDirectory(prefix="magang_log_agy_") as tmpdir:
            schema_path = Path(tmpdir) / "schema.json"
            schema_path.write_text(schema_json, encoding="utf-8")

            cmd = [
                exe,
                "-p",
                prompt,
                "--output-format",
                "json",
                "--json-schema",
                str(schema_path),
                "--disable-slash-commands",
                "--print-timeout",
                f"{self.timeout_seconds}s",
            ]
            if self.model:
                cmd.extend(["--model", self.model])

            try:
                result = self._runner(
                    cmd,
                    cwd=tmpdir,
                    timeout=float(self.timeout_seconds + 15),
                )
            except FileNotFoundError as exc:
                raise AgyNotInstalledError(
                    "Antigravity CLI (agy) tidak ditemukan atau tidak dapat dijalankan. "
                    f"Pasang melalui PowerShell: {AGY_INSTALL_COMMAND}"
                ) from exc
            except subprocess.TimeoutExpired as exc:
                raise AgyExecutionError(
                    f"Eksekusi agy CLI melebihi batas waktu {self.timeout_seconds} detik. "
                    "Coba ulangi beberapa saat lagi atau naikkan timeout_seconds."
                ) from exc
            except OSError as exc:
                raise AgyExecutionError(f"Gagal menjalankan proses agy CLI: {exc}") from exc

        return self._parse_response(result, schema)

    def _parse_response(self, result: SubprocessResult, schema: type[BaseModel]) -> BaseModel:
        if result.returncode != 0:
            combined = f"{result.stderr}\n{result.stdout}".strip()
            if _looks_like_auth_error(combined):
                raise AgyNotAuthenticatedError(
                    "Antigravity CLI belum login atau sesi telah berakhir. "
                    "Jalankan `agy login` lalu coba kembali."
                )
            detail = _truncate_detail(combined)
            detail_suffix = f": {detail}" if detail else ""
            raise AgyExecutionError(
                f"Eksekusi agy CLI gagal (exit code {result.returncode}){detail_suffix}"
            )

        raw_stdout = result.stdout.strip()
        if not raw_stdout:
            raise AgyExecutionError(
                "Keluaran agy CLI kosong; diharapkan envelope JSON terstruktur."
            )

        try:
            payload = json.loads(raw_stdout)
        except json.JSONDecodeError as exc:
            detail = _truncate_detail(raw_stdout)
            raise AgyExecutionError(
                f"Keluaran agy CLI bukan JSON valid: {exc.msg}. Cuplikan: {detail}"
            ) from exc

        if not isinstance(payload, dict):
            raise AgyExecutionError(
                "Envelope JSON dari agy CLI tidak valid (diharapkan objek JSON)."
            )

        status = payload.get("status")
        if status != "SUCCESS":
            err_msg = str(payload.get("error") or payload.get("message") or "").strip()
            if _looks_like_auth_error(f"{status} {err_msg}"):
                raise AgyNotAuthenticatedError(
                    "Antigravity CLI belum login atau sesi telah berakhir. "
                    "Jalankan `agy login` lalu coba kembali."
                )
            suffix = f": {_truncate_detail(err_msg)}" if err_msg else ""
            raise AgyExecutionError(
                f"Status respons agy CLI bukan SUCCESS (status={status!r}){suffix}"
            )

        if "structured_output" not in payload or payload["structured_output"] is None:
            raise AgyExecutionError(
                "Respons agy CLI tidak memuat field `structured_output` yang valid."
            )

        try:
            validated = schema.model_validate(payload["structured_output"])
        except ValidationError as exc:
            summary = _truncate_detail(str(exc), limit=400)
            raise AgyExecutionError(
                f"Field `structured_output` dari agy CLI tidak sesuai skema {schema.__name__}: {summary}"
            ) from exc

        usage = payload.get("usage")
        if isinstance(usage, dict):
            self.last_usage = AgyUsage(
                input_tokens=_parse_token_count(usage.get("input_tokens")),
                output_tokens=_parse_token_count(usage.get("output_tokens")),
            )

        return validated


def resolve_agy_executable(
    *,
    env: Mapping[str, str] | None = None,
    which: Callable[[str], str | None] = shutil.which,
    is_windows: bool | None = None,
) -> str | None:
    """Cari lokasi biner `agy` di PATH lebih dulu, lalu fallback Windows `%LOCALAPPDATA%\\agy\\bin\\agy.exe`."""
    from_path = which("agy")
    if from_path:
        return from_path

    windows = (sys.platform == "win32" or os.name == "nt") if is_windows is None else is_windows
    if not windows:
        return None

    active_env = os.environ if env is None else env
    local_app_data = (active_env.get("LOCALAPPDATA") or "").strip()
    if not local_app_data:
        return None

    candidate = Path(local_app_data) / "agy" / "bin" / "agy.exe"
    if candidate.is_file():
        return str(candidate)
    return None
