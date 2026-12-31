import logging
from pathlib import Path

import pytest
from pydantic import ValidationError

from magang_log.settings import (
    AppConfig,
    AppSourceSettings,
    ConfigurationError,
    LLMSettings,
    load_config,
    normalize_workdays,
)


def test_default_config() -> None:
    cfg = AppConfig()
    assert cfg.timezone == "Asia/Jakarta"
    assert cfg.workdays == ["mon", "tue", "wed", "thu", "fri"]
    assert cfg.portal.headless is True
    assert cfg.rules.min_chars == 100
    assert cfg.rules.max_chars == 5000
    assert cfg.review.mode == "review"
    assert cfg.llm.provider == "agy"
    assert cfg.llm.model == ""
    assert cfg.llm.timeout_seconds == 120
    assert cfg.llm.max_input_tokens == 6000
    assert cfg.llm.daily_token_budget == 20000
    assert not hasattr(cfg.llm, "temperature")
    assert cfg.sources.git.enabled is True
    assert cfg.sources.notes.enabled is True
    assert cfg.sources.browser.enabled is False


def test_load_valid_yaml(tmp_path: Path) -> None:
    config_file = tmp_path / "config.yaml"
    config_file.write_text(
        """
timezone: Asia/Jakarta
workdays: [mon, tue, wed, thu, fri]
portal:
  base_url: "https://monev.maganghub.kemnaker.go.id/dashboard/riwayat"
  auth_state: "data/auth/state.json"
  headless: false
rules:
  min_chars: 120
  max_chars: 4000
review:
  mode: review
llm:
  provider: agy
  model: "gemini-4-neon-high"
  timeout_seconds: 90
  max_input_tokens: 5000
  daily_token_budget: 15000
sources:
  git:
    enabled: true
    repos: ["~/Projek/my-repo", "relative/repo"]
    include_diff: true
    send_to_llm: [commit_message]
  notes:
    enabled: true
  browser:
    enabled: false
    allow_domains: ["github.com"]
    send_to_llm: [title]
notify:
  channels: [toast]
retention_days:
  evidence: 7
  artifacts: 14
""",
        encoding="utf-8",
    )

    cfg = load_config(config_file, root_dir=tmp_path)
    assert cfg.portal.headless is False
    assert cfg.rules.min_chars == 120
    assert cfg.llm.provider == "agy"
    assert cfg.llm.model == "gemini-4-neon-high"
    assert cfg.llm.timeout_seconds == 90
    assert cfg.sources.git.include_diff is True
    assert cfg.retention_days.evidence == 7
    # Path evaluation checks
    assert cfg.portal.auth_state == tmp_path / "data/auth/state.json"
    assert cfg.sources.git.repos[0] == str(Path("~/Projek/my-repo").expanduser())
    assert cfg.sources.git.repos[1] == str((tmp_path / "relative/repo").resolve())


def test_reject_unknown_root_keys(tmp_path: Path) -> None:
    config_file = tmp_path / "config.yaml"
    config_file.write_text(
        """
auto_update_logbook: true
workdays: [mon, tue, wed, thu, fri]
""",
        encoding="utf-8",
    )

    with pytest.raises(ConfigurationError) as exc_info:
        load_config(config_file, root_dir=tmp_path)
    assert "auto_update_logbook" in str(exc_info.value)


def test_reject_unknown_nested_keys(tmp_path: Path) -> None:
    config_file = tmp_path / "config.yaml"
    config_file.write_text(
        """
sources:
  browser:
    enabled: false
    browsers: ["chrome"]
""",
        encoding="utf-8",
    )

    with pytest.raises(ConfigurationError) as exc_info:
        load_config(config_file, root_dir=tmp_path)
    assert "browsers" in str(exc_info.value)


def test_normalize_workdays() -> None:
    assert normalize_workdays(["Mon", "tue", "WED", "thu", "fri"]) == {0, 1, 2, 3, 4}
    assert normalize_workdays(["Senin", "selasa", "Rabu", "Kamis", "Jumat"]) == {0, 1, 2, 3, 4}
    assert normalize_workdays(["mon", "sat"]) == {0, 5}

    with pytest.raises(ValueError, match="Invalid workday name"):
        normalize_workdays(["funday"])


def test_app_source_settings_defaults() -> None:
    app_cfg = AppSourceSettings()
    assert app_cfg.enabled is True
    assert app_cfg.work_profile is None
    assert app_cfg.recent_dir is None
    # Default recent dir resolves to a Path
    assert isinstance(app_cfg.get_recent_dir(), Path)


def test_app_config_with_sources_app(tmp_path: Path) -> None:
    config_file = tmp_path / "config.yaml"
    config_file.write_text(
        """
sources:
  app:
    enabled: true
    recent_dir: "custom/recent"
    work_profile:
      profile_name: "Data Analyst"
      applications:
        - name: "Power BI Desktop"
          process_names: ["PBIDesktop.exe"]
          file_extensions: [".pbix"]
      browser_domains: ["app.powerbi.com"]
""",
        encoding="utf-8",
    )

    cfg = load_config(config_file, root_dir=tmp_path)
    assert cfg.sources.app.enabled is True
    assert cfg.sources.app.recent_dir == (tmp_path / "custom/recent").resolve()
    assert cfg.sources.app.work_profile is not None
    assert cfg.sources.app.work_profile.profile_name == "Data Analyst"
    assert cfg.sources.app.work_profile.browser_domains == ["app.powerbi.com"]


def test_reject_unknown_keys_in_sources_app(tmp_path: Path) -> None:
    config_file = tmp_path / "config.yaml"
    config_file.write_text(
        """
sources:
  app:
    enabled: true
    unrecognized_property: "invalid"
""",
        encoding="utf-8",
    )

    with pytest.raises(ConfigurationError) as exc_info:
        load_config(config_file, root_dir=tmp_path)
    assert "sources.app.unrecognized_property" in str(exc_info.value)


def test_app_config_with_disabled_sources_app(tmp_path: Path) -> None:
    config_file = tmp_path / "config.yaml"
    config_file.write_text(
        """
sources:
  app:
    enabled: false
""",
        encoding="utf-8",
    )

    cfg = load_config(config_file, root_dir=tmp_path)
    assert cfg.sources.app.enabled is False
    assert cfg.sources.app.work_profile is None
    assert cfg.sources.app.recent_dir is None


def test_llm_settings_validation_rules() -> None:
    with pytest.raises(ValidationError):
        LLMSettings(timeout_seconds=0)
    with pytest.raises(ValidationError):
        LLMSettings(timeout_seconds=-10)
    with pytest.raises(ValidationError):
        LLMSettings(provider="gemini")  # type: ignore[arg-type]
    with pytest.raises(ValidationError):
        LLMSettings(temperature=0.2)  # type: ignore[call-arg]


@pytest.mark.parametrize(
    "legacy_model",
    [
        "gemini-3.5-flash",
        "gemini-2.5-flash",
        "gemini-2.5-flash-lite",
        "gemini-2.0-flash",
        "gemini-2.0-flash-exp",
        "gemini-1.5-flash",
        "gemini-flash-latest",
        "gemini-3.7-flash",
        "gemini-3.6-flash",
        "gemini-3.8-flash",
        "gemini-3.1-flash-lite",
        "models/gemini-2.5-flash",
        "gemini-2.5-pro",
        "gemini-1.5-pro",
        "gemini-pro-latest",
    ],
)
def test_load_config_normalizes_legacy_gemini_llm_settings_with_warning(
    tmp_path: Path,
    caplog: pytest.LogCaptureFixture,
    legacy_model: str,
) -> None:
    config_file = tmp_path / "config.yaml"
    config_file.write_text(
        f"""
llm:
  provider: Gemini
  model: "{legacy_model}"
  temperature: 0.3
  max_input_tokens: 4500
  daily_token_budget: 12000
""",
        encoding="utf-8",
    )

    with caplog.at_level(logging.WARNING, logger="magang_log.settings"):
        cfg = load_config(config_file, root_dir=tmp_path)

    assert cfg.llm.provider == "agy"
    assert cfg.llm.model == ""
    assert cfg.llm.timeout_seconds == 120
    assert cfg.llm.max_input_tokens == 4500
    assert cfg.llm.daily_token_budget == 12000
    assert not hasattr(cfg.llm, "temperature")

    warnings_text = "\n".join(rec.getMessage() for rec in caplog.records)
    assert "provider" in warnings_text.lower()
    assert legacy_model in warnings_text
    assert "temperature" in warnings_text.lower()


def test_load_config_preserves_valid_agy_model_without_warning(
    tmp_path: Path,
    caplog: pytest.LogCaptureFixture,
) -> None:
    config_file = tmp_path / "config.yaml"
    config_file.write_text(
        """
llm:
  provider: agy
  model: "claude-sonnet-5-5-medium"
""",
        encoding="utf-8",
    )

    with caplog.at_level(logging.WARNING, logger="magang_log.settings"):
        cfg = load_config(config_file, root_dir=tmp_path)

    assert cfg.llm.provider == "agy"
    assert cfg.llm.model == "claude-sonnet-5-5-medium"
    assert cfg.llm.timeout_seconds == 120
    assert caplog.records == []


def test_load_config_rejects_unknown_llm_keys_and_invalid_provider(tmp_path: Path) -> None:
    typo_file = tmp_path / "typo.yaml"
    typo_file.write_text(
        """
llm:
  provider: agy
  temperatuer: 0.2
""",
        encoding="utf-8",
    )
    with pytest.raises(ConfigurationError) as exc_typo:
        load_config(typo_file, root_dir=tmp_path)
    assert "llm.temperatuer" in str(exc_typo.value)

    bad_provider_file = tmp_path / "provider.yaml"
    bad_provider_file.write_text(
        """
llm:
  provider: openai
""",
        encoding="utf-8",
    )
    with pytest.raises(ConfigurationError) as exc_provider:
        load_config(bad_provider_file, root_dir=tmp_path)
    assert "llm.provider" in str(exc_provider.value)


def test_llm_settings_normalizes_legacy_gemini_model_and_keeps_agy_models() -> None:
    assert LLMSettings(provider="agy", model="gemini-3.6-flash").model == ""
    assert LLMSettings(provider="agy", model="models/gemini-3.5-flash").model == ""
    assert LLMSettings(provider="agy", model="gemini-3.1-flash-lite").model == ""
    assert LLMSettings(provider="agy", model="gemini-4-neon-high").model == "gemini-4-neon-high"
    assert LLMSettings(provider="agy", model="gemini-helium-high").model == "gemini-helium-high"
    assert LLMSettings(provider="agy", model="gemini-pro-orchestrator").model == "gemini-pro-orchestrator"
    assert LLMSettings(provider="agy", model="claude-sonnet-5-5-medium").model == "claude-sonnet-5-5-medium"


def test_config_example_yaml_uses_clean_agy_defaults() -> None:
    example_path = Path(__file__).resolve().parents[2] / "config" / "config.example.yaml"
    raw = example_path.read_text(encoding="utf-8")
    assert "gemini" not in raw.lower()
    assert "ai studio" not in raw.lower()
    assert "temperature" not in raw.lower()

    cfg = load_config(example_path, root_dir=example_path.parents[1])
    assert cfg.llm.provider == "agy"
    assert cfg.llm.model == ""
    assert cfg.llm.timeout_seconds == 120


