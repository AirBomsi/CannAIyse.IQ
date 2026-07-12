using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using CannAlyse.Client.Services;
using System;
using System.Diagnostics;
using System.Linq;

namespace CannAlyse.Client.Views;

/// <summary>
/// BerichteView: Echter Bericht-Export + Teilen (lokal JSON/TXT).
/// </summary>
public partial class BerichteView : UserControl
{
    private readonly DataService _data = DataService.Instance;

    public BerichteView()
    {
        InitializeComponent();
    }

    private async void OnGenerateReport(object? sender, RoutedEventArgs e)
    {
        var report = ExportService.GenerateTextReport();
        await ShowDialog("Lokaler Bericht (echt / lokal)", report + "\n\nGespeichert unter: " + ExportService.GetExportDirectory());
    }

    private async void OnShareAnonymous(object? sender, RoutedEventArgs e)
    {
        try
        {
            Debug.WriteLine("[BerichteView] ShareAnonymous gestartet.");
            // Robust: null-check für Plants / Last
            var plant = (_data != null && _data.Plants != null && _data.Plants.Count > 0) ? _data.Plants.LastOrDefault() : null;
        var (path, content) = ExportService.ExportAnonymousSnippet(plant);

        var msg = "✓ Anonymisiertes Snippet (nur Kriterien) lokal exportiert (Anonym / lokal).\n\n" +
                  $"Datei: {path}\n\nInhalt (Clipboard-fähig):\n{content}\n\n" +
                  "Kein Bild, kein Name, kein Gerät-Ident. Nur für lokale Verwendung oder manuelles Teilen. Beispiel-Feed (lokal).";
        await ShowDialog("Anonymes Teilen (Anonym / lokal)", msg);

        // Append to feed (lokal) – klar als Beispiel-Feed markiert
        if (FeedPanel != null)
        {
            var feedText = plant != null 
                ? $"• {DateTime.Now:HH:mm} anonym (Beispiel-Feed lokal): {plant.LastAnalysis?.EstimatedThcPercent ?? 0}% THC, {plant.LastAnalysis?.Gender ?? "?"}" 
                : "• Beispiel-Feed (lokal): Keine Pflanze – simulierter Eintrag";
            FeedPanel.Children.Add(new TextBlock 
            { 
                Text = feedText, 
                FontSize = 10 
            });
        }
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[BerichteView] ShareAnonymous Fehler: " + ex.Message);
            await ShowDialog("Anonymes Teilen – Fehler", "Export fehlgeschlagen (lokal): " + ex.Message);
        }
    }

    private async void OnShareLink(object? sender, RoutedEventArgs e)
    {
        var plantForReport = (_data != null && _data.Plants != null && _data.Plants.Count > 0) ? _data.Plants.LastOrDefault() : null;
        var path = ExportService.ExportReportAsText(plantForReport);
        await ShowDialog("Share (lokal echt)", 
            $"Lokaler Bericht exportiert (kein Fake-Demo):\n{path}\n\n" +
            "Kopiere die Datei oder öffne sie. Alles bleibt auf diesem Gerät. (Beispiel-Feed lokal wo anwendbar)");
    }

    private async System.Threading.Tasks.Task ShowDialog(string title, string message)
    {
        var dlg = new Window
        {
            Title = title,
            Width = 480,
            Height = 260,
            Content = new ScrollViewer { Content = new TextBlock { Text = message, Margin = new Thickness(12), TextWrapping = TextWrapping.Wrap } }
        };
        var parent = this.VisualRoot as Window;
        if (parent != null)
            await dlg.ShowDialog(parent);
        else dlg.Show();
    }
}
