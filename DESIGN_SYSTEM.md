# CannAlyse Design System v0.2.1

**Identität:** Botanical Lab — botanisch-wissenschaftlich, privacy-first, lokal.  
**Inspiration:** `DESIGN_BENCHMARK.md` (nur Learnings, kein Copy).  
**Eigenständig:** Kein Standard-Fluent-Grün, keine Template-Optik.

## Farbpalette

| Token | Light | Verwendung |
|-------|-------|------------|
| Brand Deep | `#1A3328` | Header, Pressed-States |
| Brand Primary | `#2D5A3D` | Buttons, Sidebar-Selection |
| Brand Sage | `#8FB996` | Subtitles, Akzente |
| Accent Amber | `#C9A227` | Primary Actions, Harvest-Akzent |
| Surface | `#F4F6F3` | App-Hintergrund |
| Card | `#FFFFFF` | Karten |
| Inset | `#EEF3EF` | Verschachtelte Panels |
| Text Primary | `#1A3328` | Überschriften, Metriken |
| Text Secondary | `#5A6B63` | Body |
| Text Muted | `#8A9A92` | Captions |
| Status OK | `#3D9B6E` | Privacy, Progress |
| Border | `#D8E4DC` | Karten-Ränder |

### Dark Mode
- Hintergrund `#0F1A15`, Cards `#1A2B24`, Sidebar `#243D32`
- Aktivierung via `theme-dark` Window-Klasse + Fluent Dark

## Typografie

| Klasse | Größe | Gewicht |
|--------|-------|---------|
| `page-title` | 22px | Bold |
| `page-subtitle` | 12px | Regular |
| `section-header` | 14px | SemiBold |
| `metric-value` | 16px | SemiBold |
| `metric-label` | 10px | Regular |
| `caption` | 10px | Regular |
| `privacy-note` | 10px | Italic |

## Komponenten

| Klasse | Beschreibung |
|--------|--------------|
| `card` | Standard-Inhaltskarte mit Schatten |
| `card-elevated` | Hervorgehobene Karte |
| `result-card` | Metrik-Kachel (Analyse) |
| `inset-panel` | Eingebettetes Panel |
| `badge` / `badge-warn` | Status-Chips |
| `Button` | Primary (Grün) |
| `Button.secondary` | Sekundär (Outline-Look) |
| `Button.accent` | Amber-Aktion |
| `Button.ghost` | Transparent (Header) |

## Shell

- **Header:** Dunkel (`#1A3328`), CA-Monogramm, Suchfeld, Lokal-Badge
- **Sidebar:** `#243D32`, 220px, Selected `#2D5A3D`
- **Content:** `#F4F6F3`, 8px-Grid-Abstände
- **StatusBar:** Privacy-first-Hinweis, Shortcuts

## Dateien

- Theme: `App.axaml`
- Shell: `MainWindow.axaml`
- Views: `Views/*.axaml` (6 Bereiche)

**Sign-off:** DesignAgent v0.2.1 — 11.07.2026

---

## Design-Review (Fancy) – 11.07.2026
Kurz-Referenz: Siehe separate `DESIGN_REVIEW_FANCY.md` für detaillierte Sign-off-Review als Design-Reviewer Agent.

**Zusammenfassung:** Hohe Konsistenz mit Botanical-Lab-System. Design signifikant "ausgefallener" (reichere Gradients, echte Elevation via BoxShadow + Hover-Lift + Scale + Amber-Glows, linke Akzente). Deutlich besser als vorheriges simples Design. 
**Kritik (fair):** Sidebar fancy-Styles (amber left accent) nicht aktiv (fehlende sidebar-item Class auf Items); Dark-Mode-Button-Overrides unvollständig; Transitions limitiert; 2 ungenutzte Styles.
**Vorschläge:** 1) Sidebar via ItemContainerStyle aktivieren. 2) Dark-Button-Gradients ergänzen. 3) Transitions erweitern + Cleanup.
**Bedingtes Go:** Mit Fixes volles eigenständiges Design-Sign-off. Keine Funktionsänderungen.