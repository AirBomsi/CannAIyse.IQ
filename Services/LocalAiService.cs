using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using CannAlyse.Client.Models;

namespace CannAlyse.Client.Services;

/// <summary>
/// Lokale KI (Ollama / LocalAI).
/// Alle Bildverarbeitung und Kriterien-Extraktion passiert hier lokal.
/// Keine Bilder werden gespeichert oder hochgeladen (außer bei expliziter freiwilliger anonymisierter Beitrag-Funktion).
/// 
/// Für echte Integration: Ollama auf localhost:11434 laufen lassen (Vision-Modelle).
/// Beispiel: ollama pull llama3.2-vision:11b  oder qwen2.5-vl:7b
/// Fallback nur bei Nicht-Erreichbarkeit (ehrliche Meldung in FullReport).
/// 
/// Hardened: echtes Response-Parsing, Convert mit File.ReadAllBytes, Modell-Fallbacks, Timeouts, Debug-Logging, Kriterien kompatibel zu KnowledgeService/CannaBible.
/// </summary>
public class LocalAiService
{
    private static readonly Lazy<LocalAiService> _instance = new(() => new LocalAiService());
    public static LocalAiService Instance => _instance.Value;

    private static readonly Random _rand = new();
    private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };

    private const string DefaultOllamaHost = "http://localhost:11434";

    private string OllamaBaseUrl 
    {
        get 
        {
            var host = DataService.Instance.Settings.OllamaHost;
            if (!ValidateOllamaHost(host))
            {
                // Ungültiger/gefährlicher Host: warnen und auf sicheren Default zurückfallen (SSRF-Schutz).
                DataService.Instance.Log("Invalid Ollama Host configured, falling back to default: " + host, true);
                return DefaultOllamaHost;
            }
            return host.TrimEnd('/');
        }
    }
    private int OllamaTimeoutSec => Math.Clamp(DataService.Instance.Settings.OllamaTimeoutSeconds, 10, 300);

    public async Task<(bool Available, string Message)> CheckOllamaStatusAsync()
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var resp = await _http.GetAsync($"{OllamaBaseUrl}/api/tags", cts.Token);
            if (!resp.IsSuccessStatusCode)
                return (false, $"Ollama nicht erreichbar ({(int)resp.StatusCode})");
            var body = await resp.Content.ReadAsStringAsync();
            if (body.Contains("models", StringComparison.OrdinalIgnoreCase))
                return (true, $"Ollama erreichbar unter {OllamaBaseUrl}");
            return (false, "Ollama antwortet, aber keine Modelle gefunden.");
        }
        catch (Exception ex)
        {
            return (false, $"Ollama nicht erreichbar: {ex.Message}");
        }
    }

    /// <summary>
    /// Lokale Bildanalyse via Ollama (Vision-Modelle).
    /// - Echter Call + volles "response" Parsing + JSON-Extraktion (inkl. age_weeks, trichome_*, symptoms, strain_hint etc.)
    /// - Fallback nur bei Nichterreichbarkeit/Fehler (FullReport enthält ehrlichen Hinweis).
    /// - Gute Kriterien für KnowledgeService + CannaBible Matching.
    /// - Convert verwendet echte File.ReadAllBytes.
    /// Alle Operationen 100% lokal.
    /// </summary>
    public async Task<PlantAnalysisResult> AnalyzeImageAsync(string? imagePath)
    {
        var mode = DataService.Instance.Settings.AiMode;
        if (mode == AiMode.SimulationOnly)
        {
            return CreateFallbackResult(imagePath, "Simulation Mode", null);
        }
        
        // 1. Sichere Pfad-Validierung (inline hardened, ohne externe Abhängigkeit hier)
        var safePath = DataService.ValidateAndNormalizeImagePath(imagePath);
        
        if (string.IsNullOrWhiteSpace(safePath) || !File.Exists(safePath))
        {
            Debug.WriteLine("[LocalAiService] Fallback wegen ungültigem Pfad.");
            return mode == AiMode.Auto 
                ? CreateFallbackResult(imagePath, "Kein Bildpfad", null) 
                : CreateErrorResult("Invalid image path provided.");
        }
        
        string? ollamaResponseText = null;
        string usedModel = DataService.Instance.Settings.PreferredVisionModel;
        bool ollamaCallSuccess = false;
        
        try
        {
            string base64 = ConvertImageToBase64(safePath);
            
            var modelsToTry = new List<string> { usedModel };
            modelsToTry.AddRange(new[] { "llama3.2-vision:11b", "qwen2.5-vl:7b", "qwen3-vl:4b", "llava:7b", "qwen2-vl:2b" });
            try
            {
                var discovered = await GetPreferredVisionModelAsync();
                if (!string.IsNullOrEmpty(discovered)) modelsToTry.Insert(0, discovered);
            }
            catch { }
            
            foreach (var model in modelsToTry.Where(m => !string.IsNullOrWhiteSpace(m)).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                usedModel = model;
                var payload = new
                {
                    model = model,
                    prompt = "Analysiere dieses Pflanzenbild detailliert. Gib NUR JSON zurück mit Feldern: age_weeks, yield_grams, thc_percent, trichome_clear_percent, trichome_milky_percent, trichome_amber_percent, gender, gender_confidence, wellbeing, symptoms (als Liste passend zu KnowledgeService), strain_hint, notes, recommendation.",
                    images = new[] { base64 },
                    stream = false,
                    options = new { temperature = 0.1 }
                };
                
                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(OllamaTimeoutSec));
                var response = await _http.PostAsync($"{OllamaBaseUrl}/api/generate", content, cts.Token);
                if (response.IsSuccessStatusCode)
                {
                    var resultJson = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(resultJson);
                    if (doc.RootElement.TryGetProperty("response", out var respEl))
                    {
                        ollamaResponseText = respEl.GetString();
                    }
                    if (!string.IsNullOrWhiteSpace(ollamaResponseText)) 
                    {
                        ollamaCallSuccess = true;
                        break;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            DataService.Instance.Log("Ollama call issue", isError: true);
        }
        
        // 4. Echter Parsing der Ollama "response" (JSON-Extraktion)
        if (ollamaCallSuccess && !string.IsNullOrWhiteSpace(ollamaResponseText))
        {
            try
            {
                var pr = ParseOllamaResponse(ollamaResponseText, usedModel, safePath!);
                if (pr != null) return pr;
            }
            catch (Exception pex) { DataService.Instance.Log("LocalAi Parse Fehler: " + pex.Message); }
        }
        
        // 5. Routing based on AiMode
        if (mode == AiMode.Auto)
        {
            return CreateFallbackResult(safePath, "Ollama nicht verfügbar oder Parsing fehlgeschlagen", usedModel);
        }
        else if (mode == AiMode.OllamaOnly)
        {
            return CreateErrorResult($"Ollama analysis failed: { (ollamaCallSuccess ? "Parsing error" : "Connection error") }");
        }
        
        return CreateErrorResult("Unexpected AI Mode state");
    }

    // Neue Hilfs-Methoden für vollständiges Hardening (Parsing, Model-Discovery, Normalisierung)
    private async Task<string?> GetPreferredVisionModelAsync()
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var resp = await _http.GetAsync($"{OllamaBaseUrl}/api/tags", cts.Token);
            if (resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("models", out var arr))
                {
                    foreach (var item in arr.EnumerateArray())
                    {
                        if (item.TryGetProperty("name", out var n))
                        {
                            var nm = n.GetString() ?? "";
                            if (nm.Contains("vision", StringComparison.OrdinalIgnoreCase) || nm.Contains("vl", StringComparison.OrdinalIgnoreCase) || nm.Contains("llava", StringComparison.OrdinalIgnoreCase))
                                return nm;
                        }
                    }
                }
            }
        }
        catch (Exception ex) { DataService.Instance.Log("LocalAiService GetPreferred: " + ex.Message); }
        return null;
    }

    private string? ExtractJsonBlock(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();
        if (text[0] == '{' && text[^1] == '}') return text;

        var mb = Regex.Match(text, @"```(?:json)?\s*([\s\S]*?)\s*```", RegexOptions.IgnoreCase);
        if (mb.Success) { var c = mb.Groups[1].Value.Trim(); try { JsonDocument.Parse(c); return c; } catch { } }

        int si = text.IndexOf('{'), ei = text.LastIndexOf('}');
        if (si >= 0 && ei > si) { var c = text.Substring(si, ei-si+1); try { JsonDocument.Parse(c); return c; } catch { } }
        return null;
    }

    private int? GetIntProp(Dictionary<string, JsonElement> d, params string[] ks)
    {
        foreach (var k in ks) if (d.TryGetValue(k, out var v) && v.TryGetInt32(out int i)) return i;
        return null;
    }
    private double? GetDoubleProp(Dictionary<string, JsonElement> d, params string[] ks)
    {
        foreach (var k in ks) if (d.TryGetValue(k, out var v) && v.TryGetDouble(out double dd)) return dd;
        return null;
    }
    private string? GetStringProp(Dictionary<string, JsonElement> d, params string[] ks)
    {
        foreach (var k in ks) if (d.TryGetValue(k, out var v) && v.ValueKind == JsonValueKind.String) return v.GetString();
        return null;
    }
    private List<string> GetStringListProp(Dictionary<string, JsonElement> d, params string[] ks)
    {
        foreach (var k in ks) if (d.TryGetValue(k, out var v) && v.ValueKind == JsonValueKind.Array)
            return v.EnumerateArray().Select(x => x.GetString() ?? "").Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        return new();
    }

    private PlantAnalysisResult? ParseOllamaResponse(string respText, string model, string imgPath)
    {
        var j = ExtractJsonBlock(respText);
        if (j == null) return null;
        var dict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(j);
        if (dict == null) return null;

        if (!ValidateParsedFields(dict)) return null;

        var r = new PlantAnalysisResult
        {
            FullReport = "Echte lokale KI-Analyse (Ollama Vision-Modell: " + model + ")",
            IsFallback = false,
            SourceModel = model
        };

        r.EstimatedAgeWeeks = Math.Clamp(GetIntProp(dict, "age_weeks", "age") ?? 6, 1, 18);
        r.EstimatedYieldGrams = Math.Round(GetDoubleProp(dict, "yield_grams", "yield") ?? 60, 1);
        r.EstimatedThcPercent = Math.Round(GetDoubleProp(dict, "thc_percent", "thc") ?? 16, 1);

        int cl = GetIntProp(dict, "trichome_clear_percent") ?? 15;
        int ml = GetIntProp(dict, "trichome_milky_percent") ?? 52;
        int am = GetIntProp(dict, "trichome_amber_percent") ?? 20;
        r.TrichomeClearPercent = cl; r.TrichomeMilkyPercent = ml; r.TrichomeAmberPercent = am;
        r.TrichomeStatus = $"{cl}% klar, {ml}% milchig, {am}% bernstein";

        r.Gender = NormalizeGender(GetStringProp(dict, "gender") ?? "weiblich");
        r.GenderConfidence = GetDoubleProp(dict, "gender_confidence") ?? 0.79;
        r.WellbeingLevel = Math.Clamp(GetIntProp(dict, "wellbeing") ?? 70, 0, 100);
        r.HealthNotes = GetStringProp(dict, "notes") ?? "Echte Ollama-Analyse.";
        r.Recommendation = GetStringProp(dict, "recommendation") ?? DefaultRec(r.Gender);

        r.Symptoms = NormalizeSymptoms(GetStringListProp(dict, "symptoms"), r.WellbeingLevel);
        r.StrainHints = GetStringProp(dict, "strain_hint") ?? "";

        r.EstimatedHarvestDate = DateTime.Now.AddDays( Math.Max(5, (10 - r.EstimatedAgeWeeks) * 5) );

        return r;
    }

    private string NormalizeGender(string g) => (g ?? "").ToLower().Contains("männ") || (g ?? "").ToLower().Contains("male") ? "männlich" : "weiblich";
    private string DefaultRec(string g) => g == "männlich" ? "Männliche Pflanze! Sofort trennen." : "Weiblich. Trichom-Checks fortsetzen.";
    private List<string> NormalizeSymptoms(List<string> raw, int wb)
    {
        var canon = new List<string> { "Yellow Leaves (untere)", "Slow Growth", "Nutrient Burn", "Leaf Curl / Einrollen", "Low Trichome Production" };
        var res = new List<string>();
        foreach (var s in raw) { var m = canon.Find(c => c.Contains(s, StringComparison.OrdinalIgnoreCase) || s.Contains(c, StringComparison.OrdinalIgnoreCase)); if (m != null) res.Add(m); else if (!string.IsNullOrWhiteSpace(s)) res.Add(s); }
        if (res.Count == 0 && wb < 72) res.Add("Slow Growth");
        return res.Distinct().ToList();
    }

    private bool ValidateParsedFields(Dictionary<string, JsonElement> dict)
    {
        bool hasAge = GetIntProp(dict, "age_weeks", "age").HasValue;
        bool hasGender = !string.IsNullOrWhiteSpace(GetStringProp(dict, "gender"));
        bool hasTrich = GetIntProp(dict, "trichome_milky_percent").HasValue || GetIntProp(dict, "trichome_clear_percent").HasValue;
        return hasAge && hasGender && hasTrich;
    }

    private struct VarietalBaseline
    {
        public double BaseThc;
        public double BaseYield;
        public int BaseWellbeing;
        public string[] Hints;
    }

    private static readonly Dictionary<string, VarietalBaseline> _baselines = new()
    {
        { "Sativa", new VarietalBaseline { BaseThc = 18.0, BaseYield = 50.0, BaseWellbeing = 80, Hints = new[] { "Sativa-dominant", "Haze", "Jack Herer" } } },
        { "Indica", new VarietalBaseline { BaseThc = 14.0, BaseYield = 80.0, BaseWellbeing = 85, Hints = new[] { "Indica-dominant", "Kush", "Northern Lights" } } },
        { "Hybrid", new VarietalBaseline { BaseThc = 16.0, BaseYield = 65.0, BaseWellbeing = 82, Hints = new[] { "Hybrid", "GG4", "Girl Scout Cookies" } } }
    };

    private PlantAnalysisResult CreateFallbackResult(string? imagePath, string reason = "general", string? attemptedModel = null)
    {
        DataService.Instance.Log("Fallback used: " + reason);
        
        // Deterministic seed based on imagePath (stable across process restarts).
        // NOTE: string.GetHashCode() is randomized per-process in .NET Core, so it
        // must NOT be used here – we compute a stable hash instead.
        int seed = StableSeedFromString(imagePath ?? "default");
        Random detRand = new Random(seed);

        // 1. Determine Variety
        string[] varieties = { "Sativa", "Indica", "Hybrid" };
        string variety = varieties[detRand.Next(varieties.Length)];
        var baseline = _baselines[variety];

        // 2. Simulate Plant State (Deterministic)
        bool isLateBloom = detRand.Next(100) < 40; // 40% chance
        bool hasDeficiency = detRand.Next(100) < 30; // 30% chance
        int age = 4 + detRand.Next(8);

        // 3. Calculate Values with Variance
        double thcModifier = isLateBloom ? 1.2 : 1.0;
        double thc = baseline.BaseThc + (detRand.NextDouble() * 4 - 2) * thcModifier;
        
        double yieldModifier = hasDeficiency ? 0.7 : 1.0;
        double y = baseline.BaseYield + (detRand.NextDouble() * 20 - 10) * yieldModifier;
        
        int wb = baseline.BaseWellbeing + detRand.Next(-15, 10);
        if (hasDeficiency) wb -= 20;
        wb = Math.Clamp(wb, 0, 100);

        // Trichomes: deterministic progression based on age and bloom state
        int milky = 30 + (age * 5);
        if (isLateBloom) milky = Math.Clamp(milky + 20, 0, 80);
        milky = Math.Clamp(milky + detRand.Next(-10, 10), 0, 100);
        
        int amber = isLateBloom ? 10 + detRand.Next(15) : detRand.Next(5);
        int clr = Math.Clamp(100 - milky - amber, 0, 100);
        if (clr < 0) { // Fix overlap
            int diff = Math.Abs(clr);
            milky -= diff / 2;
            amber -= diff / 2;
            clr = 0;
        }

        string g = detRand.Next(10) > 1 ? "weiblich" : "männlich";
        
        var syms = new List<string>();
        if (hasDeficiency) syms.Add("Yellow Leaves (untere)");
        if (wb < 60) syms.Add("Slow Growth");
        if (age > 8 && !isLateBloom) syms.Add("Low Trichome Production");

        return new PlantAnalysisResult
        {
            EstimatedAgeWeeks = age,
            EstimatedYieldGrams = Math.Round(y, 1),
            EstimatedHarvestDate = DateTime.Now.AddDays(isLateBloom ? detRand.Next(1, 7) : detRand.Next(7, 21)),
            EstimatedThcPercent = Math.Round(thc, 1),
            TrichomeClearPercent = clr,
            TrichomeMilkyPercent = milky,
            TrichomeAmberPercent = amber,
            TrichomeStatus = $"{clr}% klar, {milky}% milchig, {amber}% bernstein",
            Gender = g,
            GenderConfidence = 0.75 + (detRand.NextDouble() * 0.2),
            WellbeingLevel = wb,
            HealthNotes = $"Simulation based on {variety} profile. {(hasDeficiency ? "Nutrient deficiency detected." : "General health looks stable.")}",
            Recommendation = g == "männlich" ? "Männliche Pflanze! Sofort räumlich trennen / vernichten." : (isLateBloom ? "Fast harvest window approaching." : "Weiblich. Nächster Trichom-Scan in 3-7 Tagen."),
            Symptoms = syms,
            StrainHints = baseline.Hints[detRand.Next(baseline.Hints.Length)],
            FullReport = "Deterministic Simulation (" + reason + ")",
            IsFallback = true,
            SourceModel = attemptedModel ?? "fallback-deterministic"
        };
    }

    /// <summary>
    /// Stabiler, prozess-übergreifend deterministischer Hash (FNV-1a 32-bit).
    /// Ersetzt string.GetHashCode() (das in .NET Core pro Prozess randomisiert wird).
    /// </summary>
    private static int StableSeedFromString(string s)
    {
        unchecked
        {
            const uint fnvOffset = 2166136261;
            const uint fnvPrime = 16777619;
            uint hash = fnvOffset;
            foreach (char c in s)
            {
                hash ^= c;
                hash *= fnvPrime;
            }
            // In positiven int-Bereich bringen für Random-Seed-Stabilität.
            return (int)(hash & 0x7FFFFFFF);
        }
    }

    private PlantAnalysisResult CreateErrorResult(string message)
    {
        return new PlantAnalysisResult
        {
            FullReport = "Error: " + message,
            IsFallback = false,
            SourceModel = "error",
            WellbeingLevel = 0,
            HealthNotes = "Analysis failed."
        };
    }


    /// <summary>
    /// Validiert den Ollama-Host gegen SSRF-Risiken:
    /// - muss well-formed absolute URL sein
    /// - nur http/https erlaubt
    /// - Link-Local / Cloud-Metadata-Range 169.254.x.x (inkl. 169.254.169.254) blockiert
    /// - AWS/GCP/Azure Metadata Hostnamen blockiert
    /// localhost/127.0.0.1 bleiben erlaubt (lokaler Ollama ist der Regelfall).
    /// </summary>
    private bool ValidateOllamaHost(string host)
    {
        if (string.IsNullOrWhiteSpace(host)) return false;
        if (!Uri.TryCreate(host, UriKind.Absolute, out var uri)) return false;

        // Nur http/https zulassen (kein file://, ftp://, gopher:// etc.)
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;

        string hostName = uri.Host;
        if (string.IsNullOrWhiteSpace(hostName)) return false;

        // Link-Local / Cloud-Metadata (169.254.x.x, insbesondere 169.254.169.254) blockieren.
        if (hostName.StartsWith("169.254.", StringComparison.OrdinalIgnoreCase)) return false;

        // Bekannte Cloud-Metadata-Hostnamen blockieren.
        if (hostName.Equals("metadata.google.internal", StringComparison.OrdinalIgnoreCase) ||
            hostName.Equals("metadata", StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }


    private string ConvertImageToBase64(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                throw new FileNotFoundException("Kein gültiger Bildpfad.");
            }

            var ext = Path.GetExtension(path).ToLowerInvariant();
            if (!new[] { ".jpg", ".jpeg", ".png", ".bmp", ".webp", ".gif" }.Contains(ext))
            {
                DataService.Instance.Log($"LocalAiService: Ungewöhnliches Format {ext} – Bytes werden trotzdem verwendet.");
            }

            var bytes = File.ReadAllBytes(path);
            if (bytes.Length < 10) throw new Exception("Bild zu klein / ungültig.");
            return Convert.ToBase64String(bytes);
        }
        catch (Exception ex)
        {
            DataService.Instance.Log("LocalAiService ConvertImageToBase64: " + ex.Message);
            return Convert.ToBase64String(Encoding.UTF8.GetBytes("IMAGE-LOAD-ERROR"));
        }
    }

    public string EstimateHarvestAndScheduleReminders(DateTime estimatedDate)
    {
        // Simuliert Reminder-Logik wie im Plan:
        // 1x ab einer Woche vor dem Datum
        // 3 Tage vorher jeweils 2x
        var reminders = new List<string>
        {
            $"1 Woche vorher: {estimatedDate.AddDays(-7):dd.MM.yyyy}",
            $"3 Tage vorher (1): {estimatedDate.AddDays(-3):dd.MM.yyyy}",
            $"3 Tage vorher (2): {estimatedDate.AddDays(-2):dd.MM.yyyy}",
            $"1 Tag vorher: {estimatedDate.AddDays(-1):dd.MM.yyyy}"
        };
        return "Geplante Trichom-Scan-Erinnerungen:\n" + string.Join("\n", reminders);
    }

    public string SimulateLiveTrichomeScanBeta()
    {
        int milky = 55 + _rand.Next(20);
        int amber = Math.Max(5, 25 - (milky / 4));
        return "LIVE Trichom-Scan (Beta, Desktop – simuliert):\n" +
               $"Trichome: {milky}% milchig, {amber}% bernstein (lokal simuliert)\n" +
               "Optimaler Erntezeitpunkt: in ca. 4 Tagen (Schätzung)\n" +
               "Empfehlung: Nächster Scan in 3 Tagen.\n\n" +
               "Hinweis: Echte Kamera-Analyse ist für v0.3 (Smartphone-Port) geplant.";
    }

    [Obsolete("Use SimulateLiveTrichomeScanBeta")]
    public string SimulateLiveTrichomeScan() => SimulateLiveTrichomeScanBeta();
}
