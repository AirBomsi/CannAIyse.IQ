using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using CannAlyse.Client.Models;
using CannAlyse.Client.Services;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace CannAlyse.Client.Views;

/// <summary>
/// EinstellungenView: Anonymity cards/slider, contribute toggle, username, AI model select, export/delete.
/// </summary>
public partial class EinstellungenView : UserControl
{
    private static readonly string[] ModelOptions = { "qwen2.5-vl:7b", "qwen3-vl:4b", "llama3.2-vision:11b", "llava:7b" };

    public EinstellungenView()
    {
        InitializeComponent();
        UpdateAnonymityLabel(1);
        Loaded += (_, __) => LoadSettingsFromData();
    }

    private void LoadSettingsFromData()
    {
        var settings = DataService.Instance.Settings;
        var idx = Array.FindIndex(ModelOptions, m => m.Equals(settings.PreferredVisionModel, StringComparison.OrdinalIgnoreCase));
        if (idx < 0) idx = 0;
        if (AiModelSelect != null) AiModelSelect.SelectedIndex = idx;

        // Load AiMode
        if (AiModeSelect != null)
        {
            var mode = settings.AiMode.ToString();
            var item = AiModeSelect.Items.Cast<ComboBoxItem>().FirstOrDefault(i => i.Tag?.ToString() == mode);
            if (item != null) AiModeSelect.SelectedItem = item;
        }

        if (OllamaStatusText != null)
            OllamaStatusText.Text = $"Host: {settings.OllamaHost}";
    }

    private void OnAiModeChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (AiModeSelect == null || AiModeSelect.SelectedItem == null) return;
        var item = AiModeSelect.SelectedItem as ComboBoxItem;
        if (item?.Tag is string modeStr && Enum.TryParse<AiMode>(modeStr, out var mode))
        {
            var settings = DataService.Instance.Settings;
            settings.AiMode = mode;
            DataService.Instance.UpdateSettings(settings);
        }
    }

    private void OnAiModelChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (AiModelSelect == null || AiModelSelect.SelectedIndex < 0) return;
        var idx = Math.Clamp(AiModelSelect.SelectedIndex, 0, ModelOptions.Length - 1);
        var settings = DataService.Instance.Settings;
        settings.PreferredVisionModel = ModelOptions[idx];
        DataService.Instance.UpdateSettings(settings);
    }

    private async void OnTestOllama(object? sender, RoutedEventArgs e)
    {
        var ai = new LocalAiService();
        var (ok, msg) = await ai.CheckOllamaStatusAsync();
        if (OllamaStatusText != null)
            OllamaStatusText.Text = (ok ? "✓ " : "✗ ") + msg;
        await ShowInfo((ok ? "✓ " : "✗ ") + msg);
    }

    private void OnAnonymityChanged(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        UpdateAnonymityLabel((int)(AnonymitySlider?.Value ?? 1));
    }

    private void UpdateAnonymityLabel(int level)
    {
        if (AnonymityLabel == null) return;
        AnonymityLabel.Text = level switch
        {
            0 => "Maximal lokal (keine Online-DB)",
            1 => "Standard (lokale KI + anonyme Wissens-DB)",
            2 => "Mit freiwilligen anonymisierten Beiträgen (+ Free-Kontingent)",
            3 => "Community-Teilen aktiviert",
            _ => "Standard"
        };
    }

    private void OnContributeChanged(object? sender, RoutedEventArgs e)
    {
        // Could notify main status later
    }

    private async void OnExportData(object? sender, RoutedEventArgs e)
    {
        try
        {
            var path = ExportService.ExportAllData();
            if (string.IsNullOrWhiteSpace(path))
            {
                await ShowInfo("Export fehlgeschlagen (lokal) – Datei konnte nicht geschrieben werden.");
                return;
            }
            var expDir = ExportService.GetExportDirectory();
            await ShowInfo($"✓ Export (echt) abgeschlossen:\n\n{path}\n\n" +
                           $"Alle Pflanzen + Journal + Reminders als JSON gespeichert.\n" +
                           $"Export-Ordner: {expDir}\n\n" +
                           "Kann jederzeit wieder importiert werden (manuell).");
            Debug.WriteLine("[EinstellungenView] Export OK: " + path);
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[EinstellungenView] Export Fehler: " + ex.Message);
            await ShowInfo("Export fehlgeschlagen (lokal).");
        }
    }

    private async void OnDeleteData(object? sender, RoutedEventArgs e)
    {
        var parent = this.VisualRoot as Window;
        var confirm = new Button { Content = "Ja, alle Daten löschen", Margin = new Thickness(0,12,0,0), Background = Brushes.DarkRed };
        var dlg = new Window
        {
            Title = "Daten löschen?",
            Width = 360,
            Height = 160,
            Content = new StackPanel
            {
                Margin = new Thickness(12),
                Children =
                {
                    new TextBlock { Text = "Wirklich ALLE lokalen Daten löschen?\n(Pflanzen, Journal, Reminders, Exporte)\nDiese Aktion kann NICHT rückgängig gemacht werden.\n\nAlternative: Nutze Buttons unten für 'Nur Beispiel-Daten löschen' oder 'Beispiel-Daten neu laden'.", TextWrapping = TextWrapping.Wrap },
                    confirm
                }
            }
        };
        confirm.Click += async (_, __) =>
        {
            try
            {
                ExportService.ClearExports();
                DataService.Instance.DeleteAllData();
                dlg.Close();
                await ShowInfo("Alle lokalen Daten wurden gelöscht.\nApp neu starten für sauberen Zustand.\n(Tipp: Für Samples getrennt löschen/neu laden siehe Buttons in diesem Bereich)");
                Debug.WriteLine("[EinstellungenView] DeleteAll OK.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[EinstellungenView] DeleteAll Fehler: " + ex.Message);
            }
        };
        if (parent != null) await dlg.ShowDialog(parent);
    }

    // --- Sample / Beispiel-Daten Hardening (Phase 5 UI/Data) ---
    private async void OnClearSamples(object? sender, RoutedEventArgs e)
    {
        try
        {
            DataService.Instance.RemoveSampleData();
            await ShowInfo("Nur Beispiel-Daten (Samples) wurden entfernt.\n\n" +
                           "Beispiel-Pflanze (lokal, löschbar) + zugehörige Reminders gelöscht.\n" +
                           "Echte User-Daten bleiben erhalten.\n\n" +
                           "Tipp: Wechsle Tab oder drücke F5 / App neu starten für aktualisierte Ansichten (Dashboard, Berichte etc.).");
        }
        catch (Exception ex)
        {
            await ShowInfo("Fehler beim Entfernen der Samples: " + ex.Message);
        }
    }

    private async void OnReloadSamples(object? sender, RoutedEventArgs e)
    {
        try
        {
            // Nutzt bestehendes DeleteAllData + neues SeedSampleData + Reset
            DataService.Instance.ResetToSampleData();
            await ShowInfo("Alle Daten gelöscht und frische Beispiel-Daten (lokal, löschbar) neu geladen.\n\n" +
                           "Beispiel-Pflanze #1 (lokal, löschbar) mit Analyse, Journal und Reminders.\n" +
                           "Hinweis: Wechsle Tabs oder starte App neu, um alle Views zu aktualisieren.\n" +
                           "Diese Aktion ersetzt User-Daten durch Samples (für Beispiel/Onboarding lokal simuliert).");
        }
        catch (Exception ex)
        {
            await ShowInfo("Fehler beim Neuladen der Samples: " + ex.Message);
        }
    }

    private async Task ShowInfo(string msg)
    {
        var dlg = new Window { Title = "Einstellungen", Width = 380, Height = 160,
            Content = new TextBlock { Text = msg, Margin = new Thickness(12), TextWrapping = TextWrapping.Wrap } };
        var parent = this.VisualRoot as Window;
        if (parent != null) await dlg.ShowDialog(parent);
        else dlg.Show();
    }
}
