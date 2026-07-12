using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using CannAlyse.Client.Models;

namespace CannAlyse.Client.Services;

/// <summary>
/// Echter lokaler Export + Teilen-Service.
/// Speichert JSON-Reports, TXT-Berichte und anonymisierte Snippets in 
///   %APPDATA%\CannAlyse\exports\
/// Keine Netzwerk-Uploads. Teilen = lokale Datei + Clipboard-Option.
/// </summary>
public static class ExportService
{
    private static readonly string ExportDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "CannAlyse", "exports");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    static ExportService()
    {
        try
        {
            var fullDir = Path.GetFullPath(ExportDir);
            // Security: ensure under AppData
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var safeRoot = Path.GetFullPath(Path.Combine(appData, "CannAlyse"));
            if (!fullDir.StartsWith(safeRoot, StringComparison.OrdinalIgnoreCase))
            {
                Debug.WriteLine("[ExportService] Unsafe ExportDir blocked!");
                return;
            }
            Directory.CreateDirectory(ExportDir);
            Debug.WriteLine("[ExportService] ExportDir: " + ExportDir);
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[ExportService] Ctor Fehler: " + ex.Message);
        }
    }

    public static string GetExportDirectory() => ExportDir;

    /// <summary>
    /// Vollständiger lokaler Daten-Export (alle Pflanzen + Journal + Reminders) als JSON.
    /// </summary>
    public static string ExportAllData()
    {
        try
        {
            var dataSvc = DataService.Instance;
            if (dataSvc.Plants == null || dataSvc.Plants.Count == 0)
            {
                Debug.WriteLine("[ExportService] ExportAllData: keine Daten, leeren Export.");
            }
            var export = new
            {
                ExportedAt = DateTime.Now,
                Plants = dataSvc.Plants ?? new List<Plant>(),
                Reminders = dataSvc.Reminders ?? new List<Reminder>(),
                GlobalJournal = dataSvc.GlobalJournal ?? new List<JournalEntry>(),
                Version = "CannAlyse.io 0.2.1"
            };

            var fileName = $"cannalyse_full_export_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            // Sanitize filename
            fileName = DataService.SanitizeFileName(fileName, "export.json");
            var path = Path.Combine(ExportDir, fileName);
            var json = JsonSerializer.Serialize(export, JsonOpts);
            File.WriteAllText(path, json);
            Debug.WriteLine("[ExportService] ExportAllData: " + path);
            return path;
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[ExportService] ExportAllData Fehler: " + ex.Message);
            return string.Empty;
        }
    }

    /// <summary>
    /// Generiert einen schönen Text-Bericht für eine Pflanze (oder letzte).
    /// </summary>
    public static string GenerateTextReport(Plant? plant = null)
    {
        try
        {
            var dataSvc = DataService.Instance;
            plant ??= (dataSvc.Plants != null && dataSvc.Plants.Any()) ? dataSvc.Plants.LastOrDefault() : null;

            var sb = new StringBuilder();
            sb.AppendLine("CannAlyse.io – Lokaler Bericht");
            sb.AppendLine("================================");
            sb.AppendLine($"Erstellt: {DateTime.Now:dd.MM.yyyy HH:mm}");
            sb.AppendLine("Alle Daten 100% lokal & privat.");
            sb.AppendLine();

            if (plant == null)
            {
                sb.AppendLine("Keine Pflanzendaten vorhanden.");
                return sb.ToString();
            }

            var safeName = DataService.SanitizeUserInput(plant.Name, 60);
            sb.AppendLine($"Pflanze: {safeName}");
            sb.AppendLine($"Angelegt: {plant.Created:dd.MM.yyyy}");
            sb.AppendLine($"Letzte Aktualisierung: {plant.LastUpdated?.ToString("dd.MM.yyyy HH:mm") ?? "–"}");
            sb.AppendLine();

            if (plant.LastAnalysis != null)
            {
                var a = plant.LastAnalysis;
                sb.AppendLine("Letzte Analyse:");
                sb.AppendLine($"  Alter: {a.EstimatedAgeWeeks} Wochen");
                sb.AppendLine($"  Geschätzter Ertrag: {a.EstimatedYieldGrams} g");
                sb.AppendLine($"  THC: {a.EstimatedThcPercent}%");
                sb.AppendLine($"  Trichome: {DataService.SanitizeUserInput(a.TrichomeStatus, 100)}");
                sb.AppendLine($"  Geschlecht: {DataService.SanitizeUserInput(a.Gender, 20)} (Conf {Math.Clamp(a.GenderConfidence, 0.0, 1.0) * 100:0}%)");
                sb.AppendLine($"  Wohlbefinden: {a.WellbeingLevel}%");
                sb.AppendLine($"  Empfehlung: {DataService.SanitizeUserInput(a.Recommendation, 200)}");
                if (plant.EstimatedHarvestDate.HasValue)
                    sb.AppendLine($"  Geplante Ernte: {plant.EstimatedHarvestDate.Value:dd.MM.yyyy}");
                sb.AppendLine();
            }

            sb.AppendLine("Journal-Einträge:");
            var journals = (plant.JournalEntries != null && plant.JournalEntries.Any()) ? plant.JournalEntries : dataSvc.GetAllJournalEntries(plant.Id);
            if (journals == null || !journals.Any())
                sb.AppendLine("  (keine)");
            else
                foreach (var j in journals.OrderByDescending(x => x.Timestamp).Take(10))
                    sb.AppendLine($"  • {DataService.SanitizeUserInput(j.ToString(), 120)}");

            sb.AppendLine();
            sb.AppendLine("Privacy: Dieser Bericht wurde lokal generiert. Keine Daten verlassen dieses Gerät.");
            return sb.ToString();
        }
        catch (Exception ex)
        {
            DataService.Instance.Log("Export report error", isError: true);
            return "Fehler beim Generieren des Berichts (lokal).";
        }
    }

    /// <summary>
    /// Speichert einen Text-Bericht als .txt Datei.
    /// </summary>
    public static string ExportReportAsText(Plant? plant = null)
    {
        try
        {
            var content = GenerateTextReport(plant);
            var baseName = DataService.SanitizeFileName(plant?.Name ?? "report", "report");
            var fileName = $"bericht_{baseName}_{DateTime.Now:yyyyMMdd_HHmm}.txt";
            var path = Path.Combine(ExportDir, fileName);
            File.WriteAllText(path, content, Encoding.UTF8);
            Debug.WriteLine("[ExportService] ExportReportAsText: " + path);
            return path;
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[ExportService] ExportReportAsText Fehler: " + ex.Message);
            return string.Empty;
        }
    }

    /// <summary>
    /// Anonymisiertes Snippet für "Teilen" (nur Kriterien, keine Namen/IDs).
    /// Speichert lokal + gibt Inhalt zurück (für Clipboard).
    /// </summary>
    public static (string path, string content) ExportAnonymousSnippet(Plant? plant)
    {
        try
        {
            var dataSvc = DataService.Instance;
            plant ??= (dataSvc.Plants != null && dataSvc.Plants.Any()) ? dataSvc.Plants.LastOrDefault() : null;

            var anon = new
            {
                ts = DateTime.Now.ToString("yyyy-MM-dd"),
                age_weeks = plant?.LastAnalysis?.EstimatedAgeWeeks ?? 0,
                thc = DataService.ClampThc(plant?.LastAnalysis?.EstimatedThcPercent ?? 0),
                trichome = DataService.SanitizeUserInput(plant?.LastAnalysis?.TrichomeStatus ?? "", 80),
                gender = DataService.SanitizeUserInput(plant?.LastAnalysis?.Gender ?? "", 20),
                wellbeing = Math.Clamp(plant?.LastAnalysis?.WellbeingLevel ?? 0, 0, 100),
                yield_est = Math.Max(0, plant?.LastAnalysis?.EstimatedYieldGrams ?? 0)
            };

            var json = JsonSerializer.Serialize(anon, JsonOpts);
            var fileName = DataService.SanitizeFileName($"anon_snippet_{DateTime.Now:yyyyMMdd_HHmmss}.json", "anon.json");
            var path = Path.Combine(ExportDir, fileName);
            File.WriteAllText(path, json);
            Debug.WriteLine("[ExportService] ExportAnonymousSnippet erstellt.");
            return (path, json);
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[ExportService] ExportAnonymousSnippet Fehler: " + ex.Message);
            return (string.Empty, "{}");
        }
    }

    /// <summary>
    /// Löscht alle Export-Dateien (für DeleteData).
    /// </summary>
    public static void ClearExports()
    {
        try
        {
            var full = Path.GetFullPath(ExportDir);
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (!full.StartsWith(Path.GetFullPath(Path.Combine(appData, "CannAlyse")), StringComparison.OrdinalIgnoreCase))
                return;
            if (Directory.Exists(ExportDir))
            {
                foreach (var f in Directory.GetFiles(ExportDir))
                {
                    try { File.Delete(f); } catch { }
                }
            }
            Debug.WriteLine("[ExportService] ClearExports ausgeführt.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[ExportService] ClearExports Fehler: " + ex.Message);
        }
    }
}
