// @vitest-environment node
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { describe, expect, it } from "vitest";

const TOKENS_PATH = resolve(import.meta.dirname, "../src/styles/tokens.css");
const BASE_CSS_PATH = resolve(import.meta.dirname, "../src/styles/base.css");

function extractBlock(css: string, headerPattern: RegExp): Record<string, string> {
  const match = headerPattern.exec(css);
  if (!match || match.index === undefined) {
    throw new Error(`Token block not found for pattern: ${headerPattern}`);
  }
  const start = css.indexOf("{", match.index);
  const end = css.indexOf("}", start);
  const body = css.slice(start + 1, end);

  const tokens: Record<string, string> = {};
  const varRegex = /(--[a-z0-9-]+)\s*:\s*([^;]+);/gi;
  for (const m of body.matchAll(varRegex)) {
    tokens[m[1]] = m[2].trim();
  }
  return tokens;
}

function relativeLuminance(hex: string): number {
  const clean = hex.replace("#", "");
  if (clean.length !== 6) {
    throw new Error(`Expected 6-digit hex color, received: ${hex}`);
  }
  const channels = [0, 2, 4].map((offset) => {
    const value = Number.parseInt(clean.slice(offset, offset + 2), 16) / 255;
    return value <= 0.03928 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * channels[0] + 0.7152 * channels[1] + 0.0722 * channels[2];
}

function contrastRatio(fgHex: string, bgHex: string): number {
  const l1 = relativeLuminance(fgHex);
  const l2 = relativeLuminance(bgHex);
  const lighter = Math.max(l1, l2);
  const darker = Math.min(l1, l2);
  return (lighter + 0.05) / (darker + 0.05);
}

const REQUIRED_AA_PAIRS: ReadonlyArray<readonly [string, string]> = [
  ["--ink-primary", "--bg-canvas"],
  ["--ink-primary", "--bg-surface"],
  ["--ink-primary", "--bg-subtle"],
  ["--ink-secondary", "--bg-canvas"],
  ["--ink-secondary", "--bg-surface"],
  ["--ink-secondary", "--bg-subtle"],
  ["--ink-muted", "--bg-canvas"],
  ["--ink-muted", "--bg-surface"],
  ["--ink-muted", "--bg-subtle"],
  ["--navy", "--bg-canvas"],
  ["--navy", "--bg-surface"],
  ["--navy", "--navy-soft"],
  ["--navy-ink", "--navy"],
  ["--navy-ink", "--navy-hover"],
  ["--teal-ink", "--teal"],
  ["--teal-ink", "--teal-hover"],
  ["--status-success-ink", "--status-success-bg"],
  ["--status-info-ink", "--status-info-bg"],
  ["--status-warn-ink", "--status-warn-bg"],
  ["--status-danger-ink", "--status-danger-bg"],
  ["--status-neutral-ink", "--status-neutral-bg"],
];

describe("Editorial Workbench design tokens and WCAG AA contrast", () => {
  const tokensCss = readFileSync(TOKENS_PATH, "utf-8");
  const light = extractBlock(tokensCss, /:root,\s*\[data-theme="light"\]/);
  const dark = extractBlock(tokensCss, /\[data-theme="dark"\]/);

  it("defines matching color-scheme declarations for light and dark modes", () => {
    expect(tokensCss).toMatch(/color-scheme:\s*light/);
    expect(tokensCss).toMatch(/color-scheme:\s*dark/);
  });

  it("passes WCAG AA (>= 4.5:1) for all Editorial Light color pairs", () => {
    for (const [fg, bg] of REQUIRED_AA_PAIRS) {
      expect(light[fg], `Missing light token ${fg}`).toBeDefined();
      expect(light[bg], `Missing light token ${bg}`).toBeDefined();
      const ratio = contrastRatio(light[fg], light[bg]);
      expect(ratio, `Light ${fg} (${light[fg]}) on ${bg} (${light[bg]}) = ${ratio.toFixed(2)}:1`).toBeGreaterThanOrEqual(4.5);
    }
  });

  it("passes WCAG AA (>= 4.5:1) for all Editorial Dark color pairs", () => {
    for (const [fg, bg] of REQUIRED_AA_PAIRS) {
      expect(dark[fg], `Missing dark token ${fg}`).toBeDefined();
      expect(dark[bg], `Missing dark token ${bg}`).toBeDefined();
      const ratio = contrastRatio(dark[fg], dark[bg]);
      expect(ratio, `Dark ${fg} (${dark[fg]}) on ${bg} (${dark[bg]}) = ${ratio.toFixed(2)}:1`).toBeGreaterThanOrEqual(4.5);
    }
  });

  it("enforces base accessibility affordances and reduced motion support", () => {
    const baseCss = readFileSync(BASE_CSS_PATH, "utf-8");
    expect(baseCss).toContain("cursor: pointer;");
    expect(baseCss).toContain("cursor: not-allowed;");
    expect(baseCss).toContain(":focus-visible");
    expect(baseCss).toContain("outline: 2px solid var(--navy);");
    expect(baseCss).toContain("@media (prefers-reduced-motion: reduce)");
  });
});
