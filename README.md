# CannAIyse.IQ

**Der intelligente Cannabis-Anbau-Assistent**

Eine privacy-first, local-first .NET 9 Avalonia Desktop-Anwendung, die als langfristiger „Grow-Buddy“ fungiert.

## Kernfunktionen
- **Hochpräzise Bildanalyse**: Trichom-Erkennung (milky/amber Verhältnis), Geschlechtsbestimmung, Ertrags-Schätzung, Pflanzengesundheit
- **Persistentes Gedächtnis**: Merkt sich deine Grows über Wochen und Monate, gibt kontextbezogene Ratschläge und Erinnerungen
- **CannaBible**: Local-first Wissensbasis mit probabilistischem Multi-Kriterien-Matching
- **Live-Kamera + Sprachmodus** (geplant)
- **Privacy by Design**: Standardmäßig 100% lokal, optionale anonymisierte Cloud-Funktionen nur mit expliziter Zustimmung

## Technischer Stack
- **UI**: Avalonia UI + MVVM (CommunityToolkit.Mvvm)
- **Analyse**: Hybrid-Ansatz (lokale ONNX-Modelle + privacy-schonender MCP/Proxy zu starken Modellen)
- **Daten**: Lokale SQLite + DPAPI-Verschlüsselung, optionaler Supabase-MCP
- **KI**: QwenCloud für die Entwicklung, lokale Modelle für den Echtbetrieb, Background-Agent für kontinuierliche Verbesserung

## Projektstatus
Saubere Migration der bisherigen CannAlyse-Codebasis. Der Fokus liegt jetzt auf **MCP „analysis“**, persistentem Gedächtnis und einem autonomen Background-Agenten.

**Repository**: https://github.com/DEIN-BENUTZERNAME/CannAIyse.IQ (nach dem Push aktualisieren)

## Entwicklung
- Immer mit `@plan` in OpenCode beginnen
- Strengen Plan → Build Workflow einhalten
- Die `dotnet`-Skill für Konventionen nutzen

Entwickelt mit Präzision für verantwortungsvollen Anbau.

---
*CannAIyse.IQ – Intelligenz für deinen Grow.*