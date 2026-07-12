# CannAlyse.io – Audit Report (FINAL PHASE Baseline)

**Datum:** 11.07.2026  
**Projekt:** `H:\CannAlyse.Client`  
**Zielversion:** 0.2.0

## Executive Summary

Phasen 1–5 sind funktional umgesetzt (UI, Services, DPAPI, Builds grün). Die App ist **nicht final**, weil Claims und Code an mehreren Stellen divergieren. Die FINAL PHASE schließt diese Lücken mit ehrlicher Feature-Deklaration und gezielten Fixes.

## Issue-Register

| ID | Priorität | Bereich | Problem | Ziel-Fix (Phase) |
|----|-----------|---------|---------|------------------|
| C-01 | Critical | LIVE-Scan | `SimulateLiveTrichomeScan()` liefert Random-Werte; UI verspricht echte Kamera | Ehrliche Beta-Kennzeichnung; Mobile v0.3 Backlog (F1) |
| C-02 | Critical | Knowledge | Evidence-Score ad-hoc, fuzzy Matching, stille Catches | Explizite ≥3-Kriterien-Logik + Logging (F3) |
| C-03 | Critical | Ollama | Regex-Parsing fragil; Fallback ohne klare UI-Warnung | Schema-Validierung + `IsFallback` Flag (F2) |
| H-01 | High | Settings | Ollama-ComboBox nicht persistent/angeschlossen | AppSettings + DataService (F2) |
| H-02 | High | Daten | Keine `SchemaVersion` in data.json | Migration v1→v2 (F4) |
| H-03 | High | Reminders | Gender-Alarm als Fallback bei nicht-Harvest-Typen | Typ-Routing korrigieren (F4) |
| H-04 | High | Tests | Kein Test-Projekt | xUnit für Kernlogik (F5) |
| M-01 | Medium | Docs | PRIVACY/FINALISIERUNGS behaupten „COMPLETE“ | Status-Matrix (F1/F5) |
| M-02 | Medium | Alarm | Kein Stumm-Modus-Override (Windows-Limit) | Dokumentieren als best-effort (F4) |
| M-03 | Medium | Installer | Test-Installer 0.1.0 | Optional F6 nach Verifikation |

## Positiv bestätigt

- DPAPI-Verschlüsselung in DataService
- Sanitize/Validate/Clamp-Pipeline
- Sample-Daten klar als „lokal, löschbar“ markiert
- Sidebar-Navigation voll funktionsfähig
- Debug + Release Builds erfolgreich (Stand Audit)

## Nutzer-Entscheidung LIVE-Scan

Desktop: Simulation behalten, ehrlich als Beta kennzeichnen. Echte Kamera mit Smartphone-Port in v0.3.

## Sign-off Kriterien FINAL PHASE

- [x] C-01: LIVE ehrlich als Beta deklariert (Desktop simuliert, v0.3 Mobile)
- [x] C-02: Explizite Evidenz-Liste in KnowledgeService
- [x] C-03: `IsFallback` + Parsing-Validierung in LocalAiService
- [x] H-01: AppSettings + EinstellungenView Ollama-Test
- [x] H-02: SchemaVersion 2 in data.json
- [x] H-03: Reminder-Typ-Routing korrigiert
- [x] H-04: CannAlyse.Client.Tests (6/6 grün)
- [x] VERIFICATION_REPORT.md erstellt