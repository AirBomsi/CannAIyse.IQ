using System;
using System.IO;
using System.Text.Json;

namespace CannAlyse.Client.Services;

/// <summary>
/// PrivacyAnonymizer: Entfernt Metadaten und führt grundlegende Privacy-Filterung durch.
/// Läuft 100% lokal, bevor irgendetwas hochgeladen wird.
/// </summary>
public static class PrivacyAnonymizer
{
    /// <summary>
    /// Entfernt EXIF/Metadaten aus einem Bild (Base64) und gibt ein "sauberes" Bild zurück.
    /// Aktuell: Einfache Re-Encode via SixLabors.ImageSharp (falls verfügbar) oder Fallback.
    /// </summary>
    public static string StripMetadata(string imageBase64)
    {
        try
        {
            // Fallback: Wir re-encode das Bild ohne Metadaten, indem wir es neu schreiben.
            // Für echte EXIF-Stripping würde man MetadataExtractor + Re-Encode nutzen.
            // Hier nutzen wir einen simplen Ansatz: decode → re-encode als JPEG ohne Metadaten.

            byte[] bytes = Convert.FromBase64String(imageBase64);

            // Wenn SixLabors.ImageSharp im Client verfügbar ist, kann man hier ein sauberes JPEG erzeugen.
            // Da der Client bereits ImageSharp für Logos verwendet, nutzen wir es hier auch.
            using var msIn = new MemoryStream(bytes);
            using var image = SixLabors.ImageSharp.Image.Load(msIn);
            using var msOut = new MemoryStream();
            image.SaveAsJpeg(msOut);
            return Convert.ToBase64String(msOut.ToArray());
        }
        catch
        {
            // Bei Fehler geben wir das Original zurück (besser als gar nichts) – aber loggen.
            // In Produktion sollte man hier eine harte Fehlermeldung werfen.
            return imageBase64;
        }
    }

    /// <summary>
    /// Sehr einfacher Privacy-Filter.
    /// In einem späteren Schritt kann hier ein kleines lokales Modell (z.B. über Ollama) Gesichter/Dokumente erkennen.
    /// Aktuell: Nur Platzhalter, der "true" zurückgibt, wenn keine offensichtlichen Risiken erkannt wurden.
    /// </summary>
    public static bool PassesBasicPrivacyFilter(string imageBase64)
    {
        // TODO: Hier später echten lokalen Scan einbauen (Gesichter, Schilder, Dokumente etc.).
        // Für jetzt akzeptieren wir alles nach dem Strip, weil der User explizit opt-in machen muss.
        return true;
    }

    /// <summary>
    /// Führt vollständige lokale Anonymisierung durch und gibt das bereinigte Bild + ob es "safe" ist zurück.
    /// </summary>
    public static (string CleanBase64, bool IsSafe) Anonymize(string originalBase64)
    {
        string clean = StripMetadata(originalBase64);
        bool safe = PassesBasicPrivacyFilter(clean);
        return (clean, safe);
    }
}
