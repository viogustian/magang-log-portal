export interface SetupStatus {
  configured: boolean;
  config_path: string;
  has_wizard_progress: boolean;
}

export async function fetchSetupStatus(signal?: AbortSignal): Promise<SetupStatus> {
  const response = await fetch("/api/setup/status", {
    method: "GET",
    headers: { Accept: "application/json" },
    signal,
  });

  if (!response.ok) {
    throw new Error(`Server mengembalikan status ${response.status}.`);
  }

  const data = (await response.json()) as Partial<SetupStatus>;
  if (
    typeof data.configured !== "boolean" ||
    typeof data.config_path !== "string" ||
    typeof data.has_wizard_progress !== "boolean"
  ) {
    throw new Error("Format respons status konfigurasi tidak valid.");
  }

  return {
    configured: data.configured,
    config_path: data.config_path,
    has_wizard_progress: data.has_wizard_progress,
  };
}
