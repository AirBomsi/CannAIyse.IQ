using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CannAlyse.Client.Services;

/// <summary>
/// HTTP client for the central Knowledge + Image Server.
/// All hard-coded strain/symptom data and local matching logic has been removed.
/// The client only talks to the server for knowledge and anonymized images.
/// </summary>
public class KnowledgeService
{
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private string ServerBase => DataService.Instance.Settings.KnowledgeServerUrl?.TrimEnd('/') ?? "http://localhost:5000";

    public record Strain(string Name, string Type, double ThcMin, double ThcMax, int FloweringWeeks, string Effects, string Flavors, List<string> HelpsSymptoms);
    public record Symptom(string Name, string Description, List<string> TypicalCauses, List<string> Fixes, List<string> CriteriaTags);
    public record AnonymizedImage(string Id, Dictionary<string, object> Features, DateTime StoredAt, string FileName);

    // === KNOWLEDGE FROM SERVER ===

    public async Task<List<Strain>> GetAllStrainsAsync()
    {
        try
        {
            var json = await _http.GetStringAsync($"{ServerBase}/api/knowledge/strains");
            return JsonSerializer.Deserialize<List<Strain>>(json, _jsonOpts) ?? new List<Strain>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[KnowledgeService] GetAllStrainsAsync error: {ex.Message}");
            return new List<Strain>();
        }
    }

    public async Task<List<Symptom>> GetAllSymptomsAsync()
    {
        try
        {
            var json = await _http.GetStringAsync($"{ServerBase}/api/knowledge/symptoms");
            return JsonSerializer.Deserialize<List<Symptom>>(json, _jsonOpts) ?? new List<Symptom>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[KnowledgeService] GetAllSymptomsAsync error: {ex.Message}");
            return new List<Symptom>();
        }
    }

    public async Task<string> MatchAgainstKnowledgeBaseAsync(object criteria, string query = "")
    {
        try
        {
            var payload = new { Criteria = criteria, Query = query };
            var content = new StringContent(JsonSerializer.Serialize(payload, _jsonOpts), Encoding.UTF8, "application/json");

            var resp = await _http.PostAsync($"{ServerBase}/api/knowledge/match", content);
            if (resp.IsSuccessStatusCode)
            {
                return await resp.Content.ReadAsStringAsync();
            }
            return $"Server error: {resp.StatusCode}";
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[KnowledgeService] Match error: {ex.Message}");
            return "Error connecting to Knowledge Server. Check settings and make sure the server is running.";
        }
    }

    // === IMAGES FROM SERVER (anonymized) ===

    public async Task<List<AnonymizedImage>> SearchAnonymizedImagesAsync(Dictionary<string, object> features)
    {
        try
        {
            var payload = new { Features = features };
            var content = new StringContent(JsonSerializer.Serialize(payload, _jsonOpts), Encoding.UTF8, "application/json");
            var resp = await _http.PostAsync($"{ServerBase}/api/images/search", content);
            if (!resp.IsSuccessStatusCode) return new List<AnonymizedImage>();

            var json = await resp.Content.ReadAsStringAsync();
            var wrapper = JsonSerializer.Deserialize<SearchWrapper>(json, _jsonOpts);
            return wrapper?.Results ?? new List<AnonymizedImage>();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[KnowledgeService] SearchAnonymizedImages error: {ex.Message}");
            return new List<AnonymizedImage>();
        }
    }

    public async Task<string?> GetAnonymizedImageBase64Async(string id)
    {
        try
        {
            var resp = await _http.GetAsync($"{ServerBase}/api/images/example/{id}");
            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync();
            var obj = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json, _jsonOpts);
            if (obj != null && obj.TryGetValue("imageBase64", out var b64El))
                return b64El.GetString();
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[KnowledgeService] GetAnonymizedImageBase64 error: {ex.Message}");
            return null;
        }
    }

    private record SearchWrapper(List<AnonymizedImage> Results);
}
