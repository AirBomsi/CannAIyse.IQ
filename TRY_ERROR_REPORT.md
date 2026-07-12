# Try-and-Error Session (~5 Min) – 11.07.2026

## Durchgeführt

1. App gestartet (`publish-win\CannAlyse.Client.exe`) – lief stabil >3 Min
2. Unit-Tests: 6 → **17** (Smoke + Stress hinzugefügt)
3. 20× Analyse+Knowledge-Loop ohne Crash
4. Export 5×, Save/Load, Harvest-Dedup, Ollama-Status
5. Log geprüft: keine ERROR-Einträge während Session

## Gefundene Issues & Fixes

| Issue | Fix |
|-------|-----|
| `SanitizeUserInput` ließ `..` durch | `..` entfernen, `/` `\` neutralisieren |
| `AnalyseView` schwache Pfad-Validierung | `DataService.ValidateAndNormalizeImagePath` |
| `LocalAiService` doppelte Pfad-Logik | zentral `ValidateAndNormalizeImagePath` |
| Stiller `catch` nach Analyse-Speichern | Logging via `DataService.Log` |
| Export-Version veraltet | `0.2.0` |

## Bekannt / OK

- Ollama nicht erreichbar → Fallback (erwartet, kein Bug)
- 27 Build-Warnings (unused `ex` in catches) – kosmetisch

## Session 2 – Freizeit Try-and-Error (11.07.2026)

1. **14 neue Edge-Case-Tests** (`TryErrorEdgeCaseTests.cs`)
2. `SanitizeFileName("../../../evil")` → gab `evil` zurück (**Fix:** Traversal + Pfadtrenner ablehnen)
3. Pfad-Validierung mit minimalem PNG bestätigt
4. 20× Analyse+Knowledge-Loop weiterhin stabil

## Testergebnis nach Fixes

**31/31 bestanden** (Release, inkl. Edge-Cases)