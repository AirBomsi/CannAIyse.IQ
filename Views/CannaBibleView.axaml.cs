using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using CannAlyse.Client.Services;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace CannAlyse.Client.Views;

/// <summary>
/// CannaBibleView: Erweiterte Suche + Multi-Kriterien + Browse für Strains/Symptoms.
/// Volle Integration lokaler Daten + Score-Logik aus KnowledgeService.
/// </summary>
public partial class CannaBibleView : UserControl
{
    private readonly KnowledgeService _knowledgeService = new();
    private readonly string _planFilePath;

    public CannaBibleView()
    {
        InitializeComponent();
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var cannDir = Path.Combine(appData, "CannAlyse");
        try
        {
            Directory.CreateDirectory(cannDir);
            Debug.WriteLine("[CannaBibleView] PlanDir: " + cannDir);
        }
        catch (Exception ex) { Debug.WriteLine("[CannaBibleView] Dir Fehler: " + ex.Message); }
        _planFilePath = Path.Combine(cannDir, "app_plan.txt");

        // Zeige initial kurze Info zu Datenumfang
        if (ResultText != null)
            ResultText.Text = "CannaBible bereit (lokal). 20 Strains • 15 Symptoms mit Kriterien, Causes & Fixes.\n\n" +
                              "Tipp: Kriterien + Symptome eingeben. Multi-Kriterien-Score ≥3 für verlässliche probabilistische Ergebnisse.";

        LoadPlan();
    }

    private void LoadPlan()
    {
        try
        {
            var ds = DataService.Instance;
            if (!string.IsNullOrEmpty(_planFilePath) && File.Exists(_planFilePath))
            {
                // Path guard
                var full = Path.GetFullPath(_planFilePath);
                if (ds.IsSafeDataPath(full))
                {
                    var text = File.ReadAllText(_planFilePath);
                    if (PlanEditor != null) PlanEditor.Text = DataService.SanitizeUserInput(text, 50000);
                    if (PlanStatus != null) PlanStatus.Text = "Plan aus lokaler Datei geladen.";
                    Debug.WriteLine("[CannaBibleView] Plan geladen.");
                    return;
                }
            }

            var defaultPlan = @"# CannAlyse.io – FINAL PHASE v0.2.0

**Plattform**: Windows-first (Avalonia .NET 9) | **Privacy**: 100% lokal

## Status
- Phasen 1–5: abgeschlossen (siehe erledigt.md)
- FINAL PHASE: in Umsetzung (siehe FINALISIERUNGS_PLAN.md, AUDIT_REPORT.md)

## Features
- Bildanalyse via Ollama (Fallback lokal simuliert, klar gekennzeichnet)
- LIVE Trichom-Scan: **Beta/simuliert** auf Desktop (echte Kamera → v0.3 Mobile)
- CannaBible: 20 Strains, 15 Symptoms, ≥3 unabhängige Kriterien
- Grow-Management: Multi-Plant, Journal, 1W/3T-Reminders, Alarme, Export

## Hinweise
- Ollama: Einstellungen → Modell wählen + 'Ollama testen'
- Plan editierbar, gespeichert unter %APPDATA%\CannAlyse\app_plan.txt";


            if (PlanEditor != null) PlanEditor.Text = defaultPlan;
            if (PlanStatus != null) PlanStatus.Text = "Standard-Plan (grok.com Projekt) geladen (editierbar & persistent).";
        }
        catch (Exception ex)
        {
            if (PlanStatus != null) PlanStatus.Text = "Fehler beim Laden: " + ex.Message;
            Debug.WriteLine("[CannaBibleView] LoadPlan Fehler: " + ex.Message);
        }
    }

    private void OnSavePlanClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var ds = DataService.Instance;
            if (PlanEditor != null)
            {
                var safeContent = DataService.SanitizeUserInput(PlanEditor.Text ?? "", 100000);
                var full = Path.GetFullPath(_planFilePath);
                if (ds.IsSafeDataPath(full))
                {
                    File.WriteAllText(_planFilePath, safeContent);
                    if (PlanStatus != null) PlanStatus.Text = "Plan lokal gespeichert: " + _planFilePath;
                    Debug.WriteLine("[CannaBibleView] Plan gespeichert.");
                }
                else
                {
                    if (PlanStatus != null) PlanStatus.Text = "Speichern blockiert (Pfad unsicher).";
                }
            }
        }
        catch (Exception ex)
        {
            if (PlanStatus != null) PlanStatus.Text = "Fehler beim Speichern: " + ex.Message;
            Debug.WriteLine("[CannaBibleView] SavePlan Fehler: " + ex.Message);
        }
    }

    private async void OnSearchClick(object? sender, RoutedEventArgs e)
    {
        await PerformSearch();
    }

    private async void OnSearchKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            await PerformSearch();
    }

    private async System.Threading.Tasks.Task PerformSearch()
    {
        try
        {
            var query = DataService.SanitizeUserInput(SearchBox?.Text, 200) ?? "";
            var age = DataService.ClampInt((int)(CritAge?.Value ?? 6), 0, 52);
            var thc = DataService.ClampThc((double)(CritThc?.Value ?? 18));
            var trich = DataService.ClampInt((int)(CritTrich?.Value ?? 60), 0, 100);
            var gender = (CritGender?.SelectedIndex == 0) ? "weiblich" : "männlich";

            // Symptome aus extra TextBox (komma-separiert) + sanitize
            var symText = DataService.SanitizeUserInput((SymptomBox?.Text ?? "").Trim(), 300) ?? "";
            var symptomsList = string.IsNullOrWhiteSpace(symText)
                ? Array.Empty<string>()
                : symText.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                         .Select(s => DataService.SanitizeUserInput(s, 50) ?? "").Where(s => !string.IsNullOrWhiteSpace(s)).Take(8).ToArray();

            var criteria = new
            {
                Query = query,
                AgeWeeks = age,
                ThcEstimate = thc,
                TrichomeStatus = $"{trich}% milchig",
                Gender = gender,
                Symptoms = symptomsList
            };

            var match = await _knowledgeService.MatchAgainstKnowledgeBaseAsync(criteria);

            if (ResultText != null)
                ResultText.Text = $"Suche: \"{query}\"\n" +
                                  $"Kriterien: Alter {age}w | THC {thc}% | Trichome {trich}% | {gender}\n" +
                                  $"Symptome: {(symptomsList.Any() ? string.Join(", ", symptomsList) : "–")}\n\n" +
                                  $"{match}\n\n" +
                                  "Hinweis: Lokale Multi-Kriterien-Logik aktiv. ≥3 Kriterien = probabilistische Empfehlung.";
            Debug.WriteLine("[CannaBibleView] Search OK.");
        }
        catch (Exception ex)
        {
            if (ResultText != null)
                ResultText.Text = "Fehler: " + ex.Message + "\n\nNur lokale Daten werden verwendet (Privacy).";
            if (PlanStatus != null) PlanStatus.Text = "Suchfehler (UI): " + ex.Message;
            Debug.WriteLine("[CannaBibleView] PerformSearch Fehler: " + ex.Message);
        }
    }

    // Neue Handler für erweiterte Buttons (Browse + Lookup)
    private void OnBrowseStrainsClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var all = _knowledgeService.GetAllStrains();
            var text = "🌿 ALLE 20 STRAINS (lokal):\n\n";
            foreach (var s in all.Take(10))
            {
                var eff = DataService.SanitizeUserInput(s.Effects, 50) ?? "";
                if (eff.Length > 47) eff = eff.Substring(0, 47) + "...";
                text += $"• {s.Name} ({s.Type}) THC {s.ThcMin}-{s.ThcMax}% | {s.FloweringWeeks}w | {eff}\n";
            }
            if (all.Count > 10) text += $"... + {all.Count - 10} weitere. Nutze Suche für Details.\n";
            if (ResultText != null) ResultText.Text = text + "\n" + _knowledgeService.GetRandomSuggestions();
        }
        catch (Exception ex)
        {
            if (ResultText != null) ResultText.Text = "Browse Fehler: " + ex.Message;
            Debug.WriteLine("[CannaBibleView] BrowseStrains: " + ex.Message);
        }
    }

    private void OnBrowseSymptomsClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var all = _knowledgeService.GetAllSymptoms();
            var text = "🔬 ALLE 15 SYMPTOMS + KRITERIEN + FIXES (lokal):\n\n";
            foreach (var s in all.Take(8))
                text += $"• {s.Name}\n  Ursachen: {string.Join(" | ", s.TypicalCauses.Take(2))}\n  Fixes: {string.Join(" | ", s.Fixes.Take(2))}\n\n";
            if (all.Count > 8) text += $"... + {all.Count - 8} weitere.\n";
            if (ResultText != null) ResultText.Text = text;
        }
        catch (Exception ex)
        {
            if (ResultText != null) ResultText.Text = "Browse Fehler: " + ex.Message;
            Debug.WriteLine("[CannaBibleView] BrowseSymptoms: " + ex.Message);
        }
    }

    private async void OnLookupClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var name = DataService.SanitizeUserInput(SearchBox?.Text ?? "", 50) ?? "";
            if (string.IsNullOrWhiteSpace(name))
            {
                if (ResultText != null) ResultText.Text = "Bitte Strain- oder Symptom-Namen in die Suche eingeben und 'Lookup' klicken.";
                return;
            }
            var res = _knowledgeService.LookupByName(name);
            if (ResultText != null) ResultText.Text = "LOOKUP: " + res + "\n\n" + _knowledgeService.PerformMultiCriteriaMatch(new { Query = name }, name);
        }
        catch (Exception ex)
        {
            if (ResultText != null) ResultText.Text = "Lookup Fehler: " + ex.Message;
            Debug.WriteLine("[CannaBibleView] Lookup: " + ex.Message);
        }
    }

    public void SetSearchQuery(string query)
    {
        if (SearchBox != null) SearchBox.Text = query;
        // Auto trigger search
        _ = PerformSearch();
    }

    private void OnRandomTipClick(object? sender, RoutedEventArgs e)
    {
        if (ResultText != null)
            ResultText.Text = "🎲 ZUFALLS-TIPP (lokal):\n" + _knowledgeService.GetRandomSuggestions() +
                              "\n\nTipp: Für bessere Ergebnisse konkrete Kriterien (Alter, THC, Symptome) + Suche verwenden.";
    }
}
