using System;
using System.Threading.Tasks;
using CannAIyse.IQ.Models;

namespace CannAIyse.IQ.Services;

/// <summary>
/// Lokaler KI-Service für Bildanalyse (Ollama / lokale Modelle).
/// </summary>
public class LokalerKiService
{
    public async Task<PflanzenAnalyseErgebnis> AnalyzeImageAsync(string? imagePath)
    {
        // Platzhalter für lokale KI-Analyse
        await Task.Delay(100);
        return new PflanzenAnalyseErgebnis();
    }
}