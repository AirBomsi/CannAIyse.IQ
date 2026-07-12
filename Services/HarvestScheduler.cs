using System;
using System.Linq;
using CannAlyse.Client.Models;

namespace CannAlyse.Client.Services;

/// <summary>
/// Zentraler Harvest-Reminder-Scheduler (1W/3T-Regel aus dem Plan).
/// </summary>
public static class HarvestScheduler
{
    public static int ScheduleHarvestReminders(DataService data, Guid plantId, string plantName, DateTime harvestDate)
    {
        if (data == null) return 0;

        var safeName = DataService.SanitizeUserInput(plantName, 60);
        var existing = data.Reminders
            .Where(r => r.PlantId == plantId && !r.IsCompleted && (r.Type == "Trichome" || r.Type == "Harvest"))
            .Select(r => r.DueDate.Date)
            .ToHashSet();

        int added = 0;
        var slots = new (DateTime Due, string Type, string Msg, bool Strong)[]
        {
            (harvestDate.AddDays(-7), "Trichome", $"1 Woche vorher: Trichom-Scan für {safeName}", false),
            (harvestDate.AddDays(-3), "Trichome", $"3 Tage vorher (1): Trichom-Scan für {safeName}", false),
            (harvestDate.AddDays(-2), "Trichome", $"3 Tage vorher (2): Trichom-Scan für {safeName}", false),
            (harvestDate.AddDays(-1), "Trichome", $"1 Tag vorher: Trichom-Scan für {safeName}", false),
            (harvestDate, "Harvest", $"ERNTE fällig für {safeName} (1W/3T-Regel)", true),
        };

        foreach (var slot in slots)
        {
            if (slot.Due < DateTime.Now.AddHours(-1)) continue;
            if (existing.Contains(slot.Due.Date)) continue;
            data.AddReminder(plantId, slot.Due, slot.Type, slot.Msg, slot.Strong);
            added++;
        }

        return added;
    }

    public static int ScheduleGenderFollowUps(DataService data, Guid plantId, string plantName)
    {
        if (data == null) return 0;
        var safeName = DataService.SanitizeUserInput(plantName, 60);
        int added = 0;
        for (int day = 4; day <= 12; day += 4)
        {
            var due = DateTime.Now.AddDays(day);
            if (data.Reminders.Any(r => r.PlantId == plantId && r.Type == "Gender" && r.DueDate.Date == due.Date && !r.IsCompleted))
                continue;
            data.AddReminder(plantId, due, "Gender", $"Geschlechts-Kontrolle (alle 4 Tage): {safeName}", strong: day == 4);
            added++;
        }
        return added;
    }
}