namespace CannAlyse.Client.Models;

/// <summary>
/// Persistente App-Einstellungen (lokal in data.json).
/// Privacy-first: Alle User-Daten bleiben lokal.
/// Die Cloud-Datenbank (KnowledgeServer) dient NUR als reine Wissens-/Bildquelle (anonymisierte Beiträge).
/// </summary>
public class AppSettings
{
    public const int CurrentSchemaVersion = 3;

    public string OllamaHost { get; set; } = "http://localhost:11434";
    public string PreferredVisionModel { get; set; } = "qwen2.5-vl:7b";
    public int OllamaTimeoutSeconds { get; set; } = 90;

    // === Knowledge Server (zentraler Datenmassenspeicher für Wissen + anonymisierte Bilder) ===
    // Default: localhost für Self-Hosting. User kann eigenen Server eintragen.
    public string KnowledgeServerUrl { get; set; } = "http://localhost:5000";

    // Freiwillige anonymisierte Bildbeiträge (opt-in, Privacy-first)
    public bool EnableCloudContribution { get; set; } = false;

    // Optional: Cloud für visuellen Abgleich in Scanner nutzen (nach lokalem Run)
    public bool UseCloudForVisualMatching { get; set; } = false;

    /// <summary>
    /// KI-Modus (v0.3.0): Auto | OllamaOnly | SimulationOnly. Vom User wählbar.
    /// </summary>
    public AiMode AiMode { get; set; } = AiMode.Auto;
}