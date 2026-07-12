# PRIVACY_AND_ARCHITECTURE.md for CannAlyse.io

## Privacy Principles (User Requirements - literal)

- App-Name: CannAlyse.io
- Online-DB only as anonymous knowledge collection (criteria matching) – optional, standardmäßig aus
- Everything (images, processing, reports) remains local
- Voluntary username-only registration (no PII)
- Multiple anonymity levels in Einstellungen

All sensitive data (images, reports) remain strictly local.

## Architecture

- Local-first: Avalonia UI (.NET 9, Windows-first)
- Local AI: Ollama vision models for image criteria extraction (JSON)
- Knowledge: Local multi-criteria matching (≥3 independent criteria)
- Services: LocalAiService, KnowledgeService, DataService (DPAPI), Alarm/Reminder/Export
- UI: Sidebar (6 areas), MVVM prep

## Status Matrix (FINAL PHASE – 11.07.2026)

| Bereich | Status | Hinweis |
|---------|--------|---------|
| UI / Sidebar | Done | 6 Views navigierbar |
| Ollama Bildanalyse | Partial | Echter Call + Fallback mit `IsFallback` Flag |
| LIVE Trichom-Scan | Beta | Desktop simuliert; Mobile v0.3 |
| CannaBible Matching | Partial | Explizite Evidenz-Liste (≥3 Kriterien) |
| Persistenz / DPAPI | Done | Schema v2 mit AppSettings |
| Reminders / Alarme | Partial | 1W/3T-Scheduler; Stumm-Modus best-effort |
| Unit-Tests | In Progress | CannAlyse.Client.Tests |
| Installer | Optional | Test 0.1.0 vorhanden |

## Data Storage

- `%APPDATA%\CannAlyse\data.json` (DPAPI-verschlüsselt)
- SchemaVersion 2: Plants, Reminders, Journal, AppSettings
- Log: `cannalyse.log` (keine sensiblen Inhalte)

## Quick Start

1. `dotnet run` in `H:\CannAlyse.Client`
2. Einstellungen: Ollama-Modell + „Ollama testen“
3. Analyse: Bild wählen → Analysieren
4. CannaBible: Kriterien eingeben (mind. 3 für sichere Aussage)
5. LIVE Scan: Beta/simuliert auf Desktop

See `FINALISIERUNGS_PLAN.md`, `AUDIT_REPORT.md`, `erledigt.md`.