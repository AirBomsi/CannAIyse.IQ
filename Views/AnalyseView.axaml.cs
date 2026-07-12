using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using CannAlyse.Client.Models;
using CannAlyse.Client.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace CannAlyse.Client.Views;

/// <summary>
/// AnalyseView: Drag & Drop Image Upload, Analyse, LIVE-Scan, Result cards.
/// Vollständig lokal. "Stoner Premium" Design.
/// </summary>
public partial class AnalyseView : UserControl
{
    private readonly LocalAiService _aiService = new();
    private readonly KnowledgeService _knowledgeService = new();
    private string? _currentImagePath;
    private int _currentStep = 1;

    public AnalyseView()
    {
        InitializeComponent();
    }

    #region Drag & Drop

    private void OnDragEnter(object? sender, DragEventArgs e)
    {
        if (e.Data.Contains(DataFormats.Files))
        {
            DragDropArea.Classes.Add("drag-over");
            UploadIcon.Classes.Add("drag-over");
            e.DragEffects = DragDropEffects.Copy;
        }
    }

    private void OnDragLeave(object? sender, DragEventArgs e)
    {
        DragDropArea.Classes.Remove("drag-over");
        UploadIcon.Classes.Remove("drag-over");
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        DragDropArea.Classes.Remove("drag-over");
        UploadIcon.Classes.Remove("drag-over");

        if (e.Data.Contains(DataFormats.Files))
        {
            var files = await e.Data.GetFilesAsync();
            if (files.Count > 0)
            {
                await LoadImageFile(files[0]);
            }
        }
    }

    private void OnDragDropAreaClick(object? sender, PointerPressedEventArgs e)
    {
        _ = PickImageFile();
    }

    private async Task PickImageFile()
    {
        try
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null) return;

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Pflanzenfoto auswählen (lokal)",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Bilder") { Patterns = new[] { "*.jpg", "*.jpeg", "*.png", "*.bmp", "*.webp" } },
                    new FilePickerFileType("Alle Dateien") { Patterns = new[] { "*.*" } }
                }
            });

            if (files.Count > 0)
            {
                await LoadImageFile(files[0]);
            }
        }
        catch (Exception ex)
        {
            await ShowError("Datei-Picker Fehler", ex.Message);
        }
    }

    private async Task LoadImageFile(IStorageFile file)
    {
        try
        {
            var path = file.TryGetLocalPath() ?? file.Path.LocalPath;
            var validated = DataService.ValidateAndNormalizeImagePath(path);
            if (validated == null)
            {
                SetStatus("Ungültiges Bild (nur .jpg/.jpeg/.png/.bmp/.webp, max 20MB).", true);
                return;
            }

            _currentImagePath = validated;
            SelectedFileInfo.Text = $"Ausgewählt: {Path.GetFileName(_currentImagePath)} ({(new FileInfo(_currentImagePath).Length / 1024)} KB)";
            await LoadLocalImagePreview(_currentImagePath);

            // Show preview and file actions
            ImagePreviewBorder.IsVisible = true;
            FileActionsPanel.IsVisible = true;
            DragDropArea.IsVisible = false;

            // Update stepper
            UpdateStepper(2);

            AnalyzeButton.IsEnabled = true;
            SetStatus("Bild geladen. Klicke 'Analysieren' für echte lokale KI (Ollama) oder Fallback (lokal simuliert).");
        }
        catch (Exception ex)
        {
            SetStatus("Fehler beim Laden: " + ex.Message, true);
        }
    }

    private async void OnRemoveImageClick(object? sender, RoutedEventArgs e)
    {
        _currentImagePath = null;
        ImagePreview.Source = null;
        ImagePreviewBorder.IsVisible = false;
        FileActionsPanel.IsVisible = false;
        DragDropArea.IsVisible = true;
        AnalyzeButton.IsEnabled = false;
        UpdateStepper(1);
        SetStatus("Bild entfernt. Ziehe ein neues Bild hierher oder klicke zum Auswählen.");
    }

    private async Task LoadLocalImagePreview(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || ImagePreview == null || !File.Exists(path))
        {
            if (AnalysisStatus != null && !string.IsNullOrWhiteSpace(path))
                SetStatus("Vorschau: Ungültiger oder fehlender Pfad.", true);
            return;
        }

        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (!new[] { ".jpg", ".jpeg", ".png", ".bmp", ".webp" }.Contains(ext))
        {
            SetStatus("Vorschau nur für erlaubte Bild-Extensions.", true);
            return;
        }

        try
        {
            await Task.Run(() =>
            {
                var bmp = new Bitmap(path);
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    if (ImagePreview != null)
                        ImagePreview.Source = bmp;
                });
            });
        }
        catch (Exception ex)
        {
            SetStatus("Vorschau konnte nicht geladen werden: " + ex.Message, true);
        }
    }

    #endregion

    #region Analyse

    private async void OnAnalyzeClick(object? sender, RoutedEventArgs e)
    {
        if (AnalyzeButton != null) AnalyzeButton.IsEnabled = false;
        if (RemoveImageButton != null) RemoveImageButton.IsEnabled = false;

        UpdateStepper(3);
        SetStatus("🔄 Bild wird verarbeitet (Base64 lokal) + Analyse läuft via Ollama auf localhost:11434. Bitte warten (kann 5–40s bei Vision-Modell dauern)...");

        // Show AI progress
        AIAnalysisProgressContainer.IsVisible = true;
        AIAnalysisProgress.IsIndeterminate = true;
        AIAnalysisStatus.Text = "Initialisiere lokales KI-Modell...";

        try
        {
            var path = DataService.ValidateAndNormalizeImagePath(_currentImagePath);
            if (string.IsNullOrWhiteSpace(path))
            {
                SetStatus("Kein gültiges Bild – Fallback-Analyse (lokal simuliert / Beispiel-Werte) wird verwendet. Wähle Bild für echte Ollama-Analyse.", true);
            }
            else
            {
                SetStatus("Bild validiert. Analyse läuft...");
            }

            var result = await _aiService.AnalyzeImageAsync(path ?? string.Empty);

            // Knowledge match
            var knowledge = await _knowledgeService.MatchAgainstKnowledgeBaseAsync(new
            {
                Query = result.StrainHints,
                AgeWeeks = result.EstimatedAgeWeeks,
                ThcEstimate = result.EstimatedThcPercent,
                TrichomeStatus = result.TrichomeStatus,
                Gender = result.Gender,
                Symptoms = result.Symptoms,
                Wellbeing = result.WellbeingLevel,
                StrainHints = result.StrainHints
            });

            UpdateResultUI(result);

            bool isReal = !result.IsFallback && !string.IsNullOrEmpty(result.SourceModel) && result.SourceModel != "fallback-local";
            string sourceNote = isReal
                ? $"✓ Echte lokale KI-Analyse (Ollama: {result.SourceModel})"
                : $"⚠️ Fallback-Modus ({result.SourceModel}). Ollama prüfen: Einstellungen → 'Ollama testen' oder `ollama pull qwen2.5-vl:7b`.";

            SetStatus(sourceNote);
            if (AnalysisSourceNote != null) AnalysisSourceNote.Text = sourceNote + " | Bilder: 100% lokal, keine externen Uploads.";

            // Show trichome gauge
            UpdateTrichomeDisplay(result.TrichomeStatus);
            TrichomeGaugeContainer.IsVisible = true;

            // Hide AI progress
            AIAnalysisProgressContainer.IsVisible = false;

            // Show results
            ResultsContainer.IsVisible = true;
            UpdateStepper(5);

            var symptomsText = (result.Symptoms != null && result.Symptoms.Any()) ? string.Join(", ", result.Symptoms) : "–";
            var full = $"Analyse abgeschlossen (100% lokal):\n\n" +
                       $"Alter: {result.EstimatedAgeWeeks} Wochen\n" +
                       $"Ertrag: {result.EstimatedYieldGrams} g\n" +
                       $"THC: {result.EstimatedThcPercent} %\n" +
                       $"Trichome: {result.TrichomeStatus} (clear/milky/amber)\n" +
                       $"Geschlecht: {result.Gender} (Confidence: {(result.GenderConfidence * 100):0.0}%)\n" +
                       $"Wohlbefinden: {result.WellbeingLevel}%\n" +
                       $"Symptome: {symptomsText}\n" +
                       $"Strain-Hinweise: {result.StrainHints}\n" +
                       $"Notizen: {result.HealthNotes}\n" +
                       $"Empfehlung: {result.Recommendation}\n\n" +
                       _aiService.EstimateHarvestAndScheduleReminders(result.EstimatedHarvestDate) +
                       "\n\n" + knowledge +
                       $"\n\nQuelle: {result.FullReport}";

            await ShowDialog("Lokale Analyse-Ergebnisse", full);

            // Save to Grow Room
            await SaveAnalysisToGrowRoom(result);

            ExportButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            SetStatus("Fehler bei Analyse.", true);
            Debug.WriteLine("[AnalyseView] Analyse Fehler: " + ex.Message);
            await ShowError("Analyse-Fehler", ex.Message + "\n\nHinweis: Bei Problemen Ollama prüfen (ollama list).");
        }
        finally
        {
            if (AnalyzeButton != null) AnalyzeButton.IsEnabled = true;
            if (RemoveImageButton != null) RemoveImageButton.IsEnabled = true;
            AIAnalysisProgressContainer.IsVisible = false;
        }
    }

    private void UpdateTrichomeDisplay(string? trichomeStatus)
    {
        int milky = 0, amber = 0, clear = 0;

        if (!string.IsNullOrWhiteSpace(trichomeStatus))
        {
            var parts = trichomeStatus.Split(new[] { ',', '/', ';', '|' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                var lower = part.ToLowerInvariant().Trim();
                var num = ExtractPercentage(part);
                if (lower.Contains("milk") || lower.Contains("milch"))
                    milky = num > 0 ? num : milky;
                else if (lower.Contains("amber") || lower.Contains("bernstein"))
                    amber = num > 0 ? num : amber;
                else if (lower.Contains("clear") || lower.Contains("klar"))
                    clear = num > 0 ? num : clear;
            }
        }

        // Default fallback
        if (milky == 0 && amber == 0 && clear == 0)
        {
            milky = 55; amber = 18; clear = 27;
        }

        // Normalize to 100%
        var total = milky + amber + clear;
        if (total > 0)
        {
            milky = (int)Math.Round(milky * 100.0 / total);
            amber = (int)Math.Round(amber * 100.0 / total);
            clear = 100 - milky - amber;
        }

        UpdateTrichomeSegment(MilkySegment, MilkyPercent, milky, "#2EC942");
        UpdateTrichomeSegment(AmberSegment, AmberPercent, amber, "#D4A574");
        UpdateTrichomeSegment(ClearSegment, ClearPercent, clear, "#8A847C");

        string note = "";
        if (amber > 30) note = "Erntezeitpunkt: Optimal – hoher Bernstein-Anteil für entspannende Wirkung";
        else if (amber > 15) note = "Erntezeitpunkt: Spät – überwiegend milchige Trichome, beginnende Bernsteinfärbung";
        else if (milky > 60) note = "Erntezeitpunkt: Früh – überwiegend klare/milchige Trichome, eher energetische Wirkung";
        else note = "Erntezeitpunkt: Prüfen – Trichome noch überwiegend klar";

        if (TrichomeNote != null) TrichomeNote.Text = note;
    }

    private int ExtractPercentage(string text)
    {
        var digits = new string(text.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out var n) ? n : 0;
    }

    private void UpdateTrichomeSegment(Border? segment, TextBlock? percentText, int percent, string color)
    {
        if (segment != null)
        {
            segment.Width = Math.Max(20, percent * 2.5);
            segment.Background = new SolidColorBrush(Color.Parse(color));
        }
        if (percentText != null)
            percentText.Text = $"{percent}%";
    }

    private void UpdateStepper(int step)
    {
        _currentStep = step;

        // Step 1
        Step1Circle.Classes.Set("active", step >= 1);
        Step1Number.Classes.Set("active", step >= 1);
        Step1Label.Classes.Set("active", step >= 1);
        Step1Circle.Classes.Set("completed", step > 1);
        Step1Number.Classes.Set("completed", step > 1);
        Step1Label.Classes.Set("completed", step > 1);
        Step1Connector.Classes.Set("active", step > 1);

        // Step 2
        Step2Circle.Classes.Set("active", step >= 2);
        Step2Number.Classes.Set("active", step >= 2);
        Step2Label.Classes.Set("active", step >= 2);
        Step2Circle.Classes.Set("completed", step > 2);
        Step2Number.Classes.Set("completed", step > 2);
        Step2Label.Classes.Set("completed", step > 2);
        Step2Connector.Classes.Set("active", step > 2);

        // Step 3
        Step3Circle.Classes.Set("active", step >= 3);
        Step3Number.Classes.Set("active", step >= 3);
        Step3Label.Classes.Set("active", step >= 3);
        Step3Circle.Classes.Set("completed", step > 3);
        Step3Number.Classes.Set("completed", step > 3);
        Step3Label.Classes.Set("completed", step > 3);
        Step3Connector.Classes.Set("active", step > 3);

        // Step 4
        Step4Circle.Classes.Set("active", step >= 4);
        Step4Number.Classes.Set("active", step >= 4);
        Step4Label.Classes.Set("active", step >= 4);
        Step4Circle.Classes.Set("completed", step > 4);
        Step4Number.Classes.Set("completed", step > 4);
        Step4Label.Classes.Set("completed", step > 4);
        Step4Connector.Classes.Set("active", step > 4);

        // Step 5
        Step5Circle.Classes.Set("active", step >= 5);
        Step5Number.Classes.Set("active", step >= 5);
        Step5Label.Classes.Set("active", step >= 5);
        Step5Circle.Classes.Set("completed", false);
        Step5Number.Classes.Set("completed", false);
        Step5Label.Classes.Set("completed", false);
    }

    private async Task SaveAnalysisToGrowRoom(PlantAnalysisResult result)
    {
        try
        {
            var dataSvc = DataService.Instance;
            Plant? target = (dataSvc?.Plants != null && dataSvc.Plants.Count > 0) ? dataSvc.Plants.LastOrDefault() : null;
            if (target == null)
            {
                target = dataSvc?.AddPlant("Aus Analyse erstellt") ?? new Plant { Name = "Aus Analyse erstellt" };
            }

            if (dataSvc != null)
            {
                dataSvc.AssignAnalysisToPlant(target.Id, result, result.EstimatedHarvestDate);
                HarvestScheduler.ScheduleHarvestReminders(dataSvc, target.Id, target.Name, result.EstimatedHarvestDate);

                var shortEntry = $"Analyse: {result.Gender}, {result.EstimatedAgeWeeks}w, THC {result.EstimatedThcPercent}%, Trichome {result.TrichomeStatus}. Empfehlung: {result.Recommendation}";
                dataSvc.AddJournalEntry(shortEntry, target.Id);
            }

            if (result.Gender?.ToLower().Contains("männ") == true && dataSvc != null)
            {
                dataSvc.AddReminder(target.Id, DateTime.Now.AddMinutes(2), "Gender", $"Männliche Pflanze '{target.Name}' – trennen!", strong: true);
                HarvestScheduler.ScheduleGenderFollowUps(dataSvc, target.Id, target.Name);
            }
        }
        catch (Exception saveEx)
        {
            DataService.Instance.Log("AnalyseView save: " + saveEx.GetType().Name, isError: true);
        }
    }

    #endregion

    #region Result UI

    private void UpdateResultUI(PlantAnalysisResult result)
    {
        if (ResAge != null) ResAge.Text = $"{result.EstimatedAgeWeeks} Wochen";
        if (ResYield != null) ResYield.Text = $"{result.EstimatedYieldGrams} g";
        if (ResThc != null) ResThc.Text = $"{result.EstimatedThcPercent} %";
        if (ResTrichome != null) ResTrichome.Text = result.TrichomeStatus;

        string genderDisplay = result.Gender;
        if (result.GenderConfidence > 0.1)
            genderDisplay += $" ({(result.GenderConfidence * 100):0}%)";
        if (ResGender != null) ResGender.Text = genderDisplay;

        if (ResWellbeing != null) ResWellbeing.Text = $"{result.WellbeingLevel} %";
        if (ResRecommendation != null) ResRecommendation.Text = result.Recommendation;

        var symptoms = (result.Symptoms != null && result.Symptoms.Count > 0)
            ? string.Join(", ", result.Symptoms)
            : "–";
        if (ResSymptoms != null) ResSymptoms.Text = symptoms;
        if (ResStrain != null) ResStrain.Text = string.IsNullOrWhiteSpace(result.StrainHints) ? "–" : result.StrainHints;
    }

    #endregion

    #region Other Handlers

    private async void OnLiveTrichomClick(object? sender, RoutedEventArgs e)
    {
        var live = _aiService.SimulateLiveTrichomeScanBeta();
        var reminders = _aiService.EstimateHarvestAndScheduleReminders(DateTime.Now.AddDays(4));
        await ShowDialog("LIVE Trichom-Scan (Beta, simuliert)", live + "\n\n" + reminders);
    }

    private async void OnGenderAlarmClick(object? sender, RoutedEventArgs e)
    {
        var parent = this.VisualRoot as Window;
        await AlarmService.TriggerGenderAlarmAsync(parent);

        var data = DataService.Instance;
        data.AddReminder(null, DateTime.Now.AddMinutes(1), "Gender", "Geschlechts-Alarm protokolliert (lokal simuliert)", strong: true);
    }

    private async void OnExportClick(object? sender, RoutedEventArgs e)
    {
        await ShowDialog("Export", "Export-Funktion kommt in v0.3 (JSON/PDF).");
    }

    private async Task ShowDialog(string title, string message)
    {
        var dlg = new Window
        {
            Title = title,
            Width = 520,
            Height = 380,
            Content = new ScrollViewer
            {
                Content = new TextBlock
                {
                    Text = message,
                    Margin = new Thickness(16),
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 13,
                    Foreground = new SolidColorBrush(Color.Parse("#F5F0E8"))
                }
            }
        };
        var parent = this.VisualRoot as Window;
        if (parent != null) await dlg.ShowDialog(parent);
        else dlg.Show();
    }

    private async Task ShowError(string title, string msg)
    {
        await ShowDialog(title, "Fehler: " + msg + "\n\nAlle Operationen bleiben lokal.");
    }

    private void SetStatus(string message, bool isError = false)
    {
        if (AnalysisStatus != null)
        {
            AnalysisStatus.Text = message;
            AnalysisStatus.Foreground = isError
                ? new SolidColorBrush(Color.Parse("#D4A574")) // WarmAmber
                : new SolidColorBrush(Color.Parse("#B8B0A8")); // TextSecondary
        }
    }

    #endregion
}