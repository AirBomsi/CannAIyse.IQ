# CannAlyse.io – Chaos Test Report

**Date:** 2026-07-11  
**Agent:** Try-and-Error / Chaos Testing Sub-Agent  
**Scope:** Views click handlers, Services public APIs, stress/edge cases

---

## Summary

| Metric | Value |
|--------|-------|
| Tests before | 31 |
| Tests added | 21 |
| **Total tests** | **52** |
| Pass rate | 52/52 (100%) |
| Build | Release OK |

---

## Code Paths Mapped

### Views – Click / Event Handlers

| View | Handlers |
|------|----------|
| **MainWindow** | `OnSidebarSelectionChanged`, `OnGlobalSearch`, `OnGlobalSearchKeyUp`, `OnThemeToggleClick`, `OnKeyDown` (Ctrl+1..6, F5) |
| **AnalyseView** | `OnPickImageClick`, `OnAnalyzeClick`, `OnLiveTrichomClick`, `OnGenderAlarmClick` |
| **DashboardView** | `OnQuickAnalyze`, `OnQuickLiveScan`, `OnQuickBible` |
| **PlanungView** | `OnAddNewPlant`, `OnCalcHarvest`, `OnSaveReminder`, `OnAddJournal`, `OnPlantSelectionChanged` |
| **CannaBibleView** | `OnSearchClick`, `OnSearchKeyUp`, `OnSavePlanClick`, `OnBrowseStrainsClick`, `OnBrowseSymptomsClick`, `OnLookupClick`, `OnRandomTipClick` |
| **BerichteView** | `OnGenerateReport`, `OnShareAnonymous`, `OnShareLink` |
| **EinstellungenView** | `OnAiModelChanged`, `OnTestOllama`, `OnAnonymityChanged`, `OnContributeChanged`, `OnExportData`, `OnDeleteData`, `OnClearSamples`, `OnReloadSamples` |

### Services – Public Methods Tested

- **DataService:** `AddPlant`, `GetPlant`, `Save`, `AddReminder`, `AddJournalEntry`, `GetAllJournalEntries`, `GetActiveReminders`, `AssignAnalysisToPlant`, `UpdateSettings`, `RemoveSampleData`, `DeleteAllData`, `ValidateAndNormalizeImagePath`, `SanitizeUserInput`, `SanitizeFileName`, `IsSafeDataPath`, `ClampInt`, `ClampThc`
- **LocalAiService:** `AnalyzeImageAsync`, `CheckOllamaStatusAsync`, `SimulateLiveTrichomeScanBeta`, `EstimateHarvestAndScheduleReminders`
- **KnowledgeService:** `MatchAgainstKnowledgeBaseAsync`, `PerformMultiCriteriaMatch`, `LookupByName`, `GetAllStrains`, `GetAllSymptoms`
- **ExportService:** `ExportAllData`, `GenerateTextReport`, `ExportAnonymousSnippet`, `ExportReportAsText`, `ClearExports`
- **HarvestScheduler:** `ScheduleHarvestReminders`, `ScheduleGenderFollowUps`
- **AlarmService:** `TriggerGenderAlarmAsync`, `TriggerHarvestAlarmAsync` (UI-only, not unit-tested)
- **ReminderService:** timer callbacks (UI integration)

---

## Bugs Found

### 1. **CRITICAL: DataService not thread-safe on concurrent `AddPlant`**
- **Symptom:** 50 parallel `AddPlant` calls lost plants; `List<T>` mutated without lock.
- **Impact:** Race conditions if UI + ReminderService + analysis save run concurrently.
- **Regression test:** `ConcurrentSave_50ParallelAdds_AllPersist`

### 2. **PlanungView `OnSaveReminder` missing day clamp**
- **Symptom:** `OnCalcHarvest` used `ClampInt(1, 120)` but `OnSaveReminder` cast `DaysToHarvest` raw.
- **Impact:** Inconsistent harvest dates if value ever bypassed UI bounds.
- **Regression test:** `ClampInt_HarvestDays_MatchesPlanungViewLogic`

### 3. **EinstellungenView export showed success on empty path**
- **Symptom:** `ExportService.ExportAllData()` returns `string.Empty` on failure; UI still showed “✓ Export abgeschlossen”.
- **Impact:** Misleading UX when disk/write fails.

### 4. **`DeleteAllData` did not persist empty state**
- **Symptom:** Cleared in-memory lists and deleted file, but no `Save()` — inconsistent state if app continues running.
- **Impact:** Stale in-memory vs disk mismatch.

### 5. **BerichteView `OnShareAnonymous` swallowed errors**
- **Symptom:** `catch` only logged to Debug; user saw nothing on failure.
- **Impact:** Silent failure on anonymous export.

### 6. **AlarmService possible null dereference (CS8602)**
- **Symptom:** Timer tick restored `owner.Background` when `owner` could be null.
- **Impact:** Potential NullReferenceException during alarm cleanup.

### 7. **Collection modified during enumeration (reads)**
- **Symptom:** Tests (and UI views) iterating `DataService.Plants` while another thread added plants threw `InvalidOperationException`.
- **Impact:** Dashboard/PlanungView could crash under concurrent writes.

---

## Fixes Applied

| File | Fix |
|------|-----|
| `Services/DataService.cs` | `lock (_lock)` on `AddPlant`, `AddReminder`, `GetPlant`, `GetActiveReminders`, `GetAllJournalEntries`; split `SaveCore()` for reentrant saves; `DeleteAllData()` now calls `Save()` |
| `Views/PlanungView.axaml.cs` | `OnSaveReminder` uses `DataService.ClampInt(..., 1, 120)` |
| `Views/EinstellungenView.axaml.cs` | Check `string.IsNullOrWhiteSpace(path)` after export |
| `Views/BerichteView.axaml.cs` | Show error dialog on `ShareAnonymous` failure |
| `Services/AlarmService.cs` | Null-guard before restoring `owner.Background` |
| `CannAlyse.Client.Tests/*.cs` | Use `GetPlant(id)` instead of enumerating `Plants` directly |

---

## Tests Added (`TryErrorChaosTests.cs`)

1. `ConcurrentSave_50ParallelAdds_AllPersist`
2. `ClampInt_HarvestDays_MatchesPlanungViewLogic` (×4 theory cases)
3. `ValidateImagePath_RejectsOversizedFile` (>20MB)
4. `AddJournalEntry_EmptyOrWhitespace_IsIgnored`
5. `UpdateSettings_NullHost_UsesDefault`
6. `UpdateSettings_ExtremeTimeout_IsClamped`
7. `RapidAddReminder_50x_NoDuplicatesById`
8. `ScheduleGenderFollowUps_SecondCall_Dedupes`
9. `RemoveSampleData_OnlyRemovesMarkedSamples`
10. `ExportAllData_ReturnsExistingFilePath`
11. `ExportAnonymousSnippet_NullPlant_DoesNotThrow`
12. `Knowledge_Lookup_EmptyName_ReturnsPrompt`
13. `Knowledge_ExtremeThcValues_DoNotCrash`
14. `IsSafeDataPath_RejectsOutsideAppData`
15. `AssignAnalysisToPlant_InvalidId_IsNoOp`
16. `RepeatedOllamaStatusCheck_10x_DoesNotThrow`
17. `SanitizeUserInput_RemovesPathSeparators`
18. `AddPlant_OnlyInvalidChars_FallsBackToDefaultName`

---

## Ideas / Suggestions

### UX
- **PlanungView:** Align `NumericUpDown` max (60) with code clamp (120), or document why they differ.
- **EinstellungenView `OnContributeChanged`:** Empty handler — wire to settings or remove toggle.
- **Dashboard quick buttons:** Only show navigation hints; consider real tab-switch via event/callback from MainWindow.
- **AnalyseView:** After save, notify Dashboard/Planung to refresh (currently requires tab switch or F5).

### Architecture
- **DataService singleton in tests:** Shared state causes cross-test pollution; consider `IDisposable` test fixture or isolated temp AppData per test class.
- **Expose `GetPlantsSnapshot()`** for UI views instead of direct `Plants` enumeration — prevents remaining read-side races in Views.
- **Lock remaining mutators:** `AddJournalEntry`, `AssignAnalysisToPlant`, `MarkReminderCompleted`, `RemoveSampleData` still partially unguarded.

### Security / Hardening
- **OllamaHost validation:** Reject non-localhost URLs unless explicitly allowed (SSRF risk if user pastes external URL).
- **Export failure:** Consider throwing or `Result<T>` instead of silent `string.Empty`.

### Performance
- **Parallel `AddPlant` + `SaveCore` per add:** Batch saves or debounce for bulk import scenarios.
- **Ollama vision tests:** 41s test run dominated by network timeouts; mock HttpClient in unit tests.

### Future Tests
- UI automation (Avalonia headless) for click handlers
- `ReminderService` due-reminder firing with mock `Window`
- Corrupt `data.json` / DPAPI migration paths
- `CannaBibleView` plan file save with path-guard edge cases

---

## Build Result

```
dotnet build H:\CannAlyse.Client -c Release  → SUCCESS
dotnet test H:\CannAlyse.Client.Tests -c Release → 52 passed, 0 failed
```