# CannAlyse.io – Projekt auf grok.com / xAI Grok

**Projekt-Name**: CannAlyse.io (ehemals .ai)
**Version**: 0.2.0 (Finalisierung & Hardening)
**Datum**: 2026-07-11
**Plattform**: Windows-first (Avalonia .NET 9)
**Lizenz / Privacy**: 100% lokal, keine Cloud-Uploads von Bildern/Daten (außer optional anonym Kriterien)

## Kurzbeschreibung
CannAlyse.io ist eine lokale, privacy-first Windows-App zur Analyse von Cannabis-Pflanzen mit:
- Echter lokaler KI (Ollama Vision-Modelle) für Bild-Analyse (Alter, Trichome, Geschlecht, THC, Wellbeing, Symptome).
- CannaBible mit 20 Strains + 15 Symptoms + Multi-Kriterien-Logik (≥3 korroborierende Kriterien für probabilistische Ergebnisse).
- Vollständige Grow-Features: Multi-Plant, Journal, Reminders (1W/3T-Regel), starke Alarme (visuell + akustisch), Export (JSON/TXT/anonym).
- Sidebar-Navigation, Plan-Editor (editierbar in GUI, gespeichert lokal).

Alles läuft offline. Keine PII. Low-Cost (nur lokaler Ollama).

## Architektur (aus PRIVACY_AND_ARCHITECTURE.md)
- UI: Avalonia, Sidebar (6 Bereiche), UserControls, MVVM-Prep.
- AI: LocalAiService – Ollama /api/generate mit Base64, JSON-Parse + isolierter Fallback.
- Wissen: KnowledgeService (in-memory, PerformMultiCriteriaMatch).
- Daten: DataService (JSON in %APPDATA%\CannAlyse, mit Sanitize, Guards).
- Services: Alarm, Reminder, Export (lokal in exports-Ordner).
- Persistenz: app_plan.txt für editierbaren Finalisierungs-Plan in der GUI (CannaBible).

## Sub-Agents & Composer (für Finalisierung)
- Phase 1-4: UI, AI, Knowledge, Features – abgeschlossen durch dedizierte Sub-Agents.
- Phase 5: Hardening (laufend mit mehreren Sub-Agents):
  - AI-Hardening: Echtes Parsing, Base64, Robustheit.
  - Mock-Cleanup: "Demo" → "Beispiel/Fallback", Sample-Daten klar gekennzeichnet.
  - Robustness: Validation, Security (Pfade, Input), Error-Handling, Logging ohne sensible Daten.

## Quick Start
1. .NET 9 SDK installieren.
2. cd H:\CannAlyse.Client
3. dotnet run
4. Sidebar nutzen.
5. Für echte KI: Ollama starten + `ollama pull qwen3-vl:4b` (oder ähnlich).
6. Plan in CannaBible bearbeiten und speichern.

## Dateien (wichtig)
- CannAlyse.Client.csproj
- Views/* (6 Views + axaml.cs)
- Services/* (Data, LocalAi, Knowledge, Alarm, Reminder, Export)
- FINALISIERUNGS_PLAN.md, PRIVACY_AND_ARCHITECTURE.md, GROK_PROJECT.md
- CannaBibleView enthält editierbaren Plan-Editor (app_plan.txt in AppData)

## Status (Hardening & Final) – COMPLETE
- **Sub-Agent Hardening (ID 019f5069-df6c-7360-ade3-e458d88eb1d4)**: Haupt-Hardening (DPAPI, Sanitize, Validation, Error-Handling, Locks, Logging) – vollständig.
- **Sub-Agent LocalAi (ID 019f506f-e982-78a3-89a3-7aecb897a1ac)**: Echtes Ollama-Parsing (response-JSON + Extract), echte Base64 (File.ReadAllBytes), Modell-Discovery (/api/tags), Timeouts, isolierter Fallback, volle Kompatibilität zu KnowledgeService – vollständig.
- **Sub-Agent Demo/Mock Cleanup (ID 019f506f-e984-7f10-8aa8-1185782651e9)**: "Demo"/"Mock" → "Beispiel (lokal, löschbar)" / "Fallback (lokal simuliert)", IsSample-Flag, Remove/Reset/SeedSampleData, UI-Buttons in Einstellungen, null/Pfad-Guards – vollständig.
- **Sub-Agent Robustness/Security (ID 019f506f-e985-7be0-ae92-5b23c1f73c6d)**: Umfassende Sanitize/Clamps, Locks (Race-Prevention), try-catch überall, sichere JSON-Options, Pfad-Security (StartsWith AppData), Distinct, Error-Propagation – vollständig.

**Alle Sub-Agents + Composer abgeschlossen. Phase 5 Hardening COMPLETE.**
  - Input-Validation & Sanitization (Pfade, Texte, Numerics)
  - DPAPI-Verschlüsselung (data.json, CurrentUser)
  - Echter Ollama-Parsing + isolierter Fallback
  - Bessere Error-Handling, Locks, Logging (keine PII)
  - Mocks entfernt in primären Pfaden
- Builds: Debug + Release **0 Fehler** (sauber nach Clean)
- Projekt-Dokumente: README.md, GROK_PROJECT.md, FINALISIERUNGS_PLAN.md (mit detaillierter Phase 5), PRIVACY_AND_ARCHITECTURE.md
- In-App: Editierbarer Plan (CannaBible) + app_plan.txt in %APPDATA%
- Alle Daten 100% lokal, privacy-first, gehärtet für Production Readiness.

**Build Verification:** Erfolgreich (0 Errors). Code robuster, sicherer, valider.
- Sub-Agents überwachen und härten weiter.

Dieses Projekt ist bereit für grok.com / xAI – als lokales AI-Tool für Pflanzenanalyse, voll finalisiert per Sub-Agent-Workflow.

Erstellt und gehärtet mit Grok + Sub-Agents.
