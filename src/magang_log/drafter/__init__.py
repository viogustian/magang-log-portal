"""Paket drafter logbook AI: skema LogEntryDraft, protokol ModelClient, dan EvidenceDrafter."""

from __future__ import annotations

from .agy_cli import (
    AGY_INSTALL_COMMAND,
    AUTO_MODEL_OPTION,
    AgyCliError,
    AgyCliModelClient,
    AgyCliStatus,
    AgyExecutionError,
    AgyModelOption,
    AgyModelsResult,
    AgyNotAuthenticatedError,
    AgyNotInstalledError,
    AgyUsage,
    SubprocessResult,
    SubprocessRunner,
    inspect_agy_status,
    list_agy_models,
    resolve_agy_executable,
)
from .client import FakeModelClient, GeminiModelClient, ModelClient
from .engine import EvidenceDrafter
from .models import LogEntryDraft
from .prompts import find_project_root, load_prompt_template
from .stage import DraftingStage, DraftingStageResult, build_feedback_prompt

__all__ = [
    "AGY_INSTALL_COMMAND",
    "AUTO_MODEL_OPTION",
    "AgyCliError",
    "AgyCliModelClient",
    "AgyCliStatus",
    "AgyExecutionError",
    "AgyModelOption",
    "AgyModelsResult",
    "AgyNotAuthenticatedError",
    "AgyNotInstalledError",
    "AgyUsage",
    "DraftingStage",
    "DraftingStageResult",
    "EvidenceDrafter",
    "FakeModelClient",
    "GeminiModelClient",
    "LogEntryDraft",
    "ModelClient",
    "SubprocessResult",
    "SubprocessRunner",
    "build_feedback_prompt",
    "find_project_root",
    "inspect_agy_status",
    "list_agy_models",
    "load_prompt_template",
    "resolve_agy_executable",
]
