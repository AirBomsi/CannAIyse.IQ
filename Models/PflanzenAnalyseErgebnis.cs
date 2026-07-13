using System;

namespace CannAIyse.IQ.Models;

/// <summary>
/// Ergebnis einer Bildanalyse einer Pflanze.
/// </summary>
public class PflanzenAnalyseErgebnis
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime AnalyseZeitpunkt { get; set; } = DateTime.Now;
    public string Geschlecht { get; set; } = string.Empty;
    public double GeschlechtsSicherheit { get; set; }
    public string TrichomStatus { get; set; } = string.Empty;
    public double TrichomMilkyProzent { get; set; }
    public double TrichomAmberProzent { get; set; }
    public double GeschaetzterThcProzent { get; set; }
    public string Empfehlung { get; set; } = string.Empty;
    public int WohlbefindenLevel { get; set; }
    public string? BildPfad { get; set; }
}