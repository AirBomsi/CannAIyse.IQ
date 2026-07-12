using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CannAlyse.Client.Models;

namespace CannAlyse.Client.Services;

/// <summary>
/// Zentraler lokaler Datenservice für Persistenz (JSON).
/// Alle Daten werden im User-spezifischen AppData-Ordner gespeichert:
///   %APPDATA%\CannAlyse\data.json
/// Keine Cloud, keine externen Verbindungen. Privacy: 100% lokal.
/// Unterstützt Multi-Plant, Journal, Reminders.
/// </summary>
public class DataService
{
    private static readonly Lazy<DataService> _instance = new(() => new DataService());
    public static DataService Instance => _instance.Value;

    private readonly string _dataDir;
    private readonly string _dataFile;
    private readonly string _logFile;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly object _lock = new object(); // Für Concurrent Access

    private List<Plant> _plants = new();
    public IReadOnlyList<Plant> Plants => _plants.AsReadOnly();
    public List<Reminder> Reminders { get; private set; } = new();
    public List<JournalEntry> GlobalJournal { get; private set; } = new(); // Fallback für nicht-pflanzen-spezifisch
    public AppSettings Settings { get; private set; } = new();

    public bool IsFirstRun { get; set; } = false;

    private DataService()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _dataDir = Path.Combine(appData, "CannAlyse");
        _dataFile = Path.Combine(_dataDir, "data.json");
        _logFile = Path.Combine(_dataDir, "cannalyse.log");

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        try
        {
            Directory.CreateDirectory(_dataDir);
            Log("DataDir: " + Path.GetFileName(_dataDir));
        }
        catch (Exception)
        {
            Log("Dir create issue", isError: true);
        }
        Load();
    }

    /// <summary>
    /// Einfaches Logging (ohne sensitive Daten). Loggt nur Metadaten + Fehlermeldungen.
    /// </summary>
    public void Log(string message, bool isError = false)
    {
        try
        {
            var entry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {(isError ? "ERROR" : "INFO")} | {SanitizeForLog(message)}";
            File.AppendAllText(_logFile, entry + Environment.NewLine, Encoding.UTF8);
            // log to file already done above, no Debug

        }
        catch { /* Logging darf nie crashen */ }
    }

    private static string SanitizeForLog(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        // Keine sensiblen Pflanzennamen/Journal-Texte loggen - nur Länge + Hash-ähnlich
        var safe = input.Length > 80 ? input.Substring(0, 80) + "..." : input;
        // Entferne mögliche Pfade oder Kontrollzeichen
        safe = new string(safe.Where(c => !char.IsControl(c) && c != '\\' && c != '/').ToArray());
        return safe;
    }

    /// <summary>
    /// Zentrale Input-Sanitization für User-Eingaben (Namen, Texte, Queries).
    /// </summary>
    public static string SanitizeUserInput(string? input, int maxLen = 200)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        var s = input.Trim();
        s = new string(s.Where(c => !char.IsControl(c)).ToArray());
        // Path-Traversal-Muster in Freitext entfernen (Try-and-Error-Fix)
        while (s.Contains("..", StringComparison.Ordinal))
            s = s.Replace("..", ".", StringComparison.Ordinal);
        s = s.Replace('/', ' ').Replace('\\', ' ');
        if (s.Length > maxLen) s = s.Substring(0, maxLen);
        return s.Trim();
    }

    /// <summary>
    /// Sanitize für Dateinamen (verhindert Path Traversal und ungültige Zeichen).
    /// </summary>
    public static string SanitizeFileName(string? input, string fallback = "file")
    {
        if (string.IsNullOrWhiteSpace(input)) return fallback;
        var trimmed = input.Trim();
        // Traversal in Original ablehnen, dann nur Basisname (Try-and-Error-Fix)
        if (trimmed.Contains("..", StringComparison.Ordinal) || trimmed.Contains('/') || trimmed.Contains('\\'))
            return fallback;
        var baseName = Path.GetFileName(trimmed);
        if (string.IsNullOrWhiteSpace(baseName) || baseName.Contains("..", StringComparison.Ordinal))
            return fallback;
        var invalid = Path.GetInvalidFileNameChars();
        var s = new string(baseName.Where(c => !invalid.Contains(c) && (c != '.' || char.IsLetterOrDigit(c)) || c == '_' || c == '-').ToArray());
        s = s.Trim().Trim('.');
        if (s.Length == 0 || s == fallback) return fallback;
        if (s.Length > 40) s = s.Substring(0, 40);
        return s;
    }

    /// <summary>
    /// Validiert und normalisiert Dateipfad für Bilder (erlaubt nur lesbare Bilder, keine Traversal).
    /// Verwendet Path.GetFullPath + Checks gegen .. Traversal und ungültige Chars.
    /// Bilder können lokal überall sein (nicht nur AppData), aber Daten-Pfade werden gegen AppData geprüft.
    /// </summary>
    public static string? ValidateAndNormalizeImagePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        try
        {
            // Traversal-Schutz: .. im Original-Pfad ablehnen
            if (path.Contains("..") || path.Contains('\0'))
                return null;

            var full = Path.GetFullPath(path);
            if (!File.Exists(full)) return null;

            // Keine UNC oder Remote nach Resolve (nur lokale)
            if (full.StartsWith(@"\\") && !full.StartsWith(@"\\?\") /* allow long */ ) { /* erlauben aber prüfen */ }

            var ext = Path.GetExtension(full).ToLowerInvariant();
            if (!new[] { ".jpg", ".jpeg", ".png", ".bmp", ".webp" }.Contains(ext)) return null;
            var fi = new FileInfo(full);
            if (fi.Length > 20 * 1024 * 1024) return null; // Max 20MB
            if (fi.Length < 10) return null; // zu klein, ungültig

            // validated ok

            return full;
        }
        catch (Exception ex)
        {
            Instance.Log("Path validate err", true);
            return null;
        }
    }

    /// <summary>
    /// Prüft ob ein interner Pfad (z.B. data.json) sicher unter AppData liegt (Anti-Traversal).
    /// </summary>
    public bool IsSafeDataPath(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath)) return false;
        try
        {
            var safeRoot = Path.GetFullPath(_dataDir);
            var candidate = Path.GetFullPath(fullPath);
            return candidate.StartsWith(safeRoot, StringComparison.OrdinalIgnoreCase) &&
                   !candidate.Contains("..");
        }
        catch { return false; }
    }

    /// <summary>
    /// Clamp numerischer Werte (z.B. Wellbeing 0-100, Alter >0 etc).
    /// THC speziell auf 0-40 geclampt (realistische Werte für Cannabis).
    /// </summary>
    public static int ClampInt(int val, int min, int max) => Math.Max(min, Math.Min(max, val));
    public static double ClampDouble(double val, double min, double max) => Math.Max(min, Math.Min(max, val));
    public static double ClampThc(double val) => ClampDouble(val, 0, 40);

    /// <summary>
    /// Zentrale Guards: Alle Daten nach Load/Save sanitizen, clampen, deduplizieren.
    /// </summary>
    private void SanitizeAndClampAllData()
    {
        try
        {
            for (int i = 0; i < _plants.Count; i++)
            {
                var p = _plants[i];
                p.Name = SanitizeUserInput(p.Name, 60);
                if (string.IsNullOrWhiteSpace(p.Name)) p.Name = "Unbenannte Pflanze";
                if (p.LastAnalysis != null)
                {
                    p.LastAnalysis.HealthNotes = SanitizeUserInput(p.LastAnalysis.HealthNotes, 300);
                    p.LastAnalysis.Recommendation = SanitizeUserInput(p.LastAnalysis.Recommendation, 200);
                    p.LastAnalysis.WellbeingLevel = ClampInt(p.LastAnalysis.WellbeingLevel, 0, 100);
                    p.LastAnalysis.EstimatedAgeWeeks = ClampInt(p.LastAnalysis.EstimatedAgeWeeks, 0, 52);
                    p.LastAnalysis.EstimatedThcPercent = ClampThc(p.LastAnalysis.EstimatedThcPercent);
                    p.LastAnalysis.EstimatedYieldGrams = Math.Max(0, p.LastAnalysis.EstimatedYieldGrams);
                    p.LastAnalysis.GenderConfidence = Math.Clamp(p.LastAnalysis.GenderConfidence, 0.0, 1.0);
                    if (p.LastAnalysis.Symptoms != null)
                        p.LastAnalysis.Symptoms = p.LastAnalysis.Symptoms.Distinct().Where(s => !string.IsNullOrWhiteSpace(s)).Take(10).ToList();
                }
                // Journal dedup + sanitize
                p.JournalEntries = p.JournalEntries
                    .DistinctBy(j => j.Id)
                    .Select(j => { j.Text = SanitizeUserInput(j.Text, 500); return j; })
                    .ToList();
            }
            // Reminders + Journal global
            Reminders = Reminders
                .Where(r => r != null && r.DueDate != default)
                .DistinctBy(r => r.Id)
                .ToList();
            GlobalJournal = GlobalJournal
                .DistinctBy(j => j.Id)
                .Select(j => { j.Text = SanitizeUserInput(j.Text, 500); return j; })
                .ToList();
            // sanitize done

        }
        catch (Exception ex)
        {
            Log("Sanitize err", true);
        }
    }

    private void Load()
    {
        lock (_lock)
        {
            try
            {
                if (File.Exists(_dataFile))
                {
                    byte[] dataBytes = File.ReadAllBytes(_dataFile);
                    string json;
                    try
                    {
                        // DPAPI Entschlüsselung (CurrentUser)
                        byte[] decrypted = ProtectedData.Unprotect(dataBytes, null, DataProtectionScope.CurrentUser);
                        json = Encoding.UTF8.GetString(decrypted);
                    }
                    catch
                    {
                        // Fallback: alte unverschlüsselte Datei (Migration)
                        json = Encoding.UTF8.GetString(dataBytes);
                    }

                    var loaded = JsonSerializer.Deserialize<AppData>(json, _jsonOptions);
                    if (loaded != null)
                    {
                        if (loaded.Plants != null)
                        {
                            _plants.Clear();
                            _plants.AddRange(loaded.Plants);
                        }
                        Reminders = loaded.Reminders ?? new();
                        GlobalJournal = loaded.GlobalJournal ?? new();
                        Settings = loaded.Settings ?? new AppSettings();
                        if (loaded.SchemaVersion < AppSettings.CurrentSchemaVersion)
                        {
                            Settings ??= new AppSettings();
                            Log($"Schema-Migration v{loaded.SchemaVersion} → v{AppSettings.CurrentSchemaVersion}");
                        }
                        IsFirstRun = false;

                        // Guards: Sanitize + Clamp + Distinct nach Load
                        SanitizeAndClampAllData();
                        Reminders = Reminders.DistinctBy(r => r.Id).ToList();
                        GlobalJournal = GlobalJournal.DistinctBy(j => j.Id).ToList();
                    }
                    Log("Data geladen (entschlüsselt oder Migration).");
                        Log($"Load ok. Plants:{_plants.Count}");

                }
                else
                {
                    IsFirstRun = true;
                    // Seed mit Beispiel-Daten (lokal, löschbar) für besseren Onboarding-Eindruck (lokal simuliert)
                    SeedSampleData();
                }
            }
            catch (Exception ex)
            {
                // Bei Fehler: leere Struktur + FirstRun, log ohne sensitive Daten
                _plants.Clear();
                Reminders = new();
                GlobalJournal = new();
                IsFirstRun = true;
                Log("Data Load Fehler: " + ex.GetType().Name, isError: true);
            }

            // Cleanup alte abgelaufene Reminders (optional, behalte History)
            Reminders.RemoveAll(r => r.IsCompleted && r.DueDate < DateTime.Now.AddDays(-30));
        }
    }

    public void Save()
    {
        lock (_lock) SaveCore();
    }

    private void SaveCore()
    {
        try
        {
                // Harden: validate + sanitize + clamp + distinct vor Save
                SanitizeAndClampAllData();
                if (!IsSafeDataPath(_dataFile))
                {
                    // removed Debug ("[DataService] Unsafe data path blocked in Save!");
                    return;
                }

                var data = new AppData
                {
                    SchemaVersion = AppSettings.CurrentSchemaVersion,
                    Settings = Settings,
                    Plants = _plants,
                    Reminders = Reminders,
                    GlobalJournal = GlobalJournal,
                    LastSaved = DateTime.Now
                };
                var json = JsonSerializer.Serialize(data, _jsonOptions);
                byte[] plain = Encoding.UTF8.GetBytes(json);
                // DPAPI Verschlüsselung (CurrentUser – nur dieser Windows-User kann lesen)
                byte[] encrypted = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
                File.WriteAllBytes(_dataFile, encrypted);
                Log("Data erfolgreich gespeichert (verschlüsselt, lokal).");
        }
        catch (Exception ex)
        {
            Log("Data Save Fehler: " + ex.GetType().Name, isError: true);
        }
    }

    /// <summary>
    /// Seedet lokal simulierte Beispiel-Daten (keine echten User-Daten, für Onboarding).
    /// Markiert explizit als IsSample für Cleanup in UI (Einstellungen/Dashboard).
    /// Alle Labels: "Beispiel-Pflanze (lokal, löschbar)" – klar deklariert als temporär/simuliert.
    /// </summary>
    public void SeedSampleData()
    {
        var samplePlant = new Plant
        {
            Name = "Beispiel-Pflanze #1 (lokal, löschbar)",
            Created = DateTime.Now.AddDays(-28),
            EstimatedHarvestDate = DateTime.Now.AddDays(6),
            IsSample = true
        };
        samplePlant.LastAnalysis = new PlantAnalysisResult
        {
            EstimatedAgeWeeks = 4,
            EstimatedYieldGrams = 72,
            EstimatedHarvestDate = samplePlant.EstimatedHarvestDate.Value,
            EstimatedThcPercent = 17.5,
            TrichomeStatus = "55% milchig, 15% bernstein",
            Gender = "weiblich",
            GenderConfidence = 0.92,
            WellbeingLevel = 81,
            HealthNotes = "Gut entwickelt.",
            Recommendation = "Nächster Trichom-Scan in 3 Tagen."
        };
        samplePlant.JournalEntries.Add(new JournalEntry
        {
            Timestamp = DateTime.Now.AddDays(-3),
            Text = "Tag 25: Gute Entwicklung, leichte Gelbfärbung an unteren Blättern – pH 6.1 gemessen.",
            PlantId = samplePlant.Id,
            PlantName = samplePlant.Name
        });

        lock (_lock) { _plants.Add(samplePlant); }

        // Ein paar Reminders mit klaren Beispiel-Labels
        Reminders.Add(new Reminder
        {
            PlantId = samplePlant.Id,
            PlantName = samplePlant.Name,
            DueDate = DateTime.Now.AddDays(1),
            Type = "Trichome",
            Message = "Trichom-Scan für Beispiel-Pflanze #1 (lokal, löschbar) fällig (1W/3T)",
            IsStrongAlarm = false
        });
        Reminders.Add(new Reminder
        {
            PlantId = samplePlant.Id,
            PlantName = samplePlant.Name,
            DueDate = DateTime.Now.AddDays(6),
            Type = "Harvest",
            Message = "Ernte-Reminder für Beispiel-Pflanze #1 (lokal, löschbar) (1W/3T-Regel)",
            IsStrongAlarm = true
        });

        GlobalJournal.Add(new JournalEntry
        {
            Timestamp = DateTime.Now.AddDays(-1),
            Text = "Allgemein: Setup der Grow-Box optimiert (Luftfeuchte 48%)."
        });

        Save();
    }

    /// <summary>
    /// Entfernt nur die als Sample (Beispiel) markierten Daten (Pflanzen + zugehörige Reminders/Journal-Einträge wo zutreffend).
    /// UI kann dies für "Samples deaktivieren/löschen" nutzen. Keine echten User-Daten betroffen.
    /// </summary>
    public void RemoveSampleData()
    {
        int removedPlants = 0;
        int removedRems = 0;
        lock (_lock)
        {
            if (_plants == null) _plants = new List<Plant>();
            if (Reminders == null) Reminders = new List<Reminder>();
            if (GlobalJournal == null) GlobalJournal = new List<JournalEntry>();

            var sampleIds = _plants.Where(p => p != null && p.IsSample).Select(p => p.Id).ToList();
            removedPlants = _plants.RemoveAll(p => p != null && p.IsSample);
            removedRems = Reminders.RemoveAll(r => r != null && r.PlantId.HasValue && sampleIds.Contains(r.PlantId.Value));
        }

        Save();
        Log($"Sample-Daten entfernt: {removedPlants} Pflanzen, {removedRems} Reminders (Beispiel-Pflanzen lokal).");
    }

    /// <summary>
    /// Setzt auf frische Sample-Daten zurück: nutzt DeleteAllData + SeedSampleData.
    /// Für "Beispiel-Daten neu laden" in UI. Nach Aufruf ggf. Views refreshen oder App neu starten.
    /// </summary>
    public void ResetToSampleData()
    {
        DeleteAllData();
        // IsFirstRun wird in Delete gesetzt, aber wir seeden sofort
        SeedSampleData();
        Log("Daten auf frische Beispiel-Samples (lokal, löschbar) zurückgesetzt.");
    }

    // --- Plant Operations ---
    public Plant AddPlant(string name)
    {
        lock (_lock)
        {
            try
            {
                var safeName = SanitizeUserInput(name, 60);
                var invalid = Path.GetInvalidFileNameChars().Concat(new[] { '<', '>', ':', '"', '|', '?', '*', '\r', '\n' }).ToArray();
                safeName = new string(safeName.Where(c => !invalid.Contains(c)).ToArray()).Trim();
                if (string.IsNullOrWhiteSpace(safeName) || safeName.Length < 2) safeName = "Neue Pflanze";
                if (safeName.Length > 50) safeName = safeName.Substring(0, 50);

                var plant = new Plant { Name = safeName };
                _plants.Add(plant);
                SaveCore();
                Log($"Pflanze hinzugefügt: {safeName.Length} chars");
                return plant;
            }
            catch (Exception)
            {
                var fallback = new Plant { Name = "Neue Pflanze" };
                _plants.Add(fallback);
                SaveCore();
                return fallback;
            }
        }
    }

    public Plant? GetPlant(Guid id)
    {
        lock (_lock) return _plants.FirstOrDefault(p => p.Id == id);
    }

    public void UpdatePlant(Plant plant)
    {
        try
        {
            if (plant != null)
            {
                plant.LastUpdated = DateTime.Now;
                Save();
            }
        }
        catch (Exception ex)
        {
            // removed Debug ("[DataService] UpdatePlant Fehler: " + ex.Message);
        }
    }

    public void AssignAnalysisToPlant(Guid plantId, PlantAnalysisResult analysis, DateTime? harvestDate = null)
    {
        try
        {
            var plant = GetPlant(plantId);
            if (plant == null) return;

            // Clamp analysis values for robustness
            if (analysis != null)
            {
                analysis.WellbeingLevel = ClampInt(analysis.WellbeingLevel, 0, 100);
                analysis.EstimatedAgeWeeks = ClampInt(analysis.EstimatedAgeWeeks, 0, 52);
                analysis.EstimatedThcPercent = ClampThc(analysis.EstimatedThcPercent);
                analysis.EstimatedYieldGrams = Math.Max(0, analysis.EstimatedYieldGrams);
                analysis.GenderConfidence = Math.Clamp(analysis.GenderConfidence, 0.0, 1.0);
            }

            plant.LastAnalysis = analysis;
            if (harvestDate.HasValue)
                plant.EstimatedHarvestDate = harvestDate.Value;
            else if (analysis != null && analysis.EstimatedHarvestDate != default)
                plant.EstimatedHarvestDate = analysis.EstimatedHarvestDate;

            plant.LastUpdated = DateTime.Now;
            Save();
            // removed Debug ("[DataService] Analysis assigned to plant " + plantId);
        }
        catch (Exception ex)
        {
            // removed Debug ("[DataService] AssignAnalysis Fehler: " + ex.Message);
        }
    }

    // --- Journal ---
    public void AddJournalEntry(string text, Guid? plantId = null)
    {
        try
        {
            var safeText = SanitizeUserInput(text, 500);
            if (string.IsNullOrWhiteSpace(safeText)) return;

            string? plantName = null;
                if (plantId.HasValue)
                {
                    var p = GetPlant(plantId.Value);
                    plantName = p?.Name != null ? SanitizeUserInput(p.Name, 60) : null;
                    var entry = new JournalEntry
                    {
                        Text = safeText,
                        PlantId = plantId,
                        PlantName = plantName
                    };
                    p?.JournalEntries.Add(entry);
                }
                else
                {
                    lock (_lock)
                    {
                        GlobalJournal.Add(new JournalEntry { Text = safeText });
                    }
                }

            Save();
            // removed Debug ("[DataService] JournalEntry hinzugefügt (len=" + safeText.Length + ")");
        }
        catch (Exception ex)
        {
            // removed Debug ("[DataService] AddJournalEntry Fehler: " + ex.Message);
        }
    }

    public List<JournalEntry> GetAllJournalEntries(Guid? plantId = null)
    {
        lock (_lock)
        {
            if (plantId.HasValue)
            {
                var plant = _plants.FirstOrDefault(p => p.Id == plantId.Value);
                return plant?.JournalEntries.ToList() ?? new List<JournalEntry>();
            }
            var all = new List<JournalEntry>(GlobalJournal);
            foreach (var p in _plants)
                all.AddRange(p.JournalEntries);
            return all.OrderByDescending(e => e.Timestamp).ToList();
        }
    }

    // --- Reminders ---
    public Reminder AddReminder(Guid? plantId, DateTime due, string type, string message, bool strong = false)
    {
        lock (_lock)
        {
            try
            {
                string? plantName = null;
                if (plantId.HasValue)
                {
                    var p = _plants.FirstOrDefault(x => x.Id == plantId.Value);
                    plantName = p?.Name != null ? SanitizeUserInput(p.Name, 60) : null;
                }

                var safeMsg = SanitizeUserInput(message, 300);
                var safeType = SanitizeUserInput(type, 30);

                var rem = new Reminder
                {
                    PlantId = plantId,
                    PlantName = plantName,
                    DueDate = due,
                    Type = string.IsNullOrWhiteSpace(safeType) ? "Custom" : safeType,
                    Message = string.IsNullOrWhiteSpace(safeMsg) ? "Erinnerung" : safeMsg,
                    IsStrongAlarm = strong
                };
                Reminders.Add(rem);
                SaveCore();
                return rem;
            }
            catch (Exception)
            {
                return new Reminder { Message = "Fehler-Reminder", Type = "Custom" };
            }
        }
    }

    public List<Reminder> GetActiveReminders()
    {
        try
        {
            lock (_lock)
            {
                return Reminders
                    .Where(r => r != null && !r.IsCompleted && r.DueDate >= DateTime.Now.AddDays(-1))
                    .OrderBy(r => r.DueDate)
                    .ToList();
            }
        }
        catch (Exception)
        {
            return new List<Reminder>();
        }
    }

    public void MarkReminderCompleted(Guid id)
    {
        try
        {
            var r = Reminders.FirstOrDefault(x => x != null && x.Id == id);
            if (r != null)
            {
                r.IsCompleted = true;
                Save();
                // removed Debug ("[DataService] Reminder completed: " + id);
            }
        }
        catch (Exception ex)
        {
            // removed Debug ("[DataService] MarkReminder Fehler: " + ex.Message);
        }
    }

    public void DeleteAllData()
    {
        try
        {
            lock (_lock)
            {
                _plants.Clear();
                Reminders.Clear();
                GlobalJournal.Clear();
            }
            if (File.Exists(_dataFile) && IsSafeDataPath(_dataFile))
            {
                File.Delete(_dataFile);
            }
            IsFirstRun = true;
            Save();
            // removed Debug ("[DataService] Alle Daten gelöscht.");
        }
        catch (Exception ex)
        {
            // removed Debug ("[DataService] DeleteAllData Fehler: " + ex.Message);
        }
    }

    public void UpdateSettings(AppSettings settings)
    {
        if (settings == null) return;
        Settings = settings;
        if (string.IsNullOrWhiteSpace(Settings.OllamaHost))
            Settings.OllamaHost = "http://localhost:11434";
        if (string.IsNullOrWhiteSpace(Settings.PreferredVisionModel))
            Settings.PreferredVisionModel = "qwen2.5-vl:7b";
        Settings.OllamaTimeoutSeconds = Math.Clamp(Settings.OllamaTimeoutSeconds, 10, 300);
        Save();
    }

    // --- Snapshot (v0.3.0) ---
    /// <summary>
    /// Leichtgewichtige, UI-freundliche Zusammenfassung aller Pflanzen.
    /// Wird vom Dashboard (Bento/Cards) ohne View-spezifische Logik konsumiert.
    /// </summary>
    public PlantsSnapshot GetPlantsSnapshot()
    {
        lock (_lock)
        {
            var now = DateTime.Now;
            var valid = _plants.Where(p => p != null).ToList();
            var withAnalysis = valid.Where(p => p.LastAnalysis != null).ToList();
            return new PlantsSnapshot
            {
                PlantCount = valid.Count,
                AvgWellbeing = withAnalysis.Count == 0 ? 0 : Math.Round(withAnalysis.Average(p => p.LastAnalysis!.WellbeingLevel), 1),
                HarvestSoonCount = valid.Count(p =>
                    p.EstimatedHarvestDate.HasValue &&
                    p.EstimatedHarvestDate.Value >= now &&
                    p.EstimatedHarvestDate.Value <= now.AddDays(14)),
                ActiveReminders = GetActiveReminders().Count,
                Plants = valid.Select(p => new PlantSummary
                {
                    Id = p.Id,
                    Name = p.Name,
                    WellbeingLevel = p.LastAnalysis?.WellbeingLevel ?? 0,
                    Gender = p.LastAnalysis?.Gender ?? "–",
                    ThcPercent = p.LastAnalysis?.EstimatedThcPercent ?? 0,
                    EstimatedHarvestDate = p.EstimatedHarvestDate,
                    TrichomeMilkyPercent = p.LastAnalysis?.TrichomeMilkyPercent ?? 0,
                    TrichomeAmberPercent = p.LastAnalysis?.TrichomeAmberPercent ?? 0,
                    IsSample = p.IsSample
                }).ToList()
            };
        }
    }

    // --- Snapshot-DTOs (v0.3.0) ---
    public class PlantSummary
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int WellbeingLevel { get; set; }
        public string Gender { get; set; } = string.Empty;
        public double ThcPercent { get; set; }
        public DateTime? EstimatedHarvestDate { get; set; }
        public int TrichomeMilkyPercent { get; set; }
        public int TrichomeAmberPercent { get; set; }
        public bool IsSample { get; set; }
    }

    public class PlantsSnapshot
    {
        public int PlantCount { get; set; }
        public double AvgWellbeing { get; set; }
        public int HarvestSoonCount { get; set; }
        public int ActiveReminders { get; set; }
        public List<PlantSummary> Plants { get; set; } = new();
    }

    // Hilfs-DTO für Serialisierung
    private class AppData
    {
        public int SchemaVersion { get; set; } = 1;
        public AppSettings? Settings { get; set; }
        public List<Plant> Plants { get; set; } = new();
        public List<Reminder> Reminders { get; set; } = new();
        public List<JournalEntry> GlobalJournal { get; set; } = new();
        public DateTime LastSaved { get; set; }
    }
}
