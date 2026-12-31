# Design Direction: MagangLog Portal

Design Read: Reading this as: native Windows daily logbook workbench for Indonesian interns, in an Editorial Civic Workbench style, dial ENERGY 1 / RHYTHM 2 / MOTION 1.

Dial: ENERGY 1 / RHYTHM 2 / MOTION 1

---

## Identity and Personality

- **Style Name**: Editorial Civic Workbench.
- **Character**: Calm, disciplined, official-document workspace for Indonesian internship reporting (MagangHub Monev Kemnaker). Feels like a crisp modern ledger and review desk rather than a generic SaaS template.
- **Theme Mode**: Editorial Light (fixed).
  - **Reason (R-21)**: Used during daytime and early evening working hours alongside the light-themed Monev Kemnaker web portal to review official daily reports; focusing on one thoroughly verified light mode avoids half-tested theme toggles.
- **Identity Motif**: Warm editorial paper canvas (`#F6F5F1`) paired with crisp white writing surfaces (`#FFFFFF`), structural 1px warm-stone borders (`#D6D1C7`), a 3px Deep Navy (`#0F2547`) active indicator bar on active navigation or selected cards, and clean typography without decorative emojis.
- **Visual Assets (R-23)**: Retain existing application icon (`icon.png` / `favicon.ico`). Do not invent new logos, avatars, or generic illustrations.

---

## Color Palette Tokens (R-25, R-29)

Strictly limited to **1 core color** (`Deep Navy`), **1 deliberate accent** (`Forest Teal`), neutrals, and muted semantic status tints. Every foreground/background pair meets WCAG AA (>= 4.5:1 for normal text).

### Neutrals

| Token | Hex | Role | Contrast Check |
| :--- | :--- | :--- | :--- |
| `Canvas` | `#F6F5F1` | Window & workspace background (warm paper) | Base surface |
| `Surface` | `#FFFFFF` | Primary cards, editors, inputs, grids | Elevated writing surface |
| `SurfaceSubtle` | `#EFECE6` | Settings sidebar, subtle table headers, secondary strips | Recessed structural surface |
| `Border` | `#D6D1C7` | Structural dividers, card borders, grid rules | Subtle separation |
| `BorderStrong` | `#A8A093` | Interactive button/input borders and hover edges | Clear boundary |
| `InkPrimary` | `#161C24` | Primary headings, labels, body text | 15.71:1 on `Canvas`, 17.13:1 on `Surface` |
| `InkSecondary` | `#47525E` | Section subtitles, metadata, secondary labels | 7.30:1 on `Canvas`, 6.76:1 on `SurfaceSubtle` |
| `InkMuted` | `#596470` | Helper captions, inactive step labels, timestamps | 6.03:1 on `Surface`, 5.53:1 on `Canvas`, 5.12:1 on `SurfaceSubtle` |

### Core Color (1)

| Token | Hex | Role | Contrast Check |
| :--- | :--- | :--- | :--- |
| `NavyPrimary` | `#0F2547` | Primary structure, brand anchor (harmonized with logo `#0A193A`), primary workflow buttons, active sidebar indicator, active step, focus indicator | 15.26:1 with `#FFFFFF` text |
| `NavyHover` | `#183663` | Hover state for Navy primary buttons | 12.02:1 with `#FFFFFF` text |
| `NavyPressed` | `#0A1A33` | Active/pressed state for Navy primary buttons | >16:1 with `#FFFFFF` text |
| `NavySoftBg` | `#E8EEF7` | Active step pill, active sidebar row highlight, selected calendar highlight | 13.09:1 with `NavyPrimary` text |

### Deliberate Accent (1)

| Token | Hex | Role | Contrast Check |
| :--- | :--- | :--- | :--- |
| `TealAccent` | `#0F766E` | Reserved exclusively for peak submission/auth commitments (such as "Setujui & Kirim ke Portal" and "Buka Browser Login") | 5.47:1 with `#FFFFFF` text; 5.47:1 on `Surface` |
| `TealHover` | `#0B5C56` | Hover state for Teal accent buttons | 7.84:1 with `#FFFFFF` text |
| `TealPressed` | `#084742` | Active/pressed state for Teal accent buttons | >10:1 with `#FFFFFF` text |

### Semantic Status Tints (Functional Compliance States Only, R-09)

| State | Background | Ink | Contrast Check | Labels / Usage |
| :--- | :--- | :--- | :--- | :--- |
| Success | `#E3F2EA` | `#14532D` | 7.88:1 | `Terkirim`, `Siap`, `Kuat` (strong evidence), calendar submitted |
| Info | `#E8EEF7` | `#0F2547` | 13.09:1 | `Siap Ditinjau`, active setup step, in-progress login |
| Warning | `#FAF0D7` | `#7C4A03` | 6.52:1 | `Perlu Catatan`, `Tambahan` (weak evidence), calendar pending |
| Danger | `#FCE8E8` | `#991B1B` | 7.06:1 | `Perlu Tindakan`, `Terkunci`, `Server Offline`, error banner |
| DangerText | `Canvas`/`Surface` | `#B42318` | 6.03:1 on `Canvas` | Inline validation errors, character count warnings |
| Neutral | `#EAE7E1` | `#3F4852` | 7.53:1 | `Hari Libur`, `Non-Git`, inactive badges |

---

## Typography (R-06)

- **Family**: `Segoe UI` (native Windows High-DPI typeface, zero external font install overhead, consistent across every WinForms control via a centralized theme helper).
- **Scale**:
  - `Title`: 13pt Bold (window/header brand title)
  - `SectionHeading`: 11pt Bold (focal section heading, dialog header, active settings page heading)
  - `CardTitle`: 9.5pt Bold (group/card headings, primary buttons)
  - `Body`: 9.5pt Regular (editor text, form inputs, primary readable copy)
  - `BodyCompact`: 9pt Regular (secondary buttons, grid cells, list rows)
  - `Caption`: 8.5pt Regular / Bold (character counters, helper notes, status pills, table headers)

---

## Composition, Focal Points, and Dials (R-03, R-05, R-14)

- **ENERGY 1 (Calm)**: Quiet surfaces, generous spacing, zero full-bleed neon/pastel banners, zero gradients or glows.
- **RHYTHM 2 (Balanced with deliberate breaks)**:
  - `LocalDashboard`: Clean neutral top header (brand + `Pengaturan` + `Tentang`, no Setup Wizard button) -> compact warm-paper status strip with functional status pill and 2 clear actions -> fluid split workspace where the **Daily Logbook Draft Editor** (or Fallback Note when input is needed) is the unmistakable single focal point on the left and the structured Evidence table sits quieter on the right -> calm bottom monthly calendar grid with muted semantic cells and crisp Deep Navy today emphasis.
  - `SettingsForm`: Left vertical category sidebar (`SurfaceSubtle` background + 3px `NavyPrimary` active left bar) paired with a spacious right content pane, eliminating cramped horizontal tabs at high DPI.
  - `SetupWizard`: Top step progress indicator with clean typography, varied card hierarchy in step bodies (distinct primary status card vs checklist items vs selectable radio cards with active `NavySoftBg` + `NavyPrimary` border accent), and clean bottom action bar.
- **MOTION 1 (Hover & Focus States Only)**: No decorative animations. Distinct hover, pressed, focused, and disabled states on every interactive control via centralized button/card styling helpers.
- **Responsiveness (R-03)**: Zero hardcoded `600px` to `680px` interior panel widths. Editor, fallback note, wizard cards, settings panes, and modal content flow fluidly to fit inside `MinimumSize` (`800x600`) without horizontal clipping.

---

## Copywriting, Accessibility, and States (R-02, R-04, R-15, R-27, R-32, R-36, R-39)

- **No Em Dash (R-02)**: Never use the em dash character (`—`) in any UI title, button, label, or status text; use colon (`:`), comma (`,`), period (`.`), or parentheses `()`.
- **No Decorative Emojis (R-04)**: Remove all decorative emojis (`✨`, `🚀`, `🤖`, `⚙️`, `ℹ️`, `📝`, `🌐`, `📖`, `🔀`, `📊`, `🔔`, colored circle emojis). Statuses communicate via clear Indonesian text plus semantic tint (never color alone).
- **Human Indonesian CTAs (R-15)**: Use task-specific wording: `Perbarui Bukti & Draf`, `Buka Portal Monev`, `Buat Ulang Draf (agy)`, `Simpan Draf`, `Setujui & Kirim ke Portal`, `Simpan Catatan`, `Kembali ke Editor Draf`, `Login Antigravity`, `Cek Ulang`.
- **Keyboard Accessibility (R-32)**: Every modal dialog (`SetupWizardDialog`, `SettingsForm`, `AboutForm`, `DayDetailForm`) sets `CancelButton` (`Escape` closes cleanly) and appropriate `AcceptButton`, preserves logical `TabIndex` flow, and draws visible focus cues on custom interactive panels.
- **Accessible Names & Affordances (R-39)**: Every icon/symbol-only control (`×`, `<`, `>`) sets `AccessibleName`; all interactive controls define clear `Cursor = Cursors.Hand` when enabled and visible hover/active/disabled styling.
- **Complete UI States (R-27)**: `MainDashboardForm`, `EvidencePanel`, and `CalendarPanel` explicitly distinguish **Loading**, **Empty**, and **Error** states (never swallowing fetch errors into silent empty states).
- **Truthful Claims (R-36)**: `AboutForm` reports verified app version (`v2.0.0`), Antigravity CLI (`agy`) architecture, and omits unverified license claims unless a matching `LICENSE` file exists in the repository.

---

## Design Decisions Rationale (R-31)

- **Color (`#F6F5F1` paper + `#0F2547` Deep Navy + `#0F766E` Forest Teal)**: Anchors the app to its existing navy mark (`#0A193A`), warms the workspace for daily reading/writing, reserves one accent for irreversible submission, and guarantees >= 5.1:1 WCAG AA contrast across every token.
- **Typography (`Segoe UI` centralized scale)**: Renders natively at any Windows DPI scaling without bundling custom fonts while eliminating inconsistent mixed system font calls.
- **Layout (`LocalDashboard` focal editor + `SettingsForm` vertical sidebar)**: Directs daily attention to reviewing and approving today's draft while preventing horizontal clipping at `800x600` and cramped 7-tab overflow in Settings.
- **Spacing (8px base grid: 8 / 12 / 16 / 24px)**: Separates functional zones structurally instead of wrapping every field in uniform heavy boxes.
- **Card Hierarchy**: Uses elevated white surfaces for active authoring/primary status cards, recessed warm surfaces for passive summaries/sidebars, and Navy accent borders for selected radio choices so hierarchy is scannable at a glance.
- **Icons (zero decorative emojis)**: Removes visual noise and AI-template cues so real compliance status pills stand out immediately.
