# CannAlyse.io v0.2.1 – Release Notes

**Datum:** 11.07.2026  
**Plattform:** Windows x64 (self-contained)

## Highlights v0.2.1

- **Eigenes App-Design** (Botanical Lab): neues Design System, Dark Mode, 6 Views überarbeitet
- **Try-and-Error-Fixes:** `SanitizeUserInput`, `SanitizeFileName`, zentrale Pfad-Validierung
- **31 Unit-Tests** (17 Basis + 14 Edge-Cases)
- Ollama konfigurierbar, CannaBible Multi-Kriterien, Harvest-Scheduler

## Design (neu)

- Identität: botanisch-wissenschaftlich, Amber-Akzente, kein Template-Look
- `DESIGN_SYSTEM.md` + `DESIGN_BENCHMARK.md` (Inspiration, eigenständige Umsetzung)
- Shell: dunkler Header, Sidebar-Navigation, Status-Bar mit Privacy-Badge

## Security-Fixes

| Fix | Beschreibung |
|-----|--------------|
| `SanitizeUserInput` | `..` und Pfadtrenner entfernt |
| `SanitizeFileName` | Traversal + Pfade abgelehnt |
| `ValidateAndNormalizeImagePath` | Zentral in Analyse + LocalAi |

## Ehrliche Feature-Hinweise

| Feature | Status |
|---------|--------|
| Bildanalyse (Datei) | Echt via Ollama, Fallback lokal simuliert |
| LIVE Trichom-Scan | **Beta/simuliert** auf Desktop |
| Echte Kamera | Geplant **v0.3** (Mobile) |
| Ollama | Separat installieren |

## Installation

1. `releases\CannAlyse.Client-win-Setup.exe`
2. Optional: `ollama pull qwen2.5-vl:7b`
3. Einstellungen → Ollama testen

## Upgrade von 0.2.0

- Daten in `%APPDATA%\CannAlyse` bleiben erhalten (Schema v2)
- Installer überschreibt App; keine Migration nötig