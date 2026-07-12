using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using CannAlyse.Client.Models;
using CannAlyse.Client.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CannAlyse.Client.Views;

/// <summary>
/// PlanungView: Echte Harvest calculator (1W/3T), Reminder setup (persistente JSON + Timer),
/// Multi-Plant Journal + Grow-Room Übersicht.
/// Alle Daten lokal in DataService.
/// </summary>
public partial class PlanungView : UserControl
{
    private readonly DataService _data = DataService.Instance;
    private Plant? _selectedPlant;

    public PlanungView()
    {
        InitializeComponent();
        Loaded += (_, __) => RefreshPlantUI();
    }

    private void RefreshPlantUI()
    {
        // Pflanzen-Combo befüllen
        if (PlantSelector != null)
        {
            PlantSelector.Items.Clear();
            foreach (var p in _data.Plants)
            {
                PlantSelector.Items.Add(new ComboBoxItem { Content = p.Name, Tag = p.Id });
            }
            if (_data.Plants.Count > 0)
            {
                PlantSelector.SelectedIndex = 0;
                _selectedPlant = _data.Plants[0];
            }
        }

        RefreshGrowRoomList();
        RefreshJournalList();
    }

    private void RefreshGrowRoomList()
    {
        if (GrowRoomList == null) return;

        var sb = new StringBuilder();
        if (_data.Plants.Count == 0)
        {
            sb.AppendLine("(Noch keine Pflanzen – füge eine über 'Neue Pflanze' hinzu)");
        }
        else
        {
            sb.AppendLine("🌱 Aktiver Grow-Room (lokal):");
            foreach (var p in _data.Plants.OrderByDescending(x => x.Created))
            {
                var age = p.LastAnalysis != null ? p.LastAnalysis.EstimatedAgeWeeks.ToString() : "?";
                var harvest = p.EstimatedHarvestDate?.ToString("dd.MM") ?? "–";
                sb.AppendLine($"• {p.Name} | Alter: {age}w | Ernte ca.: {harvest} | Journal: {p.JournalEntries.Count} Einträge");
            }
        }
        GrowRoomList.Text = sb.ToString();
    }

    private void RefreshJournalList()
    {
        if (JournalList == null) return;

        var entries = _data.GetAllJournalEntries(_selectedPlant?.Id);
        if (entries.Count == 0)
        {
            JournalList.Text = "(noch keine Einträge für diese Auswahl)";
            return;
        }
        JournalList.Text = string.Join("\n", entries.Take(12).Select(e => e.ToString()));
    }

    private void OnPlantSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (PlantSelector?.SelectedItem is ComboBoxItem item && item.Tag is Guid id)
        {
            _selectedPlant = _data.GetPlant(id);
            RefreshJournalList();
        }
    }

    private void OnAddNewPlant(object? sender, RoutedEventArgs e)
    {
        try
        {
            var name = DataService.SanitizeUserInput(PlantNameBox?.Text, 60);
            if (string.IsNullOrWhiteSpace(name)) name = $"Pflanze {_data.Plants.Count + 1}";

            var plant = _data.AddPlant(name);
            _selectedPlant = plant;

            // Refresh selector
            RefreshPlantUI();

            if (PlantNameBox != null) PlantNameBox.Text = "";
            if (PlantSelector != null)
            {
                // select last
                PlantSelector.SelectedIndex = PlantSelector.Items.Count - 1;
            }
            Debug.WriteLine("[PlanungView] Neue Pflanze: " + name);
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[PlanungView] AddPlant Fehler: " + ex.Message);
        }
    }

    private void OnCalcHarvest(object? sender, RoutedEventArgs e)
    {
        int days = DataService.ClampInt((int)(DaysToHarvest?.Value ?? 10), 1, 120);
        var now = DateTime.Now;
        var harvestDate = now.AddDays(days);

        var sb = new StringBuilder();
        sb.AppendLine($"Geschätzte Ernte: {harvestDate:dd.MM.yyyy}");
        sb.AppendLine("Erinnerungen (1W/3T-Regel):");
        sb.AppendLine($"• 1 Woche vorher: {harvestDate.AddDays(-7):dd.MM.yyyy}");
        sb.AppendLine($"• 3 Tage vorher (1): {harvestDate.AddDays(-3):dd.MM.yyyy}");
        sb.AppendLine($"• 3 Tage vorher (2): {harvestDate.AddDays(-2):dd.MM.yyyy}");
        sb.AppendLine($"• 1 Tag vorher: {harvestDate.AddDays(-1):dd.MM.yyyy}");

        if (HarvestResult != null) HarvestResult.Text = sb.ToString();

        // Optional: Auto-Reminder für aktuelle Pflanze vorschlagen (nicht auto speichern)
        if (_selectedPlant != null)
        {
            if (HarvestResult != null)
                HarvestResult.Text += $"\n\nFür '{_selectedPlant.Name}': Klicke 'Reminder speichern' um echte persistente Erinnerungen anzulegen.";
        }
    }

    private async void OnSaveReminder(object? sender, RoutedEventArgs e)
    {
        if (_selectedPlant == null)
        {
            await ShowInfo("Bitte zuerst eine Pflanze auswählen oder anlegen.");
            return;
        }

        int days = DataService.ClampInt((int)(DaysToHarvest?.Value ?? 10), 1, 120);
        var harvestDate = DateTime.Now.AddDays(days);

        var plantId = _selectedPlant.Id;
        var plantName = _selectedPlant.Name;

        // Echte Reminders anlegen nach 1W/3T
        bool added = false;

        // 1 Woche vorher
        if (ChkWeek != null && ChkWeek.IsChecked == true)
        {
            _data.AddReminder(plantId, harvestDate.AddDays(-7), "Trichome", $"1 Woche vorher: Trichom-Scan für {plantName}", strong: false);
            added = true;
        }
        // 3 Tage vorher (zweimal)
        if (Chk3Days != null && Chk3Days.IsChecked == true)
        {
            _data.AddReminder(plantId, harvestDate.AddDays(-3), "Trichome", $"3 Tage vorher (1): Trichom-Scan für {plantName}", strong: false);
            _data.AddReminder(plantId, harvestDate.AddDays(-2), "Trichome", $"3 Tage vorher (2): Trichom-Scan für {plantName}", strong: false);
            added = true;
        }
        // Täglich ab 1 Tag vorher + starker Harvest am Tag
        if (ChkDaily != null && ChkDaily.IsChecked == true)
        {
            _data.AddReminder(plantId, harvestDate.AddDays(-1), "Trichome", $"1 Tag vorher: Trichom-Scan + Vorbereitung für {plantName}", strong: false);
            _data.AddReminder(plantId, harvestDate, "Harvest", $"ERNTE fällig für {plantName} (1W/3T-Regel)", strong: true);
            added = true;
        }

        _data.UpdatePlant(_selectedPlant);

        var msg = added
            ? $"✓ {(_selectedPlant.Name)}: Echte Reminders (1W/3T) gespeichert.\nWerden vom Timer-Service überwacht + starker Alarm bei Ernte."
            : "Keine Reminder-Checkboxen aktiv. Nichts gespeichert.";

        await ShowInfo(msg);
        RefreshGrowRoomList();
    }

    private void OnAddJournal(object? sender, RoutedEventArgs e)
    {
        try
        {
            var entry = DataService.SanitizeUserInput(JournalEntry?.Text, 500);
            if (string.IsNullOrWhiteSpace(entry)) return;

            Guid? pid = _selectedPlant?.Id;
            _data.AddJournalEntry(entry, pid);

            if (JournalEntry != null) JournalEntry.Text = "";

            RefreshJournalList();
            RefreshGrowRoomList();
            Debug.WriteLine("[PlanungView] Journal hinzugefügt.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[PlanungView] AddJournal Fehler: " + ex.Message);
        }
    }

    private async Task ShowInfo(string msg)
    {
        var dlg = new Window
        {
            Title = "Planung",
            Width = 420,
            Height = 180,
            Content = new TextBlock { Text = msg, Margin = new Thickness(12), TextWrapping = TextWrapping.Wrap }
        };
        var parent = this.VisualRoot as Window;
        if (parent != null)
            await dlg.ShowDialog(parent);
        else dlg.Show();
    }
}
