using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Shapes;
using CannAlyse.Client.Services;
using CannAlyse.Client.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace CannAlyse.Client.Views;

/// <summary>
/// DashboardView – Stoner Premium Design (IMG_02, IMG_07)
/// Circular Health Gauge, Harvest Timeline, Strain Cards, Premium Actions.
/// </summary>
public partial class DashboardView : UserControl
{
    private readonly DataService _data = DataService.Instance;

    public DashboardView()
    {
        InitializeComponent();
        Loaded += (_, __) => RefreshRealDashboard();
    }

    private async void RefreshRealDashboard()
    {
        // Real wellbeing from last analysis
        var lastPlant = (_data.Plants != null && _data.Plants.Count > 0) ? _data.Plants.LastOrDefault() : null;
        int wb = lastPlant?.LastAnalysis?.WellbeingLevel ?? 78;
        
        UpdateHealthGauge(wb);

        // Real reminders
        await RefreshRemindersAsync();

        // Strain cards
        RefreshStrainCards();

        // Grow-Room summary
        RefreshGrowRoomSummary();
    }

    private void UpdateHealthGauge(int wellbeing)
    {
        if (WellbeingText != null) 
            WellbeingText.Text = $"{wellbeing}%";

        if (HealthArc != null)
        {
            double circumference = 2 * Math.PI * 112;
            double dash = (wellbeing / 100.0) * circumference;
            double gap = circumference - dash;
            HealthArc.StrokeDashArray = new Avalonia.Media.DoubleCollection([dash, gap]);
        }

        if (WellbeingLabel != null)
            WellbeingLabel.Text = wellbeing > 70 ? "OPTIMAL" : wellbeing > 50 ? "OK" : "ACHTUNG";
    }

    private async Task RefreshRemindersAsync()
    {
        if (RemindersPanel == null) return;

        RemindersPanel.Children.Clear();

        if (_data == null)
        {
            RemindersPanel.Children.Add(new TextBlock { Text = "• Kein Daten-Service. (lokal)", FontSize = 11, Foreground = Brush.Parse("#8A847C") });
            return;
        }

        var rems = _data.GetActiveReminders()?.Take(5).ToList() ?? new List<Models.Reminder>();
        if (rems.Count == 0)
        {
            RemindersPanel.Children.Add(new TextBlock { Text = "• Keine fälligen Reminders. In Planung anlegen.", FontSize = 11, Foreground = Brush.Parse("#8A847C") });
            if (NoRemindersText != null) NoRemindersText.IsVisible = true;
            return;
        }

        if (NoRemindersText != null) NoRemindersText.IsVisible = false;

        foreach (var r in rems.Where(r => r != null))
        {
            var tb = new TextBlock
            {
                Text = $"• {r.DueDate:dd.MM HH:mm} | {r.Type}: {r.Message} {(r.IsStrongAlarm ? "⚠ STARK" : "")}",
                FontSize = 11,
                Foreground = r.IsStrongAlarm ? Brush.Parse("#D4A574") : Brush.Parse("#B8B0A8"),
                FontFamily = new FontFamily("Segoe UI"),
                TextWrapping = TextWrapping.Wrap
            };
            RemindersPanel.Children.Add(tb);
        }
    }

    private void RefreshStrainCards()
    {
        if (StrainCardsPanel == null) return;
        if (_data?.Plants == null) return;

        StrainCardsPanel.Children.Clear();

        foreach (var plant in _data.Plants.Where(p => p != null))
        {
            var card = CreateStrainCard(plant);
            StrainCardsPanel.Children.Add(card);
        }

        if (NoStrainsText != null)
            NoStrainsText.IsVisible = _data.Plants.Count == 0;
    }

    private Border CreateStrainCard(Plant plant)
    {
        var card = new Border
        {
            Background = Brush.Parse("#1E1E1F"),
            CornerRadius = new CornerRadius(16),
            BorderBrush = Brush.Parse("#C9A227"),
            BorderThickness = new Thickness(4, 0, 0, 0),
            Margin = new Thickness(8),
            Width = 320,
            Height = 180,
            ClipToBounds = true
        };

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("120, *"),
            RowDefinitions = new RowDefinitions("Auto, Auto, Auto, *")
        };

        // Strain photo placeholder
        var photoBorder = new Border
        {
            Background = Brush.Parse("#121213"),
            CornerRadius = new CornerRadius(16, 0, 0, 16),
            Width = 120,
            Height = 180,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch
        };
        var photoText = new TextBlock
        {
            Text = "🌿",
            FontSize = 48,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Opacity = 0.4
        };
        photoBorder.Child = photoText;
        Grid.SetColumn(photoBorder, 0);
        Grid.SetRowSpan(photoBorder, 4);
        grid.Children.Add(photoBorder);

        // Strain name
        var nameBlock = new TextBlock
        {
            Text = plant.Name ?? "Unbenannt",
            FontFamily = new FontFamily("Georgia"),
            FontSize = 20,
            FontWeight = FontWeight.Bold,
            Foreground = Brush.Parse("#D4A574"),
            Margin = new Thickness(16, 12, 16, 0)
        };
        Grid.SetColumn(nameBlock, 1);
        Grid.SetRow(nameBlock, 0);
        grid.Children.Add(nameBlock);

        // THC / CBD Badges
        var badgesPanel = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = 8,
            Margin = new Thickness(16, 4, 16, 0)
        };
        
        var thc = plant.LastAnalysis?.EstimatedThcPercent ?? 0;
        var thcBadge = CreateBadge($"THC {thc:F1}%", "#C9A227");
        badgesPanel.Children.Add(thcBadge);

        var cbd = (plant.LastAnalysis?.EstimatedThcPercent ?? 0) * 0.1; // placeholder CBD calc
        var cbdBadge = CreateBadge($"CBD {cbd:F1}%", "#1B9D2F");
        badgesPanel.Children.Add(cbdBadge);

        Grid.SetColumn(badgesPanel, 1);
        Grid.SetRow(badgesPanel, 1);
        grid.Children.Add(badgesPanel);

        // Gender + Health mini ring
        var infoPanel = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = 16,
            Margin = new Thickness(16, 8, 16, 12),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };

        var gender = plant.LastAnalysis?.Gender ?? "?";
        var genderConf = plant.LastAnalysis?.GenderConfidence ?? 0;
        var genderText = new TextBlock
        {
            Text = $"{gender.FirstCharToUpper()} ({genderConf:P0})",
            FontSize = 12,
            Foreground = Brush.Parse("#B8B0A8"),
            FontFamily = new FontFamily("Segoe UI"),
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        };
        infoPanel.Children.Add(genderText);

        // Mini health ring
        var wellbeing = plant.LastAnalysis?.WellbeingLevel ?? 0;
        var miniRing = CreateMiniHealthRing(wellbeing);
        infoPanel.Children.Add(miniRing);

        Grid.SetColumn(infoPanel, 1);
        Grid.SetRow(infoPanel, 2);
        grid.Children.Add(infoPanel);

        card.Child = grid;
        return card;
    }

    private Border CreateBadge(string text, string borderColor)
    {
        return new Border
        {
            Background = Brush.Parse("#1E1E1F"),
            CornerRadius = new CornerRadius(12),
            BorderBrush = Brush.Parse(borderColor),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(10, 4),
            Child = new TextBlock
            {
                Text = text,
                FontSize = 10,
                FontWeight = FontWeight.SemiBold,
                Foreground = Brush.Parse(borderColor),
                FontFamily = new FontFamily("Segoe UI"),
                LetterSpacing = 0.5
            }
        };
    }

    private Border CreateMiniHealthRing(int wellbeing)
    {
        double size = 36;
        double strokeWidth = 4;
        double radius = (size - strokeWidth) / 2;
        double circumference = 2 * Math.PI * radius;

        var dash = (wellbeing / 100.0) * circumference;
        var gap = circumference - dash;

        var arc = new Path
        {
            Stroke = Brush.Parse("#C9A227"),
            StrokeThickness = strokeWidth,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeDashArray = new Avalonia.Media.DoubleCollection([dash, gap]),
            Width = size,
            Height = size,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Data = new EllipseGeometry(new Rect(strokeWidth / 2, strokeWidth / 2, radius * 2, radius * 2)),
            RenderTransform = new RotateTransform(-90, size / 2, size / 2)
        };

        var track = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            BorderBrush = Brush.Parse("#1A1A1B"),
            BorderThickness = new Thickness(strokeWidth),
            Opacity = 0.3,
            Child = arc
        };

        return track;
    }

    private void RefreshGrowRoomSummary()
    {
        if (RemindersPanel == null) return;
        if (_data?.Plants == null) return;

        if (_data.Plants.Count > 0)
        {
            RemindersPanel.Children.Add(new TextBlock { Text = "", Margin = new Thickness(0, 6, 0, 0) });
            var header = new TextBlock { Text = "🌱 Grow-Room Status:", FontWeight = FontWeight.SemiBold, FontSize = 11, Foreground = Brush.Parse("#D4A574") };
            RemindersPanel.Children.Add(header);

            foreach (var p in _data.Plants.Where(p => p != null).Take(3))
            {
                var analysis = p.LastAnalysis;
                var gender = analysis?.Gender ?? "?";
                var harvest = p.EstimatedHarvestDate?.ToString("dd.MM") ?? "–";
                var line = $"  {p.Name}: {gender} | Ernte: {harvest}";
                RemindersPanel.Children.Add(new TextBlock { Text = line, FontSize = 10, Foreground = Brush.Parse("#8A847C") });
            }
        }
    }

    private void OnQuickAnalyze(object? sender, RoutedEventArgs e)
    {
        ShowInfo("Wechsle zur Sidebar → 'Analyse & Scan' für Datei-Auswahl und Analyse.");
    }

    private void OnQuickLiveScan(object? sender, RoutedEventArgs e)
    {
        try
        {
            var ai = new Services.LocalAiService();
            var result = ai.SimulateLiveTrichomeScanBeta();
            ShowInfo("LIVE-Scan Beta (Dashboard, simuliert):\n\n" + result);
            Debug.WriteLine("[DashboardView] QuickLiveScan.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[DashboardView] LiveScan Fehler: " + ex.Message);
        }
    }

    private void OnQuickBible(object? sender, RoutedEventArgs e)
    {
        ShowInfo("Wechsle in der Sidebar zu 'Wissen/CannaBible' für Suche & Multi-Kriterien.");
    }

    private void OnQuickPlanning(object? sender, RoutedEventArgs e)
    {
        ShowInfo("Wechsle in der Sidebar zu 'Planung & Journal' für Ernte-Kalkulator & Journal.");
    }

    private async void ShowInfo(string msg)
    {
        var dlg = new Window
        {
            Title = "Dashboard Info",
            Width = 420,
            Height = 180,
            Content = new TextBlock { Text = msg, Margin = new Thickness(12), TextWrapping = TextWrapping.Wrap }
        };
        var parent = this.VisualRoot as Window;
        if (parent != null)
            await dlg.ShowDialog(parent);
        else
            dlg.Show();
    }
}

// Extension helper
static class StringExtensions
{
    public static string FirstCharToUpper(this string s) 
        => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
}