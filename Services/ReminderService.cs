using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using CannAlyse.Client.Models;

namespace CannAlyse.Client.Services;

/// <summary>
/// Service für echte, timer-basierte Reminders.
/// Prüft regelmäßig fällige Erinnerungen aus dem DataService.
/// Löst bei fälligen Einträgen (bes. mit IsStrongAlarm) echte Alarme aus.
/// Wird aus MainWindow gestartet.
/// </summary>
public class ReminderService : IDisposable
{
    private readonly DataService _data = DataService.Instance;
    private Timer? _timer;
    private Window? _ownerWindow;
    private bool _isRunning = false;
    private readonly object _checkLock = new object();
    private bool _isChecking = false;

    public event Action<Reminder>? ReminderTriggered;

    public void StartMonitoring(Window owner)
    {
        _ownerWindow = owner;
        if (_isRunning) return;

        // Prüfe alle 45 Sekunden (gute Balance)
        _timer = new Timer(CheckRemindersCallback, null, TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(45));
        _isRunning = true;
        // no debug ("[ReminderService] Monitoring gestartet.");
    }

    private void CheckRemindersCallback(object? state)
    {
        Dispatcher.UIThread.Post(async () =>
        {
            await CheckDueRemindersAsync();
        });
    }

    public async Task CheckDueRemindersAsync()
    {
        if (_ownerWindow == null) return;

        lock (_checkLock)
        {
            if (_isChecking) return;
            _isChecking = true;
        }

        try
        {
            var now = DateTime.Now;
            var due = _data.GetActiveReminders()
                           .Where(r => r != null && r.DueDate <= now && !r.IsCompleted)
                           .ToList();

            foreach (var reminder in due)
            {
                try
                {
                    if (reminder == null) continue;
                    if (reminder.IsStrongAlarm)
                    {
                        if (reminder.Type == "Harvest")
                        {
                            await AlarmService.TriggerHarvestAlarmAsync(_ownerWindow, reminder.PlantName ?? "Pflanze");
                        }
                        else if (reminder.Type == "Gender")
                        {
                            await AlarmService.TriggerGenderAlarmAsync(_ownerWindow);
                        }
                        else
                        {
                            await AlarmService.ShowReminderNotificationAsync(_ownerWindow, reminder);
                        }
                    }
                    else
                    {
                        await AlarmService.ShowReminderNotificationAsync(_ownerWindow, reminder);
                    }

                    _data.MarkReminderCompleted(reminder.Id);
                    ReminderTriggered?.Invoke(reminder);
                    // no debug ("[ReminderService] Reminder processed: " + reminder.Type);
                }
                catch (Exception ex)
                {
                    DataService.Instance.Log("Reminder error: " + ex.GetType().Name, isError: true);
                    // no debug ("[ReminderService] Einzelner Reminder Fehler: " + ex.Message);
                }
            }
        }
        finally
        {
            lock (_checkLock)
            {
                _isChecking = false;
            }
        }
    }

    /// <summary>
    /// Manueller Check (z.B. beim Öffnen von Dashboard).
    /// </summary>
    public async Task ForceCheckAsync()
    {
        try
        {
            await CheckDueRemindersAsync();
        }
        catch (Exception ex)
        {
            // no debug ("[ReminderService] ForceCheck Fehler: " + ex.Message);
        }
    }

    public void Dispose()
    {
        try
        {
            _timer?.Dispose();
            _timer = null;
            _isRunning = false;
            // no debug ("[ReminderService] Disposed.");
        }
        catch (Exception ex)
        {
            // no debug ("[ReminderService] Dispose Fehler: " + ex.Message);
        }
    }
}
