using System;
using System.Collections.Generic;

namespace CannAlyse.Client.Models;

/// <summary>
/// Ergebnis einer lokalen KI-Analyse (CannAlyse.io)
/// Alle Daten bleiben lokal. Nur Kriterien gehen ggf. zur anonymen Wissens-DB.
/// Erweitert für echte Ollama JSON-Extraktion: detaillierte Trichome, Symptome, Strain-Hints, Confidence.
/// </summary>
public class PlantAnalysisResult
{
    public int EstimatedAgeWeeks { get; set; }
    public double EstimatedYieldGrams { get; set; }
    public DateTime EstimatedHarvestDate { get; set; }
    public double EstimatedThcPercent { get; set; }

    // Trichom-Status detailliert (für JSON aus Vision-Modell)
    public string TrichomeStatus { get; set; } = string.Empty; // z.B. "20% klar, 55% milchig, 25% bernstein"
    public int TrichomeClearPercent { get; set; }
    public int TrichomeMilkyPercent { get; set; }
    public int TrichomeAmberPercent { get; set; }

    public string Gender { get; set; } = string.Empty; // "weiblich" / "männlich"
    public double GenderConfidence { get; set; } // 0.0 - 1.0 aus Modell

    public int WellbeingLevel { get; set; } // 0-100 wie Thermometer

    public string HealthNotes { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;

    // Neue Kriterien aus Plan: Symptome-Liste, Strain-Hinweise
    public List<string> Symptoms { get; set; } = new List<string>();
    public string StrainHints { get; set; } = string.Empty;

    // Für Bericht + Community Teilen + Quelle (Fallback vs. echte KI)
    public string FullReport { get; set; } = string.Empty;
    public bool IsFallback { get; set; }
    public string SourceModel { get; set; } = string.Empty;
}
