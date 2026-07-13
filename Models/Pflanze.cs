using System;
using System.Collections.Generic;

namespace CannAIyse.IQ.Models;

/// <summary>
/// Repräsentiert eine einzelne Pflanze im Grow.
/// </summary>
public class Pflanze
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public DateTime ErstellungsDatum { get; set; } = DateTime.Now;
    public DateTime? LetzteAnalyse { get; set; }
    public PflanzenAnalyseErgebnis? LetzteAnalyseErgebnis { get; set; }
    public DateTime? GeplantesErnteDatum { get; set; }
    public List<JournalEintrag> JournalEintraege { get; set; } = new();
    public bool IstBeispiel { get; set; }
}