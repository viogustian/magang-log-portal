export type BridgeAction = "pickFolder" | "openExternalUrl" | "closeApp";

interface BridgeRequestMessage {
  id: string;
  action: BridgeAction;
  payload?: Record<string, unknown>;
}

interface BridgeResponseData {
  id?: string;
  ok?: boolean;
  data?: unknown;
  error?: string;
}

interface BridgeMessageEvent {
  data: unknown;
}

export interface WebViewHostBridge {
  postMessage(message: BridgeRequestMessage): void;
  addEventListener(type: "message", listener: (event: BridgeMessageEvent) => void): void;
  removeEventListener(type: "message", listener: (event: BridgeMessageEvent) => void): void;
}

declare global {
  interface Window {
    chrome?: {
      webview?: WebViewHostBridge;
    };
  }
}

const DEFAULT_BRIDGE_TIMEOUT_MS = 120_000;
let requestCounter = 0;

function getHostBridge(): WebViewHostBridge | null {
  if (typeof window === "undefined") {
    return null;
  }
  const webview = window.chrome?.webview;
  if (
    webview &&
    typeof webview.postMessage === "function" &&
    typeof webview.addEventListener === "function" &&
    typeof webview.removeEventListener === "function"
  ) {
    return webview;
  }
  return null;
}

export function isWebViewBridgeAvailable(): boolean {
  return getHostBridge() !== null;
}

function validateExternalUrl(rawUrl: string): string | null {
  const trimmed = rawUrl.trim();
  if (!trimmed) {
    return null;
  }
  try {
    const parsed = new URL(trimmed);
    if (parsed.protocol !== "https:" && parsed.protocol !== "http:") {
      return null;
    }
    return parsed.toString();
  } catch {
    return null;
  }
}

function parseResponseData(raw: unknown): BridgeResponseData | null {
  if (typeof raw === "string") {
    try {
      const parsed: unknown = JSON.parse(raw);
      return typeof parsed === "object" && parsed !== null ? (parsed as BridgeResponseData) : null;
    } catch {
      return null;
    }
  }
  return typeof raw === "object" && raw !== null ? (raw as BridgeResponseData) : null;
}

function invokeHost<T>(
  action: BridgeAction,
  payload?: Record<string, unknown>,
  timeoutMs: number = DEFAULT_BRIDGE_TIMEOUT_MS,
): Promise<T> {
  const bridge = getHostBridge();
  if (!bridge) {
    return Promise.reject(new Error("Bridge desktop tidak tersedia."));
  }

  requestCounter += 1;
  const id = `ml-${Date.now()}-${requestCounter}`;

  return new Promise<T>((resolve, reject) => {
    const timer = window.setTimeout(() => {
      bridge.removeEventListener("message", handleMessage);
      reject(new Error(`Permintaan desktop (${action}) melewati batas waktu.`));
    }, timeoutMs);

    const handleMessage = (event: BridgeMessageEvent): void => {
      const response = parseResponseData(event.data);
      if (!response || response.id !== id) {
        return;
      }
      window.clearTimeout(timer);
      bridge.removeEventListener("message", handleMessage);

      if (response.ok === false) {
        reject(new Error(response.error || `Aksi desktop (${action}) gagal.`));
        return;
      }
      resolve(response.data as T);
    };

    bridge.addEventListener("message", handleMessage);
    bridge.postMessage({ id, action, payload });
  });
}

export async function pickFolder(): Promise<string | null> {
  if (!isWebViewBridgeAvailable()) {
    return null;
  }
  const result = await invokeHost<{ path?: string | null }>("pickFolder");
  if (!result || typeof result.path !== "string") {
    return null;
  }
  const cleaned = result.path.trim();
  return cleaned.length > 0 ? cleaned : null;
}

export async function openExternalUrl(rawUrl: string): Promise<boolean> {
  const safeUrl = validateExternalUrl(rawUrl);
  if (!safeUrl) {
    return false;
  }

  if (isWebViewBridgeAvailable()) {
    const result = await invokeHost<{ opened?: boolean }>("openExternalUrl", { url: safeUrl }, 15_000);
    return result?.opened !== false;
  }

  if (typeof window !== "undefined" && typeof window.open === "function") {
    window.open(safeUrl, "_blank", "noopener,noreferrer");
    return true;
  }
  return false;
}

export async function closeApp(): Promise<boolean> {
  if (!isWebViewBridgeAvailable()) {
    return false;
  }
  await invokeHost<{ closed?: boolean }>("closeApp", undefined, 5_000);
  return true;
}
