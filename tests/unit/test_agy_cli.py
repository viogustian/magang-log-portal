"""Unit tests offline untuk utilitas runtime agy CLI dan AgyCliModelClient."""

from __future__ import annotations

import json
import subprocess
from datetime import date
from pathlib import Path
from typing import Sequence

import pytest

from magang_log.drafter import (
    AGY_INSTALL_COMMAND,
    AUTO_MODEL_OPTION,
    AgyCliError,
    AgyCliModelClient,
    AgyExecutionError,
    AgyNotAuthenticatedError,
    AgyNotInstalledError,
    AgyUsage,
    LogEntryDraft,
    ModelClient,
    SubprocessResult,
    inspect_agy_status,
    list_agy_models,
    resolve_agy_executable,
)


def _fake_runner_factory(responses: dict[tuple[str, ...], SubprocessResult | Exception]):
    calls: list[dict[str, object]] = []

    def runner(
        args: Sequence[str],
        *,
        cwd: str | Path | None = None,
        timeout: float | None = None,
    ) -> SubprocessResult:
        calls.append({"args": list(args), "cwd": cwd, "timeout": timeout})
        key = tuple(args[1:])
        if key not in responses:
            raise AssertionError(f"Unexpected command invocation: {args}")
        res = responses[key]
        if isinstance(res, Exception):
            raise res
        return res

    return runner, calls


def test_resolve_agy_executable_prefers_path(tmp_path: Path) -> None:
    """Deteksi biner memprioritaskan hasil pencarian PATH dibanding fallback LOCALAPPDATA."""
    local_app_data = tmp_path / "LocalAppData"
    fallback = local_app_data / "agy" / "bin" / "agy.exe"
    fallback.parent.mkdir(parents=True)
    fallback.write_text("", encoding="utf-8")

    found = resolve_agy_executable(
        env={"LOCALAPPDATA": str(local_app_data)},
        which=lambda name: "C:\\bin\\agy.exe" if name == "agy" else None,
        is_windows=True,
    )

    assert found == "C:\\bin\\agy.exe"


def test_resolve_agy_executable_falls_back_to_localappdata_on_windows(tmp_path: Path) -> None:
    """Jika tidak ada di PATH, fallback memeriksa %LOCALAPPDATA%\\agy\\bin\\agy.exe di Windows."""
    local_app_data = tmp_path / "LocalAppData"
    fallback = local_app_data / "agy" / "bin" / "agy.exe"
    fallback.parent.mkdir(parents=True)
    fallback.write_text("", encoding="utf-8")

    found = resolve_agy_executable(
        env={"LOCALAPPDATA": str(local_app_data)},
        which=lambda _name: None,
        is_windows=True,
    )

    assert found == str(fallback)


def test_resolve_agy_executable_returns_none_when_missing(tmp_path: Path) -> None:
    """Mengembalikan None bila biner tidak ditemukan di PATH maupun fallback Windows."""
    found = resolve_agy_executable(
        env={"LOCALAPPDATA": str(tmp_path / "empty")},
        which=lambda _name: None,
        is_windows=True,
    )
    assert found is None

    found_non_win = resolve_agy_executable(
        env={"LOCALAPPDATA": str(tmp_path)},
        which=lambda _name: None,
        is_windows=False,
    )
    assert found_non_win is None


def test_inspect_agy_status_ready_extracts_version_and_account() -> None:
    """Status ready melaporkan terpasang, versi, autentikasi, dan identitas akun."""
    runner, calls = _fake_runner_factory(
        {
            ("--version",): SubprocessResult(returncode=0, stdout="1.6.6\n", stderr=""),
            ("login", "--status"): SubprocessResult(
                returncode=0,
                stdout="Signed in as intern@example.com (Google OAuth).\n",
                stderr="",
            ),
        }
    )

    status = inspect_agy_status(
        executable_path="C:\\agy\\bin\\agy.exe",
        runner=runner,
    )

    assert status.installed is True
    assert status.version == "1.6.6"
    assert status.executable_path == "C:\\agy\\bin\\agy.exe"
    assert status.authenticated is True
    assert status.account == "intern@example.com"
    assert status.status == "ready"
    assert status.install_command == AGY_INSTALL_COMMAND
    assert len(calls) == 2
    assert calls[0]["args"] == ["C:\\agy\\bin\\agy.exe", "--version"]
    assert calls[1]["args"] == ["C:\\agy\\bin\\agy.exe", "login", "--status"]


def test_inspect_agy_status_not_authenticated_returns_remediation() -> None:
    """Exit code non-zero pada login --status menghasilkan status not_authenticated dengan arahan login."""
    runner, _ = _fake_runner_factory(
        {
            ("--version",): SubprocessResult(returncode=0, stdout="1.6.6\n", stderr=""),
            ("login", "--status"): SubprocessResult(
                returncode=1,
                stdout="",
                stderr="Not signed in. Run `agy login` to authenticate.\n",
            ),
        }
    )

    status = inspect_agy_status(
        executable_path="C:\\agy\\bin\\agy.exe",
        runner=runner,
    )

    assert status.installed is True
    assert status.version == "1.6.6"
    assert status.authenticated is False
    assert status.account is None
    assert status.status == "not_authenticated"
    assert "agy login" in status.message


def test_inspect_agy_status_not_installed_returns_install_command() -> None:
    """Bila biner tidak ditemukan, status not_installed menyertakan perintah instalasi resmi."""
    status = inspect_agy_status(
        env={},
        which=lambda _name: None,
        is_windows=True,
    )

    assert status.installed is False
    assert status.version is None
    assert status.executable_path is None
    assert status.authenticated is False
    assert status.account is None
    assert status.status == "not_installed"
    assert AGY_INSTALL_COMMAND in status.message


def test_list_agy_models_parses_tab_rows_and_prepends_auto() -> None:
    """Parsing `agy models` selalu menempatkan Auto di indeks 0 dan mengabaikan baris progres."""
    runner, calls = _fake_runner_factory(
        {
            ("models",): SubprocessResult(
                returncode=0,
                stdout=(
                    "Fetching available models...\n"
                    "gemini-4-neon-high\tGemini Neon (High)\n"
                    "claude-sonnet-5-5-medium\tClaude Sonnet 5.5 (Medium)\n"
                    "gemini-4-neon-high\tDuplicate Should Skip\n"
                    "malformed-line-without-tab\n"
                ),
                stderr="Fetching available models...\n",
            )
        }
    )

    result = list_agy_models(executable_path="C:\\agy\\bin\\agy.exe", runner=runner)

    assert result.source == "agy_cli"
    assert result.models[0] == AUTO_MODEL_OPTION
    assert result.models[0].id == ""
    assert result.models[0].display_name == "Auto (Default agy CLI)"
    assert result.models[0].is_recommended is True
    assert [(m.id, m.display_name, m.is_recommended) for m in result.models[1:]] == [
        ("gemini-4-neon-high", "Gemini Neon (High)", False),
        ("claude-sonnet-5-5-medium", "Claude Sonnet 5.5 (Medium)", False),
    ]
    assert calls[0]["args"] == ["C:\\agy\\bin\\agy.exe", "models"]


def test_list_agy_models_falls_back_to_auto_on_failure() -> None:
    """Kegagalan atau timeout pada `agy models` tetap mengembalikan opsi Auto secara aman."""
    runner_err, _ = _fake_runner_factory(
        {("models",): SubprocessResult(returncode=1, stdout="", stderr="network error")}
    )
    res_err = list_agy_models(executable_path="C:\\agy\\bin\\agy.exe", runner=runner_err)
    assert res_err.source == "fallback"
    assert res_err.models == [AUTO_MODEL_OPTION]

    runner_timeout, _ = _fake_runner_factory(
        {("models",): subprocess.TimeoutExpired(cmd=["agy", "models"], timeout=15)}
    )
    res_timeout = list_agy_models(executable_path="C:\\agy\\bin\\agy.exe", runner=runner_timeout)
    assert res_timeout.source == "fallback"
    assert res_timeout.models == [AUTO_MODEL_OPTION]

    res_missing = list_agy_models(env={}, which=lambda _name: None, is_windows=True)
    assert res_missing.source == "fallback"
    assert res_missing.models == [AUTO_MODEL_OPTION]


def _sample_draft_dict() -> dict[str, object]:
    return {
        "work_date": "2026-12-31",
        "kehadiran": "Hadir",
        "aktivitas": "Mengimplementasikan adapter AgyCliModelClient beserta pengujian unit offline.",
        "pembelajaran": "Memahami eksekusi non-interaktif terstruktur dengan validasi skema JSON.",
        "kendala": "Menyesuaikan penanganan keluaran envelope JSON saat proses subproses gagal.",
        "evidence_refs": {"aktivitas": ["ev-1"]},
        "needs_input": [],
        "prompt_version": "v1",
        "model": "agy-default",
    }


def test_agy_cli_model_client_auto_model_flags_schema_telemetry_and_cleanup() -> None:
    """Mode Auto tidak mengirim --model, menulis schema di cwd sementara terisolasi, merekam usage, dan membersihkan temp dir."""
    captured: dict[str, object] = {}

    def runner(
        args: Sequence[str],
        *,
        cwd: str | Path | None = None,
        timeout: float | None = None,
    ) -> SubprocessResult:
        arg_list = list(args)
        schema_idx = arg_list.index("--json-schema") + 1
        schema_path = Path(arg_list[schema_idx])
        cwd_path = Path(cwd) if cwd is not None else None

        captured["args"] = arg_list
        captured["cwd"] = cwd_path
        captured["timeout"] = timeout
        captured["schema_exists_during_call"] = schema_path.is_file()
        captured["schema_inside_cwd"] = cwd_path is not None and schema_path.parent == cwd_path
        captured["schema_json"] = json.loads(schema_path.read_text(encoding="utf-8"))

        envelope = {
            "status": "SUCCESS",
            "structured_output": _sample_draft_dict(),
            "usage": {"input_tokens": 1234, "output_tokens": 321},
        }
        return SubprocessResult(returncode=0, stdout=json.dumps(envelope), stderr="")

    client = AgyCliModelClient(executable_path="C:\\agy\\bin\\agy.exe", runner=runner)
    assert isinstance(client, ModelClient)

    result = client.generate(
        system_prompt="System instructions.",
        user_payload="<bukti>[{\"id\":\"ev-1\"}]</bukti>",
        schema=LogEntryDraft,
    )

    assert isinstance(result, LogEntryDraft)
    assert result.work_date == date(2026, 12, 31)
    assert result.evidence_refs == {"aktivitas": ["ev-1"]}
    assert client.last_usage == AgyUsage(input_tokens=1234, output_tokens=321)

    args = captured["args"]
    assert isinstance(args, list)
    assert args[0] == "C:\\agy\\bin\\agy.exe"
    assert "-p" in args
    assert "--output-format" in args and args[args.index("--output-format") + 1] == "json"
    assert "--disable-slash-commands" in args
    assert "--print-timeout" in args and args[args.index("--print-timeout") + 1] == "120s"
    assert "--model" not in args
    assert "--dangerously-skip-permissions" not in args
    prompt_arg = args[args.index("-p") + 1]
    assert "System instructions." in prompt_arg
    assert "<bukti>" in prompt_arg

    assert captured["schema_exists_during_call"] is True
    assert captured["schema_inside_cwd"] is True
    schema_json = captured["schema_json"]
    assert isinstance(schema_json, dict)
    assert "aktivitas" in schema_json["properties"]

    cwd_path = captured["cwd"]
    assert isinstance(cwd_path, Path)
    assert not cwd_path.exists()


def test_agy_cli_model_client_passes_model_and_custom_timeout() -> None:
    """Bila model tidak kosong, --model <id> dan --print-timeout kustom dikirimkan."""
    recorded_args: list[str] = []

    def runner(
        args: Sequence[str],
        *,
        cwd: str | Path | None = None,
        timeout: float | None = None,
    ) -> SubprocessResult:
        recorded_args.extend(args)
        envelope = {
            "status": "SUCCESS",
            "structured_output": _sample_draft_dict(),
        }
        return SubprocessResult(returncode=0, stdout=json.dumps(envelope), stderr="")

    client = AgyCliModelClient(
        model="gemini-4-neon-high",
        timeout_seconds=90,
        executable_path="C:\\agy\\bin\\agy.exe",
        runner=runner,
    )
    client.generate(system_prompt="sys", user_payload="usr", schema=LogEntryDraft)

    assert "--model" in recorded_args
    assert recorded_args[recorded_args.index("--model") + 1] == "gemini-4-neon-high"
    assert recorded_args[recorded_args.index("--print-timeout") + 1] == "90s"
    assert "--dangerously-skip-permissions" not in recorded_args
    assert client.last_usage is None


def test_agy_cli_model_client_fails_closed_when_not_installed() -> None:
    """Bila biner tidak ditemukan, generate melempar AgyNotInstalledError dengan perintah instalasi."""
    client = AgyCliModelClient(env={}, which=lambda _name: None, is_windows=True)

    with pytest.raises(AgyNotInstalledError) as exc_info:
        client.generate(system_prompt="sys", user_payload="usr", schema=LogEntryDraft)

    assert AGY_INSTALL_COMMAND in str(exc_info.value)


def _static_runner(result: SubprocessResult | Exception):
    def runner(
        args: Sequence[str],
        *,
        cwd: str | Path | None = None,
        timeout: float | None = None,
    ) -> SubprocessResult:
        if isinstance(result, Exception):
            raise result
        return result

    return runner


def test_inspect_agy_status_ready_without_account_does_not_fabricate_identity() -> None:
    """Exit code 0 tanpa email atau pola Signed in as membiarkan account=None."""
    runner, _ = _fake_runner_factory(
        {
            ("--version",): SubprocessResult(returncode=0, stdout="1.6.6\n", stderr=""),
            ("login", "--status"): SubprocessResult(
                returncode=0,
                stdout="Authenticated\n",
                stderr="",
            ),
        }
    )

    status = inspect_agy_status(executable_path="C:\\agy\\bin\\agy.exe", runner=runner)

    assert status.authenticated is True
    assert status.status == "ready"
    assert status.account is None
    assert "Authenticated" not in status.message


def test_inspect_agy_status_reads_account_from_stderr_when_stdout_whitespace() -> None:
    """Stdout berisi spasi/newline saja tidak menutupi identitas akun pada stderr."""
    runner, _ = _fake_runner_factory(
        {
            ("--version",): SubprocessResult(returncode=0, stdout="1.6.6\n", stderr=""),
            ("login", "--status"): SubprocessResult(
                returncode=0,
                stdout="   \n",
                stderr="Signed in as stderr@example.com (Google OAuth).\n",
            ),
        }
    )

    status = inspect_agy_status(executable_path="C:\\agy\\bin\\agy.exe", runner=runner)

    assert status.authenticated is True
    assert status.account == "stderr@example.com"


def test_list_agy_models_falls_back_when_output_has_only_malformed_lines() -> None:
    """Jika tidak ada baris tab valid, `list_agy_models` mengembalikan fallback Auto."""
    runner, _ = _fake_runner_factory(
        {
            ("models",): SubprocessResult(
                returncode=0,
                stdout="Fetching available models...\nno-tab-here\n",
                stderr="",
            )
        }
    )

    result = list_agy_models(executable_path="C:\\agy\\bin\\agy.exe", runner=runner)

    assert result.source == "fallback"
    assert result.models == [AUTO_MODEL_OPTION]


def test_agy_cli_model_client_fails_closed_when_runner_raises_file_not_found() -> None:
    """FileNotFoundError dari runner diterjemahkan menjadi AgyNotInstalledError."""
    client = AgyCliModelClient(
        executable_path="C:\\missing\\agy.exe",
        runner=_static_runner(FileNotFoundError("not found")),
    )

    with pytest.raises(AgyNotInstalledError) as exc_info:
        client.generate(system_prompt="sys", user_payload="usr", schema=LogEntryDraft)

    assert AGY_INSTALL_COMMAND in str(exc_info.value)


def test_agy_cli_model_client_fails_closed_when_not_authenticated() -> None:
    """Pesan autentikasi pada stderr atau JSON error melempar AgyNotAuthenticatedError."""
    client = AgyCliModelClient(
        executable_path="C:\\agy\\bin\\agy.exe",
        runner=_static_runner(
            SubprocessResult(
                returncode=1,
                stdout="",
                stderr="Not signed in. Please run `agy login`.",
            )
        ),
    )
    with pytest.raises(AgyNotAuthenticatedError) as exc_info:
        client.generate(system_prompt="sys", user_payload="usr", schema=LogEntryDraft)
    assert "agy login" in str(exc_info.value)

    client_json = AgyCliModelClient(
        executable_path="C:\\agy\\bin\\agy.exe",
        runner=_static_runner(
            SubprocessResult(
                returncode=0,
                stdout=json.dumps({"status": "ERROR", "error": "login required"}),
                stderr="",
            )
        ),
    )
    with pytest.raises(AgyNotAuthenticatedError):
        client_json.generate(system_prompt="sys", user_payload="usr", schema=LogEntryDraft)


def test_agy_cli_model_client_fails_closed_on_timeout_and_cleans_temp_dir() -> None:
    """Timeout menghasilkan AgyExecutionError dan tetap membersihkan direktori sementara."""
    seen_cwd: list[Path] = []

    def timeout_runner(
        args: Sequence[str],
        *,
        cwd: str | Path | None = None,
        timeout: float | None = None,
    ) -> SubprocessResult:
        assert cwd is not None
        seen_cwd.append(Path(cwd))
        raise subprocess.TimeoutExpired(cmd=list(args), timeout=timeout or 120)

    client = AgyCliModelClient(
        timeout_seconds=45,
        executable_path="C:\\agy\\bin\\agy.exe",
        runner=timeout_runner,
    )
    with pytest.raises(AgyExecutionError) as exc_info:
        client.generate(system_prompt="sys", user_payload="usr", schema=LogEntryDraft)

    assert "45" in str(exc_info.value)
    assert len(seen_cwd) == 1
    assert not seen_cwd[0].exists()


@pytest.mark.parametrize(
    ("result", "expected_fragment"),
    [
        (
            SubprocessResult(returncode=2, stdout="", stderr="backend unavailable"),
            "exit code 2",
        ),
        (
            SubprocessResult(returncode=0, stdout="not-json", stderr=""),
            "bukan JSON valid",
        ),
        (
            SubprocessResult(returncode=0, stdout="", stderr=""),
            "kosong",
        ),
        (
            SubprocessResult(returncode=0, stdout=json.dumps(["unexpected"]), stderr=""),
            "objek JSON",
        ),
        (
            SubprocessResult(
                returncode=0,
                stdout=json.dumps({"status": "FAILED", "error": "quota exceeded"}),
                stderr="",
            ),
            "quota exceeded",
        ),
        (
            SubprocessResult(
                returncode=0,
                stdout=json.dumps({"status": "SUCCESS"}),
                stderr="",
            ),
            "structured_output",
        ),
        (
            SubprocessResult(
                returncode=0,
                stdout=json.dumps(
                    {
                        "status": "SUCCESS",
                        "structured_output": {
                            "work_date": "2026-12-31",
                            "kehadiran": "Hadir",
                            # missing aktivitas, pembelajaran, kendala
                        },
                    }
                ),
                stderr="",
            ),
            "LogEntryDraft",
        ),
    ],
)
def test_agy_cli_model_client_fails_closed_on_invalid_output(
    result: SubprocessResult,
    expected_fragment: str,
) -> None:
    """Exit code non-zero, JSON rusak, status non-SUCCESS, atau skema salah gagal secara fail-closed."""

    client = AgyCliModelClient(
        executable_path="C:\\agy\\bin\\agy.exe",
        runner=_static_runner(result),
    )
    with pytest.raises(AgyCliError) as exc_info:
        client.generate(system_prompt="sys", user_payload="usr", schema=LogEntryDraft)

    assert expected_fragment in str(exc_info.value)
