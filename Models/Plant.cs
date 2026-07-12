using System;
using System.Collections.Generic;
using CannAlyse.Client.Models;

namespace CannAlyse.Client.Models;

/// <summary>
/// Repräsentiert eine einzelne Pflanze im lokalen Grow-Room.
/// Alle Daten (Analysen, Journal, Verknüpfungen) bleiben 100% lokal in JSON.
/// </summary>
public class Plant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Unbenannte Pflanze";
    public DateTime Created { get; set; } = DateTime.Now;
    public DateTime? LastUpdated { get; set; }

    /// <summary>
    /// Letzte Analyse-Ergebnisse (kann null sein).
    /// </summary>
    public PlantAnalysisResult? LastAnalysis { get; set; }

    /// <summary>
    /// Lokales Journal speziell für diese Pflanze.
    /// </summary>
    public List<JournalEntry> JournalEntries { get; set; } = new List<JournalEntry>();

    /// <summary>
    /// Optional: Geschätzter Ernte-Termin (aus Analyse oder manuell).
    /// </summary>
    public DateTime? EstimatedHarvestDate { get; set; }

    /// <summary>
    /// Markiert, ob dies eine (löschbare) Beispiel-Datensatz ist (lokal simuliert, für Onboarding).
    /// Wird beim SeedSampleData gesetzt. Für UI-Hinweise und Cleanup.
    /// </summary>
    public bool IsSample { get; set; } = false;

    public override string ToString() => $"{Name} ({Id.ToString().Substring(0, 8)})";
}
