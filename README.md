# 🍃 CannAIyse.IQ

**Der intelligente Cannabis-Anbau-Assistent**

Eine privacy-first, local-first .NET 9 Avalonia Desktop-Anwendung, die als langfristiger „Grow-Buddy“ für den gesamten Anbauzyklus dient.

---

## ✨ Kernfunktionen

| Funktion                    | Beschreibung                                      |
|----------------------------|---------------------------------------------------|
| **Bildanalyse**            | Trichome, Geschlecht, Ertrag, Gesundheit          |
| **Persistentes Gedächtnis**| Merkt sich alle Grows über Wochen und Monate      |
| **CannaBible**             | Lokale Wissensdatenbank mit Multi-Kriterien-Matching |
| **Live-Kamera + Sprache**  | Geplant                                           |
| **Datenschutz**            | 100 % lokal, Cloud nur mit expliziter Einwilligung |

## 🖼️ Logo

Das **vintage-botanische Logo** (`logo-L3-vintage-botanical.svg`) aus den Quelldaten wurde als Hauptsymbol ausgewählt und als App-Icon eingebunden.

## 📁 KONZEPT

Alle Konzeptbilder, Mockups, Logos und Design-Dateien befinden sich im Ordner `KONZEPT`.

---

## 🛠 Technischer Aufbau

- **UI**: Avalonia + MVVM (CommunityToolkit.Mvvm)
- **Analyse**: Hybrider Ansatz (lokale ONNX-Modelle + datenschutzkonformer MCP-Proxy)
- **Daten**: Lokale SQLite + DPAPI-Verschlüsselung
- **KI**: QwenCloud (Entwicklung) + lokale Modelle (Betrieb) + Hintergrund-Agent

## 🚀 Entwicklung

- Immer mit `@plan` in OpenCode beginnen
- Strenger Plan → Build Workflow
- Alles konsequent auf **Deutsch**

---

**CannAIyse.IQ – Intelligenz für deinen Grow.**  
*Alles auf Deutsch. Alles lokal. Alles für den Anbauer.*