using System;
using System.Diagnostics;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using CannAlyse.Client.Models;

namespace CannAlyse.Client.Services;

/// <summary>
/// Starker lokaler Alarm-Service (visuell + akustisch).
/// Keine externen Abhängigkeiten. Für Gender-Alarm und Harvest-Regel.
/// Visual: Fenster blinkt rot/grün. Acoustic: Beeps (Windows) + evtl. System-Sound.
/// Privacy: Rein lokal, keine Notifications außerhalb der App.
/// </summary>
public static class AlarmService
{
    [DllImport("user32.dll")]
    private static extern bool MessageBeep(uint uType);

    private const uint MB_ICONEXCLAMATION = 0x30;

    // Race-Condition Schutz: nur ein starker Alarm gleichzeitig
    private static readonly object _alarmLock = new();
    private static bool _strongAlarmActive = false;

    /// <summary>
    /// Starker Gender-Alarm: Männliche Pflanze erkannt.
    /// </summary>
    public static async Task TriggerGenderAlarmAsync(Window? owner)
    {
        if (owner == null) return;
        if (!TryAcquireStrongAlarm()) { DataService.Instance.Log("Alarm suppressed (active)"); return; }

        try
        {
            await TriggerStrongAlarmAsync(owner,
                "⚠️ GESCHLECHTS-ALARM: Männliche Pflanze erkannt!",
                "SOFORT trennen / isolieren empfohlen.\n\n" +
                "Männliche Pflanzen können den Ertrag ruinieren.\n" +
                "Empfehlung: Sofort aus dem Grow-Room entfernen.",
                isGender: true);
        }
        finally { ReleaseStrongAlarm(); }
    }

    /// <summary>
    /// Starker Harvest-Alarm (nach 1W/3T Regel).
    /// </summary>
    public static async Task TriggerHarvestAlarmAsync(Window? owner, string plantName)
    {
        if (owner == null) return;
        if (!TryAcquireStrongAlarm()) { DataService.Instance.Log("Alarm suppressed (active)"); return; }

        try
        {
            await TriggerStrongAlarmAsync(owner,
                $"🌾 ERNTE-ALARM für {DataService.SanitizeUserInput(plantName, 40)}",
                "Erntezeitpunkt (1W/3T-Regel) erreicht oder überfällig.\n" +
                "Trichome prüfen und ggf. ernten!",
                isGender: false);
        }
        finally { ReleaseStrongAlarm(); }
    }

    private static bool TryAcquireStrongAlarm()
    {
        lock (_alarmLock)
        {
            if (_strongAlarmActive) return false;
            _strongAlarmActive = true;
            return true;
        }
    }

    private static void ReleaseStrongAlarm()
    {
        lock (_alarmLock)
        {
            _strongAlarmActive = false;
        }
    }

    private static async Task TriggerStrongAlarmAsync(Window owner, string title, string details, bool isGender)
    {
        var originalBg = owner.Background;
        var flashColor = isGender ? Brushes.DarkRed : Brushes.OrangeRed;
        var altColor = isGender ? Brushes.Red : Brushes.DarkOrange;

        bool isFlashing = true;
        int flashCount = 0;

        // Akustischer starker Alarm (Beeps)
        _ = Task.Run(() =>
        {
            try
            {
                for (int i = 0; i < 8 && isFlashing; i++)
                {
                    try { Console.Beep(880, 180); } catch { }
                    Thread.Sleep(60);
                    try { Console.Beep(660, 160); } catch { }
                    Thread.Sleep(80);
                    if (isGender)
                    {
                        try { Console.Beep(440, 220); } catch { }
                        Thread.Sleep(90);
                    }
                    try { MessageBeep(MB_ICONEXCLAMATION); } catch { }
                    Thread.Sleep(120);
                }
            }
            catch { /* Sound nicht verfügbar, still */ }
        });

        // Visueller starker Blink-Alarm (Dispatcher)
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(280) };
        timer.Tick += (_, __) =>
        {
            try
            {
                if (!isFlashing || flashCount > 14 || owner == null || !owner.IsVisible)
                {
                    timer.Stop();
                    try { if (owner != null) owner.Background = originalBg; } catch { }
                    return;
                }

                owner!.Background = (flashCount % 2 == 0) ? flashColor : altColor;
                flashCount++;
            }
            catch (Exception ex) { /* log removed ("[AlarmService] Flash Fehler: " + ex.Message); */ }
        };
        timer.Start();

        // Dialog anzeigen (blockierend)
        var dialog = new Window
        {
            Title = title,
            Width = 520,
            Height = 240,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = Brushes.White,
            Content = new StackPanel
            {
                Margin = new Thickness(16),
                Children =
                {
                    new TextBlock
                    {
                        Text = title,
                        FontSize = 16,
                        FontWeight = Avalonia.Media.FontWeight.Bold,
                        Foreground = isGender ? Brushes.DarkRed : Brushes.DarkOrange,
                        Margin = new Thickness(0,0,0,8)
                    },
                    new TextBlock
                    {
                        Text = details,
                        TextWrapping = TextWrapping.Wrap,
                        FontSize = 13
                    },
                    new TextBlock
                    {
                        Text = "\n(Visueller + akustischer Alarm – rein lokal)",
                        FontSize = 9,
                        Foreground = Brushes.Gray,
                        Margin = new Thickness(0,12,0,0)
                    }
                }
            }
        };

        try
        {
            await dialog.ShowDialog(owner);
        }
        catch (Exception ex) { /* log removed ("[AlarmService] Dialog Fehler: " + ex.Message); */ }

        // Aufräumen
        isFlashing = false;
        timer.Stop();
        try { owner.Background = originalBg; } catch { }
        // log removed ("[AlarmService] TriggerStrongAlarm cleanup.");
    }

    /// <summary>
    /// Leichter Reminder-Hinweis (ohne starken Alarm).
    /// </summary>
    public static async Task ShowReminderNotificationAsync(Window? owner, Reminder reminder)
    {
        if (owner == null || reminder == null) return;

        try
        {
            try { Console.Beep(700, 120); } catch { }

            var safeMsg = DataService.SanitizeUserInput(reminder.Message, 200);
            var dlg = new Window
            {
                Title = "🔔 Erinnerung",
                Width = 420,
                Height = 180,
                Content = new StackPanel
                {
                    Margin = new Thickness(14),
                    Children =
                    {
                        new TextBlock { Text = safeMsg, FontSize = 13, TextWrapping = TextWrapping.Wrap },
                        new TextBlock { Text = $"\nFällig: {reminder.DueDate:dd.MM.yyyy HH:mm} | Typ: {DataService.SanitizeUserInput(reminder.Type, 20)}", FontSize = 10, Foreground = Brushes.Gray }
                    }
                }
            };
            await dlg.ShowDialog(owner);
            // log removed ("[AlarmService] ReminderNotification gezeigt.");
        }
        catch (Exception ex)
        {
            // log removed ("[AlarmService] ShowReminder Fehler: " + ex.Message);
        }
    }
}
