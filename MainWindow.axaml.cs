using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using CannAlyse.Client.Services;
using CannAlyse.Client.ViewModels;
using CannAlyse.Client.Views;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace CannAlyse.Client;

/// <summary>
/// MainWindow für CannAlyse.io – Phase 1: Vollständige Sidebar-Navigation.
/// 6 logische Bereiche: DashboardView, AnalyseView, PlanungView, CannaBibleView, BerichteView, EinstellungenView.
/// Ersetzt den alten flachen StackPanel.
/// MVVM-Vorbereitung (DataContext = MainViewModel mit NavItems + Bindings).
/// Services (LocalAiService, KnowledgeService) zentral. Alle Logik 100% lokal.
/// </summary>
public partial class MainWindow : Window
{
    private readonly LocalAiService _aiService = new();
    private readonly KnowledgeService _knowledgeService = new();
    private readonly DataService _dataService = DataService.Instance;
    private readonly ReminderService _reminderService = new();
    private MainViewModel? _vm;

    // Cache für Views (nicht jedes Mal neu erzeugen)
    private readonly Control[] _views = new Control[6];

    public MainWindow()
    {
        InitializeComponent();
        _vm = DataContext as MainViewModel;

        // Initiale View laden
        Loaded += async (_, __) =>
        {
            try
            {
                if (SidebarListBox != null)
                    SidebarListBox.SelectedIndex = 0;
                LoadContentForIndex(0);
                UpdateStatusBar("App gestartet | Letzter Scan: – | 100% lokal");

                // Reminder-Monitoring starten (echte Timer + Alarme)
                _reminderService.StartMonitoring(this);
                _reminderService.ReminderTriggered += (r) =>
                {
                    try { UpdateStatusBar($"🔔 Reminder erledigt: {r.Type} | {r.Message}"); } catch { }
                };

                // Onboarding bei First-Run (Privacy-Erklärung)
                if (_dataService.IsFirstRun)
                {
                    await ShowOnboardingDialog();
                    _dataService.IsFirstRun = false; // nur einmal
                    _dataService.Save();
                }

                // Sofort fällige Reminders prüfen
                await _reminderService.ForceCheckAsync();
                Debug.WriteLine("[MainWindow] Loaded completed.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[MainWindow] Loaded Fehler: " + ex.Message);
                UpdateStatusBar("Start Fehler (lokal fortgesetzt).");
            }
        };

        // Keyboard shortcuts (Strg+1..6)
        KeyDown += OnKeyDown;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            int idx = e.Key switch
            {
                Key.D1 => 0,
                Key.D2 => 1,
                Key.D3 => 2,
                Key.D4 => 3,
                Key.D5 => 4,
                Key.D6 => 5,
                _ => -1
            };
            if (idx >= 0 && SidebarListBox != null)
            {
                SidebarListBox.SelectedIndex = idx;
                e.Handled = true;
            }
        }
        if (e.Key == Key.F5)
        {
            if (SidebarListBox != null)
                LoadContentForIndex(SidebarListBox.SelectedIndex);
            e.Handled = true;
        }
    }

    private void OnSidebarSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (SidebarListBox == null) return;
        int idx = SidebarListBox.SelectedIndex;
        if (idx < 0) idx = 0;

        LoadContentForIndex(idx);

        if (_vm != null)
        {
            _vm.SelectedIndex = idx;
            _vm.UpdateStatus($"Bereich gewechselt: {_vm.NavItems[idx].Label} | 100% lokal");
        }
    }

    private void LoadContentForIndex(int index)
    {
        try
        {
            if (MainContent == null) return;

            // Lazy create + cache
            if (index < 0 || index >= _views.Length) index = 0;
            if (_views[index] == null)
            {
                _views[index] = _vm != null 
                    ? _vm.GetViewForIndex(index) 
                    : new Views.DashboardView();
            }

            MainContent.Content = _views[index];

            // Optional: Update privacy from settings view (later)
            if (_vm != null && index == 5)
                _vm.UpdatePrivacy("Anonymitätsstufe aktiv");
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[MainWindow] LoadContent Fehler: " + ex.Message);
            if (_vm != null) _vm.UpdateStatus("View-Lade-Fehler (lokal).");
        }
    }

    private async void OnGlobalSearch(object? sender, RoutedEventArgs e)
    {
        await PerformGlobalSearch();
    }

    private async void OnGlobalSearchKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            await PerformGlobalSearch();
    }

    private async Task PerformGlobalSearch()
    {
        try
        {
            var query = DataService.SanitizeUserInput(GlobalSearchBox?.Text ?? "", 100) ?? "";
            if (string.IsNullOrWhiteSpace(query)) return;

            // Navigate to CannaBible (index 3)
            if (SidebarListBox != null)
                SidebarListBox.SelectedIndex = 3;

            // Give view time to load
            await Task.Delay(100);

            // Trigger search in the view
            var bibleView = _views[3] as Views.CannaBibleView;
            if (bibleView != null)
            {
                bibleView.SetSearchQuery(query);
            }

            if (_vm != null)
                _vm.UpdateStatus($"Suche: {query} | zu CannaBible gewechselt");
            Debug.WriteLine("[MainWindow] GlobalSearch: " + query);
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[MainWindow] GlobalSearch Fehler: " + ex.Message);
            UpdateStatusBar("Suchfehler (lokal).");
        }
    }

    private void OnThemeToggleClick(object? sender, RoutedEventArgs e)
    {
        // Toggle Fluent Theme variant (local only)
        var app = Avalonia.Application.Current;
        if (app != null)
        {
            var current = app.ActualThemeVariant;
            var next = current == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
            app.RequestedThemeVariant = next;

            if (next == ThemeVariant.Dark)
                Classes.Add("theme-dark");
            else
                Classes.Remove("theme-dark");

            if (ThemeButton != null)
                ThemeButton.Content = next == ThemeVariant.Dark ? "Light" : "Dark";

            if (_vm != null)
                _vm.UpdateStatus($"Theme gewechselt: {(next == ThemeVariant.Dark ? "Dark" : "Light")} | lokal");
        }
    }

    private void UpdateStatusBar(string text)
    {
        if (_vm != null)
            _vm.UpdateStatus(text);
        else if (StatusTextBlock != null)
            StatusTextBlock.Text = text;
    }

    // Keep some legacy handlers (used by views if they call parent, or for future)
    private async Task ShowDialog(string title, string message)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 480,
            Height = 260,
            Content = new ScrollViewer
            {
                Content = new TextBlock 
                { 
                    Text = message, 
                    Margin = new Thickness(12), 
                    TextWrapping = TextWrapping.Wrap 
                }
            }
        };
        await dialog.ShowDialog(this);
    }

    // Legacy compatibility (some buttons might still reference in testing)
    private async void OnAnalyzeClick(object? sender, RoutedEventArgs e) => await ShowDialog("Hinweis", "Bitte verwende die AnalyseView über die Sidebar (🔬 Analyse & Scan).");
    private async void OnTrichomClick(object? sender, RoutedEventArgs e) => await ShowDialog("Hinweis", "LIVE-Scan befindet sich in der AnalyseView.");
    private async void OnGenderAlarmClick(object? sender, RoutedEventArgs e) => await ShowDialog("Hinweis", "Alarm-Funktion in AnalyseView verfügbar.");

    private async Task ShowOnboardingDialog()
    {
        var dlg = new Window
        {
            Title = "Willkommen bei CannAlyse.io",
            Width = 520,
            Height = 340,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(16),
                Spacing = 8,
                Children =
                {
                    new TextBlock
                    {
                        Text = "🌿 Willkommen! Deine Pflanzen-KI – 100% lokal & privat.",
                        FontSize = 15,
                        FontWeight = FontWeight.Bold,
                        Foreground = new SolidColorBrush(Color.Parse("#1B5E20"))
                    },
                    new TextBlock
                    {
                        Text = "• Alle Analysen, Journal-Einträge, Reminders und Berichte bleiben ausschließlich auf diesem Gerät.\n" +
                               "• Keine Cloud, keine Telemetrie, keine Bilder verlassen den PC.\n" +
                               "• Reminders laufen per lokalem Timer + starker Alarm (visuell + akustisch) bei Gender/Harvest.\n" +
                               "• Multi-Plant Journal + Grow-Room Übersicht sind jetzt echt und persistent (JSON in AppData).\n\n" +
                               "Tipp: Starte mit 'Analyse & Scan', wechsle danach zu Planung für Journal & echte Reminders.",
                        TextWrapping = TextWrapping.Wrap,
                        FontSize = 12
                    },
                    new TextBlock
                    {
                        Text = "Datenverzeichnis: %APPDATA%\\CannAlyse (kann in Einstellungen exportiert/gelöscht werden)",
                        FontSize = 9,
                        Foreground = Brushes.Gray
                    }
                }
            }
        };
        await dlg.ShowDialog(this);
        UpdateStatusBar("Onboarding abgeschlossen | 100% lokal");
    }

    protected override void OnClosed(EventArgs e)
    {
        _reminderService?.Dispose();
        base.OnClosed(e);
    }
}
