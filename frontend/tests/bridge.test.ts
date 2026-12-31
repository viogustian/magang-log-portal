import { afterEach, describe, expect, it, vi } from "vitest";
import {
  closeApp,
  isWebViewBridgeAvailable,
  openExternalUrl,
  pickFolder,
  type WebViewHostBridge,
} from "../src/lib/bridge";

function installMockWindow(options?: {
  webview?: WebViewHostBridge;
  open?: ReturnType<typeof vi.fn>;
}) {
  const fakeWindow = {
    chrome: options?.webview ? { webview: options.webview } : undefined,
    open: options?.open ?? vi.fn(),
    setTimeout: globalThis.setTimeout.bind(globalThis),
    clearTimeout: globalThis.clearTimeout.bind(globalThis),
  };
  vi.stubGlobal("window", fakeWindow);
  return fakeWindow;
}

function createFakeWebView(handler: (msg: { id: string; action: string; payload?: Record<string, unknown> }) => unknown) {
  const listeners = new Set<(event: { data: unknown }) => void>();
  const posted: Array<{ id: string; action: string; payload?: Record<string, unknown> }> = [];

  const webview: WebViewHostBridge = {
    postMessage(message) {
      posted.push(message);
      const responseData = handler(message);
      queueMicrotask(() => {
        for (const listener of [...listeners]) {
          listener({ data: { id: message.id, ok: true, data: responseData } });
        }
      });
    },
    addEventListener(_type, listener) {
      listeners.add(listener);
    },
    removeEventListener(_type, listener) {
      listeners.delete(listener);
    },
  };

  return { webview, listeners, posted };
}

afterEach(() => {
  vi.unstubAllGlobals();
});

describe("Native WebView2 bridge with browser fallback", () => {
  it("degrades cleanly in a standard browser when WebView2 is absent", async () => {
    const openSpy = vi.fn();
    installMockWindow({ open: openSpy });

    expect(isWebViewBridgeAvailable()).toBe(false);
    expect(await pickFolder()).toBeNull();
    expect(await closeApp()).toBe(false);

    expect(await openExternalUrl("https://github.com/viogustian")).toBe(true);
    expect(openSpy).toHaveBeenCalledWith(
      "https://github.com/viogustian",
      "_blank",
      "noopener,noreferrer",
    );

    expect(await openExternalUrl("javascript:alert(1)")).toBe(false);
    expect(openSpy).toHaveBeenCalledTimes(1);
  });

  it("invokes window.chrome.webview actions and cleans up listeners", async () => {
    const { webview, listeners, posted } = createFakeWebView((msg) => {
      if (msg.action === "pickFolder") {
        return { path: "C:\\Projects\\magang-log" };
      }
      if (msg.action === "openExternalUrl") {
        return { opened: true };
      }
      return { closed: true };
    });

    installMockWindow({ webview });

    expect(isWebViewBridgeAvailable()).toBe(true);
    expect(await pickFolder()).toBe("C:\\Projects\\magang-log");
    expect(await openExternalUrl("https://monev.maganghub.kemnaker.go.id")).toBe(true);
    expect(await openExternalUrl("file:///C:/Windows/System32/cmd.exe")).toBe(false);
    expect(await closeApp()).toBe(true);

    expect(posted.map((item) => item.action)).toEqual([
      "pickFolder",
      "openExternalUrl",
      "closeApp",
    ]);
    expect(listeners.size).toBe(0);
  });
});
