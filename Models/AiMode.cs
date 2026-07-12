namespace CannAlyse.Client.Models;

/// <summary>
/// Steuert, wie CannAlyse die lokale KI (Ollama/Vision) nutzt.
/// Vom User in den Einstellungen wählbar (KI-Modus-Feature v0.3.0).
/// </summary>
public enum AiMode
{
    /// <summary>
    /// Automatisch: Ollama wird genutzt wenn erreichbar, sonst ehrlicher lokaler Simulations-Fallback.
    /// </summary>
    Auto = 0,

    /// <summary>
    /// Nur echte lokale KI (Ollama). Kein stiller Fallback – bei Fehler klare Meldung statt Simulation.
    /// </summary>
    OllamaOnly = 1,

    /// <summary>
    /// Reine Simulation (Beta, 100% lokal, keine Netzwerkverbindung zu Ollama).
    /// </summary>
    SimulationOnly = 2
}
