"""Automated contract and compiler checks for the mandatory agy CLI gate in installer.iss."""

from __future__ import annotations

import os
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

import pytest

from magang_log.drafter.agy_cli import AGY_INSTALL_COMMAND

REPO_ROOT = Path(__file__).resolve().parents[2]
INSTALLER_ISS = REPO_ROOT / "installer.iss"


def _find_iscc() -> str | None:
    if sys.platform != "win32":
        return None
    candidates = [
        r"C:\Program Files\Inno Setup 7\ISCC.exe",
        r"C:\Program Files (x86)\Inno Setup 7\ISCC.exe",
        os.path.expandvars(r"%LOCALAPPDATA%\Programs\Inno Setup 7\ISCC.exe"),
        r"C:\Program Files\Inno Setup 6\ISCC.exe",
        r"C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
        shutil.which("iscc") or "",
    ]
    for candidate in candidates:
        if candidate and Path(candidate).is_file():
            return candidate
    return None


def _extract_code_section(iss_text: str) -> str:
    match = re.search(r"^\[Code\]\s*$(.*)", iss_text, flags=re.MULTILINE | re.DOTALL)
    assert match is not None, "installer.iss must define a [Code] section."
    return match.group(1)


def test_installer_iss_exists() -> None:
    assert INSTALLER_ISS.is_file(), f"Missing {INSTALLER_ISS}"


def test_installer_detects_agy_with_env_expansion_and_quote_stripping() -> None:
    code = _extract_code_section(INSTALLER_ISS.read_text(encoding="utf-8"))

    assert "ExpandEnvironmentStringsW@kernel32.dll stdcall" in code
    assert "ExpandEnvString(RawPath)" in code
    assert "ExpandConstant(UserPath)" not in code
    assert "{localappdata}" in code
    assert r"agy\bin\agy.exe" in code
    assert "GetEnv('PATH')" in code
    assert "RegQueryStringValue(HKCU, 'Environment', 'Path'" in code
    assert "SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Environment" in code
    assert "Segment[1] = '\"'" in code


def test_installer_uses_official_install_command_and_original_user_powershell() -> None:
    iss_text = INSTALLER_ISS.read_text(encoding="utf-8")
    code = _extract_code_section(iss_text)

    assert "PrivilegesRequired=lowest" in iss_text
    assert AGY_INSTALL_COMMAND in code
    assert r"{sys}\WindowsPowerShell\v1.0\powershell.exe" in code
    assert "ExecAsOriginalUser(" in code
    assert "-NoProfile -ExecutionPolicy Bypass -Command" in code
    assert "ewWaitUntilTerminated" in code
    assert "IsAgyInstalled()" in code
    assert "ExitCode <> 0" in code


def test_installer_interactive_decline_and_failure_abort_cleanly() -> None:
    code = _extract_code_section(INSTALLER_ISS.read_text(encoding="utf-8"))

    assert "function InitializeSetup(): Boolean;" in code
    assert "SuppressibleMsgBox(" in code
    assert "mbConfirmation" in code
    assert "MB_YESNO" in code
    assert "IDNO" in code
    assert "Choice <> IDYES" in code
    assert "ManualAgyGuidance()" in code
    assert "mbError" in code
    assert code.count("Result := False;") >= 3


def test_installer_silent_mode_aborts_before_any_dialog() -> None:
    code = _extract_code_section(INSTALLER_ISS.read_text(encoding="utf-8"))
    init_body = code.split("function InitializeSetup(): Boolean;", maxsplit=1)[1]

    silent_idx = init_body.index("WizardSilent()")
    first_dialog_idx = init_body.index("SuppressibleMsgBox(")
    assert silent_idx < first_dialog_idx
    silent_slice = init_body[silent_idx:first_dialog_idx]
    assert "Result := False;" in silent_slice
    assert "Exit;" in silent_slice


def test_installer_does_not_run_agy_login() -> None:
    assert "agy login" not in INSTALLER_ISS.read_text(encoding="utf-8").lower()


def test_installer_code_section_compiles_with_iscc() -> None:
    iscc = _find_iscc()
    if not iscc:
        pytest.skip("Inno Setup compiler (ISCC.exe) is not installed on this host.")

    code = _extract_code_section(INSTALLER_ISS.read_text(encoding="utf-8"))
    with tempfile.TemporaryDirectory() as tmpdir:
        harness = Path(tmpdir) / "gate_harness.iss"
        harness.write_text(
            "[Setup]\n"
            "AppName=MagangLog Gate Check\n"
            "AppVersion=2.0.0\n"
            "DefaultDirName={autopf}\\MagangLogGateCheck\n"
            "ArchitecturesAllowed=x64compatible\n"
            "ArchitecturesInstallIn64BitMode=x64compatible\n"
            "PrivilegesRequired=lowest\n"
            "PrivilegesRequiredOverridesAllowed=dialog\n"
            "Output=no\n"
            "\n"
            "[Code]\n"
            + code,
            encoding="utf-8",
        )
        res = subprocess.run(
            [iscc, "/Q", str(harness)],
            capture_output=True,
            text=True,
            check=False,
            timeout=60,
        )
        assert res.returncode == 0, f"ISCC compilation failed:\n{res.stdout}\n{res.stderr}"
