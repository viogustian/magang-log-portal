// @vitest-environment node
import { readdirSync, readFileSync, statSync } from "node:fs";
import { extname, join, resolve } from "node:path";
import { describe, expect, it } from "vitest";

const FRONTEND_ROOT = resolve(import.meta.dirname, "..");
const SRC_ROOT = resolve(FRONTEND_ROOT, "src");
const INDEX_HTML = resolve(FRONTEND_ROOT, "index.html");
const PACKAGE_JSON = resolve(FRONTEND_ROOT, "package.json");

const ALLOWED_EXTENSIONS = new Set([".ts", ".tsx", ".css", ".html"]);

function collectFiles(dir: string): string[] {
  const entries = readdirSync(dir);
  const files: string[] = [];
  for (const entry of entries) {
    const full = join(dir, entry);
    const stat = statSync(full);
    if (stat.isDirectory()) {
      files.push(...collectFiles(full));
    } else if (ALLOWED_EXTENSIONS.has(extname(full))) {
      files.push(full);
    }
  }
  return files;
}

const SOURCE_FILES = [INDEX_HTML, ...collectFiles(SRC_ROOT)];

const EM_DASH = "\u2014";
const EMOJI_PATTERN = /\p{Extended_Pictographic}/u;
const LEAKED_YAML_KEYS = [
  "sources.git.enabled",
  "scheduler.enabled",
  "notify.channels",
];
const KAMU_PATTERN = /\bkamu\b/i;
const EXTERNAL_CDN_PATTERN = /(fonts\.googleapis\.com|fonts\.gstatic\.com|cdn\.jsdelivr\.net|unpkg\.com)/i;
const FORBIDDEN_TEMPLATE_PACKAGES = [
  "@mantine/",
  "@mui/",
  "antd",
  "@chakra-ui/",
  "lucide-react",
];

describe("Anti-slop static guardrails for frontend source", () => {
  it("contains zero em dashes in frontend source and HTML", () => {
    const offenders = SOURCE_FILES.filter((file) =>
      readFileSync(file, "utf-8").includes(EM_DASH),
    );
    expect(offenders).toEqual([]);
  });

  it("contains zero decorative emojis in frontend source and HTML", () => {
    const offenders = SOURCE_FILES.filter((file) =>
      EMOJI_PATTERN.test(readFileSync(file, "utf-8")),
    );
    expect(offenders).toEqual([]);
  });

  it("contains zero leaked internal YAML keys in frontend source and HTML", () => {
    const offenders: string[] = [];
    for (const file of SOURCE_FILES) {
      const content = readFileSync(file, "utf-8");
      for (const key of LEAKED_YAML_KEYS) {
        if (content.includes(key)) {
          offenders.push(`${file}: ${key}`);
        }
      }
    }
    expect(offenders).toEqual([]);
  });

  it("uses polite Anda phrasing with zero Kamu phrasing in frontend source", () => {
    const offenders = SOURCE_FILES.filter((file) =>
      KAMU_PATTERN.test(readFileSync(file, "utf-8")),
    );
    expect(offenders).toEqual([]);
  });

  it("contains zero external font or asset CDN URLs", () => {
    const offenders = SOURCE_FILES.filter((file) =>
      EXTERNAL_CDN_PATTERN.test(readFileSync(file, "utf-8")),
    );
    expect(offenders).toEqual([]);
  });

  it("uses zero forbidden template UI or default Lucide icon kits", () => {
    const pkg = JSON.parse(readFileSync(PACKAGE_JSON, "utf-8")) as {
      dependencies?: Record<string, string>;
      devDependencies?: Record<string, string>;
    };
    const deps = Object.keys({ ...pkg.dependencies, ...pkg.devDependencies });
    const offenders = deps.filter((dep) =>
      FORBIDDEN_TEMPLATE_PACKAGES.some((banned) =>
        banned.endsWith("/") ? dep.startsWith(banned) : dep === banned,
      ),
    );
    expect(offenders).toEqual([]);
  });
});
