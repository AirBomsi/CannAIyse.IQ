using System;

namespace CannAIyse.IQ.Models;

/// <summary>
/// Eintrag im Journal einer Pflanze.
/// </summary>
public class JournalEintrag
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PflanzeId { get; set; }
    public DateTime Datum { get; set; } = DateTime.Now;
    public string Text { get; set; } = string.Empty;
    public string? Typ { get; set; }
}