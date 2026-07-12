using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace CannAlyse.Client.Services;

/// <summary>
/// ImageContributionService
/// - Läuft 100% lokal
/// - Macht Stripping + Privacy-Check
/// - Lädt nur bei explizitem Opt-in anonymisierte Daten hoch
/// </summary>
public class ImageContributionService
{
    private readonly KnowledgeService _knowledgeService = new();

    public record ContributionResult(bool Success, string? Message, string? ServerImageId);

    /// <summary>
    /// Führt die vollständige lokale Anonymisierung durch und lädt bei Opt-in hoch.
    /// </summary>
    public async Task<ContributionResult> ContributeAsync(string originalImageBase64, Dictionary<string, object> extractedFeatures)
    {
        var settings = DataService.Instance.Settings;

        if (!settings.EnableCloudContribution)
        {
            return new ContributionResult(false, "Cloud-Beitrag ist deaktiviert (Opt-in in den Einstellungen).", null);
        }

        // 1. Lokale Anonymisierung
        var (cleanBase64, isSafe) = PrivacyAnonymizer.Anonymize(originalImageBase64);

        if (!isSafe)
        {
            return new ContributionResult(false, "Bild wurde lokal als potenziell privatsphäre-relevant erkannt und nicht hochgeladen.", null);
        }

        // 2. Upload an den Server (nur anonymisierte Daten + Features)
        try
        {
            // Wir nutzen den bestehenden POST /api/images/upload des Servers
            var payload = new
            {
                AnonymizedImageBase64 = cleanBase64,
                Features = extractedFeatures
            };

            var json = System.Text.Json.JsonSerializer.Serialize(payload);
            var content = new System.Net.Http.StringContent(json, System.Text.Encoding.UTF8, "application/json");

            using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            var url = (settings.KnowledgeServerUrl?.TrimEnd('/') ?? "http://localhost:5000") + "/api/images/upload";

            var resp = await http.PostAsync(url, content);
            if (resp.IsSuccessStatusCode)
            {
                var respJson = await resp.Content.ReadAsStringAsync();
                // Erwarten { id, status, ... }
                var result = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(respJson);
                string? id = result != null && result.TryGetValue("id", out var idVal) ? idVal?.ToString() : null;

                return new ContributionResult(true, "Bild erfolgreich anonymisiert und als Beitrag hochgeladen.", id);
            }

            return new ContributionResult(false, $"Upload fehlgeschlagen: {resp.StatusCode}", null);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ImageContributionService] Upload error: {ex.Message}");
            return new ContributionResult(false, "Fehler beim Hochladen des anonymisierten Bildes.", null);
        }
    }
}
