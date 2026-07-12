using System;

namespace CannAlyse.Client.Models;

/// <summary>
/// Lokaler Reminder (keine Cloud-Notifications). Wird per Timer geprüft.
/// Typen: Ernte (Harvest), Trichom-Scan, Gender-Alarm (nach Analyse), Benutzerdefiniert.
/// </summary>
public class Reminder
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? PlantId { get; set; }
    public string? PlantName { get; set; }
    public DateTime DueDate { get; set; }
    public string Type { get; set; } = "Custom"; // "Harvest", "Trichome", "Gender", "Custom"
    public string Message { get; set; } = string.Empty;
    public bool IsCompleted { get; set; } = false;
    public bool IsStrongAlarm { get; set; } = false; // Für Harvest/Gender: starker visuell+akustisch
}
