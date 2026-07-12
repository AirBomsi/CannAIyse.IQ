using System;

namespace CannAlyse.Client.Models;

/// <summary>
/// Ein einzelner Journal-Eintrag (lokal, privat).
/// Kann einer Pflanze oder global zugeordnet sein.
/// </summary>
public class JournalEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string Text { get; set; } = string.Empty;
    public Guid? PlantId { get; set; }
    public string? PlantName { get; set; } // Denormalisiert für einfache Anzeige

    public override string ToString() => $"{Timestamp:dd.MM. HH:mm} – {Text}";
}
