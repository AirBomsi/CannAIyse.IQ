# CannAlyse.io – FINAL PHASE Plan (v0.2.0)

**Freigegeben:** 11.07.2026  
**Projekt:** `H:\CannAlyse.Client`  
**Archiv Phasen 1–5:** `erledigt.md`  
**Audit:** `AUDIT_REPORT.md`

## Ziel

Ehrliche, robuste Windows-Desktop-App v0.2.0: Claims = Code, Ollama konfigurierbar, CannaBible nachvollziehbar, verifiziert.

**Nicht primär:** Installer (optional F6 nach F1–F5).

## Nutzer-Entscheidung LIVE-Scan

Simulation auf Desktop behalten, überall als **Beta/simuliert** kennzeichnen. Echte Kamera → Backlog v0.3 (Smartphone-Port).

## Phasen

### F0 – Plan-Bereinigung ✅

- `FINALISIERUNGS_PLAN.md`, `erledigt.md`, `AUDIT_REPORT.md`
- In-App-Plan (`app_plan.txt`, CannaBibleView Default)

### F1 – Ehrliche Feature-Deklaration ✅

- `SimulateLiveTrichomeScanBeta()` + UI-Labels „Beta, simuliert“
- `PRIVACY_AND_ARCHITECTURE.md` Status-Matrix
- Backlog v0.3 Mobile-Kamera

### F2 – Ollama-Härtung ✅

- `AppSettings` persistent (Schema v2)
- EinstellungenView: Modellwahl + „Ollama testen“
- `PlantAnalysisResult.IsFallback` + `ValidateParsedFields`
- AnalyseView: Fallback/Modell-Status

### F3 – CannaBible Matching ✅

- `CollectIndependentEvidence()` mit Evidenz-Liste in UI
- Logging in KnowledgeService
- Proxy optional via `AllowKnowledgeProxy`

### F4 – Reminders & Daten ✅

- `SchemaVersion` 2 + `HarvestScheduler`
- Gender-Follow-ups alle 4 Tage
- Reminder-Typ-Routing korrigiert

### F5 – Verifikation ✅

- `CannAlyse.Client.Tests`: 6/6 grün
- `VERIFICATION_REPORT.md`
- Builds Debug + Release: 0 Fehler

### F6 – Release ✅

- Version 0.2.0 in csproj
- `build-windows.ps1` → Velopack Installer
- `RELEASE_NOTES.md` + `releases/README-Release-0.2.0.txt`

## Sub-Agent-Aufteilung

| Agent | Phasen |
|-------|--------|
| UX/Docs | F0, F1 |
| AI-Integration | F2 |
| Knowledge | F3 |
| Features + Verifier | F4, F5 |

Composer: Review nach jeder Phase, Build-Check, Plan-Update.

## Erfolgskriterien

- Keine offenen Critical/High in AUDIT_REPORT
- LIVE überall als Beta gekennzeichnet
- Ollama konfigurierbar + Status sichtbar
- ≥3-Kriterien-Matching nachvollziehbar
- Unit-Tests + Verifikationsreport grün