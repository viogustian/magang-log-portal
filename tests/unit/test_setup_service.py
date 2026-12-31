"""Unit tests for SetupWizard service helpers: preset matching, agy CLI, requirements, and scheduler."""

import subprocess
from pathlib import Path
from unittest.mock import MagicMock, patch

import pytest

from magang_log.drafter.agy_cli import AGY_INSTALL_COMMAND, AgyCliStatus
from magang_log.server.services.setup_service import (
    WizardProgressState,
    check_requirement_status,
    find_closest_preset,
    inspect_scheduler_status,
    launch_agy_login,
    load_wizard_progress,
    predict_work_profile,
    register_task_scheduler,
    save_wizard_progress,
    scan_system_requirements,
    unregister_task_scheduler,
    validate_folder_paths,
)
from magang_log.workprofile import ApplicationConfig, WorkProfile


def test_find_closest_preset_matches_designer() -> None:
    presets = [
        WorkProfile(
            profile_name="Software Engineer",
            natural_description="Coding in Python and Git.",
            applications=[ApplicationConfig(name="VS Code", process_names=["Code.exe"])],
            browser_domains=["github.com"],
        ),
        WorkProfile(
            profile_name="UI/UX Designer",
            natural_description="Perancangan wireframe dan visual mockup di Figma.",
            applications=[ApplicationConfig(name="Figma", process_names=["Figma.exe"])],
            browser_domains=["figma.com"],
        ),
    ]

    match = find_closest_preset("Saya mendesain mockup aplikasi dan wireframe di figma", presets)
    assert match.profile_name == "UI/UX Designer"


def test_find_closest_preset_fallback_to_default_when_empty() -> None:
    presets = [
        WorkProfile(
            profile_name="Software Engineer",
            natural_description="Coding in Python.",
        ),
        WorkProfile(
            profile_name="UI/UX Designer",
            natural_description="Designing mockups.",
        ),
    ]
    match = find_closest_preset("", presets)
    assert match.profile_name == "Software Engineer"


def test_predict_work_profile_agy_success() -> None:
    mock_profile = WorkProfile(
        profile_name="AI Engineer",
        natural_description="Model fine-tuning and evaluation.",
        applications=[ApplicationConfig(name="VS Code", process_names=["Code.exe"])],
    )

    with patch(
        "magang_log.server.services.setup_service.call_agy_for_profile",
        return_value=mock_profile,
    ):
        result = predict_work_profile("Developing neural networks", model="", timeout_seconds=60)
        assert result.source == "agy"
        assert result.profile.profile_name == "AI Engineer"


def test_predict_work_profile_fallback_when_agy_fails() -> None:
    with patch(
        "magang_log.server.services.setup_service.call_agy_for_profile",
        side_effect=RuntimeError("agy unavailable"),
    ):
        result = predict_work_profile("Coding and debugging in python", model="", timeout_seconds=60)
        assert result.source == "preset_fallback"
        assert result.profile.profile_name == "Software Engineer"


def test_launch_agy_login_missing_binary() -> None:
    res = launch_agy_login(exe_resolver=lambda: None)
    assert res.success is False
    assert res.authenticated is False
    assert AGY_INSTALL_COMMAND in res.message


def test_launch_agy_login_guards_duplicate_concurrent_process() -> None:
    import magang_log.server.services.setup_service as setup_svc

    running_proc = MagicMock()
    running_proc.poll.return_value = None
    ready_status = AgyCliStatus(
        installed=True,
        version="1.6.6",
        executable_path="C:\\agy\\bin\\agy.exe",
        authenticated=False,
        account=None,
        status="not_authenticated",
        message="Belum login.",
    )

    popen_spy = MagicMock()
    with patch.object(setup_svc, "_ACTIVE_AGY_LOGIN_PROC", running_proc):
        res = launch_agy_login(
            exe_resolver=lambda: "C:\\agy\\bin\\agy.exe",
            status_fn=lambda: ready_status,
            popen_fn=popen_spy,
        )

    assert res.success is False
    assert "sedang berjalan" in res.message
    popen_spy.assert_not_called()


def test_launch_agy_login_success_and_timeout_cleanup() -> None:
    proc = MagicMock()
    proc.wait.return_value = 0
    proc.poll.return_value = 0

    ready_status = AgyCliStatus(
        installed=True,
        version="1.6.6",
        executable_path="C:\\agy\\bin\\agy.exe",
        authenticated=True,
        account="intern@example.com",
        status="ready",
        message="Antigravity CLI v1.6.6 siap digunakan sebagai intern@example.com.",
    )

    res = launch_agy_login(
        exe_resolver=lambda: "C:\\agy\\bin\\agy.exe",
        status_fn=lambda: ready_status,
        popen_fn=lambda args, **kwargs: proc,
    )
    assert res.success is True
    assert res.authenticated is True
    assert res.account == "intern@example.com"

    # Timeout case leaves auth false and reports window still open
    import magang_log.server.services.setup_service as setup_svc

    hanging_proc = MagicMock()
    hanging_proc.wait.side_effect = subprocess.TimeoutExpired(cmd=["agy", "login"], timeout=1)
    hanging_proc.poll.return_value = None
    unauth_status = AgyCliStatus(
        installed=True,
        version="1.6.6",
        executable_path="C:\\agy\\bin\\agy.exe",
        authenticated=False,
        account=None,
        status="not_authenticated",
        message="Belum login.",
    )
    try:
        res_timeout = launch_agy_login(
            timeout_seconds=1,
            exe_resolver=lambda: "C:\\agy\\bin\\agy.exe",
            status_fn=lambda: unauth_status,
            popen_fn=lambda args, **kwargs: hanging_proc,
        )
        assert res_timeout.success is False
        assert res_timeout.authenticated is False
        assert "batas tunggu" in res_timeout.message
    finally:
        setup_svc._ACTIVE_AGY_LOGIN_PROC = None


def test_check_requirement_status_specifiers() -> None:
    assert check_requirement_status(">=3.12", "3.14.8") == "ok"
    assert check_requirement_status(">=3.12", "3.11.0") == "version_mismatch"
    assert check_requirement_status(">=3.12", None) == "missing"
    assert check_requirement_status(">=1.40", "1.42.0") == "ok"
    assert check_requirement_status(">=1.40", "1.39.0") == "version_mismatch"
    assert check_requirement_status("", "1.0.0") == "ok"


def test_scan_system_requirements_custom_root(tmp_path: Path) -> None:
    pyproject = tmp_path / "pyproject.toml"
    pyproject.write_text(
        """
[project]
name = "dummy-app"
version = "0.1.0"
requires-python = ">=3.12"
dependencies = [
    "playwright>=1.40",
]
""",
        encoding="utf-8",
    )

    items = scan_system_requirements(root_path=tmp_path)
    assert len(items) >= 2
    names = {i.name for i in items}
    assert "Python" in names
    assert "Playwright" in names
    assert "Antigravity CLI (agy)" in names

    # Standalone/frozen mode omits dev-only .NET SDK check
    (tmp_path / "desktop").mkdir()
    with patch("sys.frozen", True, create=True):
        frozen_items = scan_system_requirements(root_path=tmp_path)
    frozen_names = {i.name for i in frozen_items}
    assert "Antigravity CLI (agy)" in frozen_names
    assert ".NET SDK" not in frozen_names

    py_item = next(i for i in items if i.name == "Python")
    assert py_item.min_version == ">=3.12"
    assert py_item.guidance.download_url.startswith("http")


def test_validate_folder_paths_unit(tmp_path: Path) -> None:
    folder_ok = tmp_path / "project_a"
    folder_ok.mkdir()
    (folder_ok / ".git").mkdir()

    results = validate_folder_paths([str(folder_ok), str(tmp_path / "absent")])
    assert len(results) == 2
    assert results[0].exists is True
    assert results[0].is_git is True
    assert results[1].exists is False
    assert results[1].error == "Folder tidak ditemukan"


def test_wizard_progress_persistence_unit(tmp_path: Path) -> None:
    target_yaml = tmp_path / "wizard-progress.yaml"

    # Default when not exists
    initial = load_wizard_progress(target_yaml)
    assert initial.current_step == 0
    assert initial.completed_steps == []

    # Save
    state = WizardProgressState(
        current_step=3,
        completed_steps=[0, 1, 2],
        step_data={"role": "UI/UX Designer", "git_intensity": "jarang"},
    )
    res = save_wizard_progress(state, target_path=target_yaml)
    assert res["success"] is True

    # Load again
    loaded = load_wizard_progress(target_yaml)
    assert loaded.current_step == 3
    assert loaded.completed_steps == [0, 1, 2]
    assert loaded.step_data["role"] == "UI/UX Designer"


def test_register_task_scheduler_service_validation() -> None:
    # Invalid review_time format
    with pytest.raises(ValueError, match="Invalid review_time format"):
        register_task_scheduler(review_time="invalid", resume_time="20:00")

    # Invalid resume_time format
    with pytest.raises(ValueError, match="Invalid resume_time format"):
        register_task_scheduler(review_time="16:30", resume_time="99:99")

    # Success invocation with mocked subprocess
    mock_res = MagicMock()
    mock_res.returncode = 0
    mock_res.stdout = "OK"
    mock_res.stderr = ""
    with patch("subprocess.run", return_value=mock_res):
        res = register_task_scheduler(
            review_time="16:45",
            resume_time="20:15",
            task_prefix="MagangLogTest",
        )
        assert res["success"] is True
        assert res["review_time"] == "16:45"
        assert res["resume_time"] == "20:15"


def test_inspect_scheduler_status_service_parsing() -> None:
    # 1. Both registered
    def fake_subprocess_run(cmd: list[str], **kwargs: object) -> MagicMock:
        res = MagicMock()
        task_name = cmd[3] if len(cmd) > 3 else ""
        if "Review" in task_name:
            res.returncode = 0
            res.stdout = "TaskName: MagangLog-Review\nStart Time: 16:30:00\nScheduled Task State: Enabled\n"
        elif "Resume" in task_name:
            res.returncode = 0
            res.stdout = "TaskName: MagangLog-Resume\nStart Time: 20:00:00\nScheduled Task State: Enabled\n"
        else:
            res.returncode = 1
            res.stdout = ""
        return res

    with patch("subprocess.run", side_effect=fake_subprocess_run):
        status = inspect_scheduler_status(task_prefix="MagangLog")
        assert status["status"] == "registered"
        assert status["is_registered"] is True
        assert status["review_time"] == "16:30"
        assert status["resume_time"] == "20:00"

    # 2. Both unregistered
    mock_fail = MagicMock()
    mock_fail.returncode = 1
    mock_fail.stdout = ""
    with patch("subprocess.run", return_value=mock_fail):
        status = inspect_scheduler_status(task_prefix="MagangLog")
        assert status["status"] == "unregistered"
        assert status["is_registered"] is False


def test_unregister_task_scheduler_service() -> None:
    mock_res = MagicMock()
    mock_res.returncode = 0
    mock_res.stdout = "Success"
    mock_res.stderr = ""
    with patch("subprocess.run", return_value=mock_res):
        res = unregister_task_scheduler(task_prefix="MagangLogTest")
        assert res["success"] is True
        assert "berhasil" in res["message"].lower()


