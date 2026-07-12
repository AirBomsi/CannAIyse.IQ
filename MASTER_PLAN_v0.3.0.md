# MASTER PLAN v0.3.0 — CannAlyse.io "Stoner Premium"

**Status**: Active  
**Version**: 0.3.0 (Minor — neue KI-Modus-Feature + Premium-Design)  
**Datum**: 11.07.2026  
**Orchestrator**: opencode

---

## Ziel

CannAlyse.io von "Botanical Lab" auf **Stoner Premium** heben:
- **KI-Modus Feature** (Auto / OllamaOnly / SimulationOnly) — user-wählbar
- **Premium-Design** mit Cannabis-Artwork, Stoner-Vibes, Glass/Glow
- **Parallele Sub-Agent-Architektur** (1 DesignMeister + 3 Code-Agents)
- **Continuous Design Agent** läuft immer mit, passt an, verbessert in Freizeit

---

## Team & Free-Models (OpenRouter)

| Agent | Rolle | Modell (Free) | Fokus |
|-------|-------|---------------|-------|
| **Orchestrator** | Koordination, Logos, Artworks, Gates | — | Gesamt-Steuerung |
| **D1: DesignMeister** | Premium UI/UX, Artworks, Styles | `qwen/qwen-2.5-coder-32b-instruct:free` | XAML, CSS, SVG, Design-System |
| **B1: BackendHard** | KI-Modus, SSRF, Mutators, Snapshot | `deepseek/deepseek-chat:free` (V3) | C#, Services, Security |
| **C1: UXWiring** | View-ViewModel, Events, Commands | `qwen/qwen3-coder:free` | MVVM, Avalonia Binding |
| **Q1: QualityGate** | Tests, Verify, Regression | `deepseek/deepseek-r1:free` | xUnit, Build-Check |

---

## Phasen-Plan

### PHASE 0: Fundament (Tag 0)

| Task | Agent | Datei | Status |
|------|-------|-------|--------|
| AiMode Enum | B1 | `Models/AiMode.cs` | ✅ Done |
| AppSettings + AiMode Property | B1 | `Models/AppSettings.cs` | ✅ Done |
| GetPlantsSnapshot in DataService | B1 | `Services/DataService.cs` | ✅ Done |
| Version Bump 0.2.1 → 0.3.0 | B1 | `CannAlyse.Client.csproj` | ✅ Done |
| **Logo-Varianten L1–L4** | D1/Orch | `design/logo-L*.svg` | 🔄 **Next** |
| **Artwork-Bibliothek** | D1/Orch | `design/artworks.svg` | ⏳ |
| DESIGN_SYSTEM.md Upgrade | D1 | `DESIGN_SYSTEM.md` | ⏳ |
| Test-Setup (xUnit, Avalonia.Headless) | Q1 | `Tests/` | ⏳ |

### PHASE 1: Parallele Implementierung (Tag 1–2)

| Task | Agent | Datei | Abhängigkeit |
|------|-------|-------|--------------|
| SSRF-Validierung in LocalAiService | B1 | `Services/LocalAiService.cs` | Phase 0 |
| AiMode-Routing (Auto/OllamaOnly/Sim) | B1 | `Services/LocalAiService.cs` | AiMode |
| Mutator-Locks (Thread-Safety) | B1 | `Services/DataService.cs` | — |
| View-x:Names definieren (6 Views) | C1 | `Views/*.axaml` | — |
| View-Events & Click-Handler | C1 | `Views/*.axaml.cs` | x:Names |
| MainViewModel erweitern (Navigation, Status) | C1 | `ViewModels/MainViewModel.cs` | Events |
| **Premium-Styles in App.axaml** | D1 | `App.axaml` | Tokens, Logo |
| **View-Redesigns (6 Views)** | D1+C1 | `Views/*.axaml` | App.axaml |
| **Freizeit-Verbesserungen** (D1 sucht kontinuierlich) | D1 | — | Laufend |
| Tests für jede fertig-Feature | Q1 | `Tests/*.cs` | Parallel |

### PHASE 2: Integration + DesignQA (Tag 3)

| Task | Agent | Gate |
|------|-------|------|
| Merge aller Agent-Ergebnisse | Orch | Build 0 Errors |
| D1: DesignQA (Fehler, Konsistenz) | D1 | Mockup PNG freigegeben |
| Q1: Finaler Verify (52+ Tests grün) | Q1 | Build 0 Errors |
| Fixes & Polish | All | — |

### PHASE 3: Release (Tag 4)

| Task | Agent | Ziel |
|------|-------|------|
| Velopack Build (Windows) | B1 | `build-windows.ps1 -Version 0.3.0` |
| Release Notes + Doku | Orch | `RELEASE_NOTES_v0.3.0.md` |
| MASTER_PLAN archivieren | Orch | — |

---

## Design: Stoner Premium

### Farbpalette (Erweitert)

| Token | Hex | Verwendung |
|-------|-----|------------|
| Brand Deep | `#1A3328` | Header, Sidebar |
| Brand Primary | `#2D5A3D` | Buttons, Nav-Selection |
| Sage | `#8FB996` | Subtitles, Akzente |
| **Warm Amber** | `#D4A843` | Primary Actions, Harvest |
| **Soft Gold** | `#E8C878` | Glow, Highlights |
| **Deep Forest** | `#0B1411` | Background |
| **Moss Green** | `#1E3A2B` | Card-Tiefe |
| **Cream** | `#F5F0E8` | Light-Akzente |

### Artwork-Elemente

| Element | Stil | Verwendung |
|---------|------|------------|
| Cannabis-Blätter (5/7-Finger) | Detailliert, serrated, Adern | Sidebar, Cards, BG |
| Cola/Bud | Detailliert, Trichom-Glanz | Analyse, CannaBible |
| Smoke-Wisps | Sanft, geschwungen, low-opacity | Header, BG |
| Trichom-Kristalle | Sternchen mit Amber-Glow | Gauges, Metriken |
| Mandala-Ring | Geometrisch-botanisch | Dashboard Centerpiece |
| Hemp-Tiling | Gedreht, subtil | Card-Hintergrund |

### Logo-Varianten (4)

| Logo | Konzept |
|------|---------|
| **L1** | Minimal Modern: Geometrisches 5-Finger-Blatt, "CA" integriert |
| **L2** | Grow-Room Scene: Pflanze + Glow + Box-Silhouette |
| **L3** | Vintage Botanical: Rundes Siegel, "Est. 2026", Gold-Rahmen |
| **L4** | Stoner Cartoon: Blatt mit Sonnenbrille, Smoke-Wisps |

---

## Gates & Checkpoints

| Gate | Kriterium | Wer prüft |
|------|-----------|-----------|
| **G1: Logo-Wahl** | User wählt 1 von 4 | User |
| **G2: Mockup-Freigabe** | PNG Mockup sieht gut aus | User |
| **G3: Build** | 0 Errors, 0 Warnings | Q1 |
| **G4: Tests** | 52+ Tests grün | Q1 |
| **G5: DesignQA** | Keine visuellen Regressionen | D1 + User |
| **G6: Release** | Velopack .exe erstellt | Orch |

---

## Free-Time Regeln (DesignMeister)

- **Läuft immer parallel** zu Code-Agents
- **Sucht Verbesserungen**: Konsistenz, Glow, Spacing, Animationen
- **Vorschläge notieren** → User fragt → Bei Zustimmung ausführen
- **Keine Breaking Changes** ohne Absprache

---

## Aktueller Stand (11.07.2026)

| Bereich | Status |
|---------|--------|
| Phase 0 Fundament (Code) | ✅ 100% |
| **Logo-Varianten** | 🔄 **Läuft** |
| **Artwork-Bibliothek** | ⏳ Nächstes |
| Design-System Upgrade | ⏳ |
| Phase 1 Backend (SSRF, Routing) | ⏳ |
| Phase 1 UX (Views, VM) | ⏳ |
| Phase 1 Design (App.axaml, Views) | ⏳ |
| Tests | ⏳ |
| Phase 2–3 | ⏳ |

---

## Nächste Sofort-Aktionen

1. **4 Logo-Varianten** erstellen (`design/logo-L1..L4.svg`)
2. **Artwork-Bibliothek** erstellen (`design/artworks.svg`)
3. **Design-System** aktualisieren (`DESIGN_SYSTEM.md`)
4. User wählt Logo → **Mockup bauen**
4. Parallel: **B1, C1, Q1** starten

---

*Orchestrator: opencode | Free-Models: OpenRouter | Build: .NET 9 / Avalonia 12*