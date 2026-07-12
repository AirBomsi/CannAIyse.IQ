# CannAlyse.io — Master Plan v0.2.2 (Parallel Sub-Agent Build)

**Basis:** Composer-Rahmenplan v0.2.1 (Final Master Build) + offene Punkte aus
`DESIGN_REVIEW_FANCY.md`, `CHAOS_TEST_REPORT.md`, `TRY_ERROR_REPORT.md`.
**Projekt:** `H:\CannAlyse.Client`
**Ausgangslage (verifiziert 11.07.2026):** v0.2.1, 52/52 Tests grün, Build 0 Fehler,
.NET SDK 10.0.301 vorhanden, Ollama nicht installiert (Fallback aktiv).
**Ziel v0.2.2:** Design-Sign-off vollenden + Robustheit/Security schließen + UX-Wiring +
Test-Härtung → frischer verifizierter Release inkl. Doku.

---

## Prinzip der Parallelisierung

Arbeitspakete sind nach **Dateibesitz** getrennt, damit Sub-Agents ohne Merge-Konflikte
gleichzeitig arbeiten. `.axaml` (Design) und `.axaml.cs` (Logik) werden bewusst auf
verschiedene Agents aufgeteilt.

```
WELLE 1 (parallel)      WELLE 2 (sequenz.)     WELLE 3 (sequenz.)
 ├─ WP-A Design (.axaml)      ┌─ WP-F Verifier   ┌─ WP-H Docs
 ├─ WP-B Backend/Security  ─► │  (Build+Tests) ─►│
 ├─ WP-C UX-Wiring (.cs)      └─ WP-G Release     └─ WP-I Sign-off
 └─ WP-D Test-Härtung
```

---

## Das Profi-Team (Rollen + empfohlenes Modell)

| # | Rolle (Agent) | Modell | Begründung |
|---|---------------|--------|------------|
| 0 | **Composer / Orchestrator** | `grok-composer-2.5-fast` | Schnelle Koordination, Review nach jeder Welle, Merge-Steuerung |
| A | **DesignImplementAgent** | `grok-build` | Präzise Multi-File-AXAML-Edits, Konsistenz über 6 Views |
| B | **BackendHardeningAgent** | `grok-build` | Reasoning zu Concurrency/Thread-Safety & Security (SSRF) |
| C | **UX-Integration-Agent** | `grok-build` | Event-Verdrahtung Views↔ViewModel ohne Funktionsbruch |
| D | **QA/Test-Agent** | `grok-build` | Regressionstests, HttpClient-Mock, isolierte Fixtures |
| R | **DesignResearchAgent** (opt.) | `grok-composer-2.5-fast` | Schnelle Web-Recherche, DESIGN_BENCHMARK refresh |
| F | **VerifierAgent** | `grok-build` | Deterministische Build-/Test-Ausführung |
| G | **BuildReleaseAgent** | `grok-build` | Velopack-Packaging, SHA-256, Artefakt-Handling |
| H | **DocFinalizerAgent** | `grok-composer-2.5-fast` | Schnelles, sauberes Verfassen der Reports |

> Modell-Logik: **grok-build** = gründliche, korrektheitskritische Code-/Build-Arbeit.
> **grok-composer-2.5-fast** = Orchestrierung, Recherche, Doku (Geschwindigkeit).

---

## WELLE 1 — Parallele Arbeitspakete

### WP-A · DesignImplementAgent (`grok-build`)
**Besitzt nur:** `App.axaml`, `MainWindow.axaml`, `Views/*.axaml`
1. Sidebar-Fancy aktivieren: `ItemContainerStyle` mit Klasse `sidebar-item` → Amber-
   Left-Accent bei `:selected` + PointerOver.
2. Dark-Mode vervollständigen: `.theme-dark` Overrides für `Button`, `.secondary`,
   `.accent`, Header-TextBox, Sidebar-Selected (dunklere Gradient-Stops).
3. Transitions weicher: `BrushTransition`/`BackgroundTransition` (0.2s) für Hover/Pressed.
4. Cleanup: ungenutzte Styles `accent-gold`, `decor-gradient` entfernen; Spacing angleichen.
**DoD:** Alle 6 Views konsistent, keine Funktionsänderung, Design-Sign-off-ready.

### WP-B · BackendHardeningAgent (`grok-build`)
**Besitzt nur:** `Services/*.cs`
1. Restliche Mutatoren locken: `AddJournalEntry`, `AssignAnalysisToPlant`,
   `MarkReminderCompleted`, `RemoveSampleData`.
2. `GetPlantsSnapshot()` bereitstellen (read-safe Kopie für Views).
3. SSRF-Schutz: `OllamaHost` nur localhost erlauben, sonst ablehnen (außer explizit erlaubt).
4. Export-Fehler ehrlich: `ExportService` → `Result<T>`/bool statt stillem `string.Empty`.
**DoD:** Keine Races bei 50 parallelen Ops, Security-Check grün, Signatur-Doku aktualisiert.

### WP-C · UX-Integration-Agent (`grok-build`)
**Besitzt nur:** `Views/*.axaml.cs`, `ViewModels/*.cs`, `MainWindow.axaml.cs`
1. `EinstellungenView.OnContributeChanged` an Settings anbinden (oder Toggle entfernen).
2. Dashboard-Quick-Buttons → echter Tab-Wechsel via Callback/Event aus MainWindow.
3. `AnalyseView` nach Speichern → Dashboard/Planung refresh (Event statt F5).
4. `NumericUpDown`-Max (60) mit Code-Clamp (120) angleichen bzw. dokumentieren.
**DoD:** Navigation & Refresh funktionieren, keine Design-Regression.
**Koordination:** Nutzt `GetPlantsSnapshot()` aus WP-B (Interface früh abstimmen).

### WP-D · QA/Test-Agent (`grok-build`)
**Besitzt nur:** `H:\CannAlyse.Client.Tests\*`
1. `HttpClient` mocken → Ollama-Tests ohne 41s Netzwerk-Timeout.
2. Isolierte Test-Fixture (temp AppData pro Testklasse) gegen Shared-State-Pollution.
3. Neue Regressionstests für WP-B-Locks und WP-C-Refresh-Logik.
**DoD:** Alle Tests grün, Laufzeit deutlich reduziert, kein Cross-Test-Leak.

### WP-R · DesignResearchAgent (optional, `grok-composer-2.5-fast`)
`DESIGN_BENCHMARK.md` kurz reviewen/aktualisieren (nur Learnings). Blockiert nichts.

---

## WELLE 2 — Verifikation & Release (nach Merge Welle 1)

### WP-F · VerifierAgent (`grok-build`)
```powershell
dotnet build H:\CannAlyse.Client -c Debug
dotnet build H:\CannAlyse.Client -c Release
dotnet test  H:\CannAlyse.Client.Tests -c Release
```
**Kriterium:** 0 Build-Fehler, 100% Tests grün, App startet crashfrei.

### WP-G · BuildReleaseAgent (`grok-build`)
1. Version **0.2.2** in `CannAlyse.Client.csproj`, `build-windows.ps1`, `ExportService.cs`.
2. Laufende App beenden, dann `.\build-windows.ps1 -Version 0.2.2`.
3. Artefakte + **SHA-256** erfassen (Setup.exe, Portable.zip).

---

## WELLE 3 — Dokumentation & Sign-off

### WP-H · DocFinalizerAgent (`grok-composer-2.5-fast`)
- `RELEASE_NOTES.md` (v0.2.2: Design-Complete + Hardening + UX + Tests)
- `VERIFICATION_REPORT.md` (aktueller Teststand)
- `MASTER_BUILD_MANIFEST.md` (Version, SHA-256, Größen, Agent-Sign-offs)
- `releases/README-Release-0.2.2.txt`

### WP-I · Composer Sign-off (`grok-composer-2.5-fast`)
Alle Agent-Reports konsolidieren, finale Nutzer-Zusammenfassung (Artefakt-Pfade,
Design-Änderungen, Teststand).

---

## Abhängigkeiten & Merge-Reihenfolge

- Welle 1: A, B, D **voll parallel**; C startet parallel, synchronisiert nur das
  `GetPlantsSnapshot()`-Interface mit B.
- Merge-Order: B → C → A → D (Backend zuerst, dann Verbraucher, dann UI, dann Tests).
- Welle 2 erst nach grünem Merge. Welle 3 erst nach grünem Release.

## Erfolgskriterien v0.2.2
- Voller Design-Sign-off (Sidebar + Dark-Mode fancy)
- 0 offene Concurrency/SSRF-Punkte aus CHAOS_TEST_REPORT
- UX-Wiring vollständig
- 100% Tests grün, schnellere Testlaufzeit
- Frische Artefakte v0.2.2 + SHA-256 + aktualisierte Doku

## Offene Nutzer-Entscheidungen
1. Ollama lokal installieren (echte Vision) oder Fallback/Beta beibehalten?
2. Version als **0.2.2** (Patch) korrekt, oder direkt **0.3.0**?
3. Soll ich diesen Plan jetzt **ausführen** (Welle 1 starten) oder nur als Plan belassen?
