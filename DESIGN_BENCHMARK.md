# DESIGN_BENCHMARK – Cannabis Grow-Tracker UI (Inspiration)

> **Hinweis:** Dieses Dokument dient ausschließlich als **Inspirations- und Benchmark-Referenz**.  
> CannAlyse.io braucht ein **komplett eigenständiges, unverwechselbares Design** – keine Kopie von Jane, Pulse, Canopy oder anderen Apps.

**Analysierte Referenzen:** Grow with Jane, Pulse Grow, Canopy (Hobby-Grow), ergänzend AgTech-UI-Prinzipien  
**Stand:** Juli 2026 · **Zielplattform CannAlyse:** Desktop (Avalonia), privacy-first, lokal

---

## 1. Farbpaletten

| App | Muster | Relevanz für CannAlyse |
|-----|--------|------------------------|
| **Grow with Jane** | Light-, **Dark-** und **Black-Theme** (seit v1.7); Grün als Markenfarbe, aber Theme-wechselbar | Nutzer arbeiten oft in dunklen Grow-Räumen → Dark Mode ist kein Luxus, sondern Kontext |
| **Pulse Grow** | Neutrales Light/Dark mit **dezenten Akzentfarben**; Dashboard-Hintergrund zurückhaltend, Metriken im Fokus | Sensor-/Analyse-Apps profitieren von ruhigen Flächen + farbigen Datenpunkten |
| **Branche allgemein** | Erdtöne, Waldgrün, Schiefergrau; **keine Neon-Tech-Farben** (waschen bei Grow-Licht aus) | Hoher Kontrast wichtiger als „schöne“ Pastelltöne |

**Learning:** Zweistufige Palette denken – **Basis (Hintergrund/Surface)** + **Semantik (Status/Akzent)**. Grün darf Markenzeichen sein, aber Statusfarben (OK/Warnung/Kritisch) sollten unabhängig vom Markengrün funktionieren (Ampel-Logik: Grün/Gelb/Rot oder Blau/Orange/Rot).

---

## 2. Layout-Muster

| App | Muster |
|-----|--------|
| **Grow with Jane** | **Dashboard-first** mit konfigurierbarer Toolbar; v3: **Unified Garden View** (Pflanzen + Umgebungen zusammen); Growlog als zentrale Timeline |
| **Pulse Grow** | **Raum-/Device-Hierarchie** → Dashboard mit **Metrik-Grid** (Temp, RH, VPD, Licht, CO₂); Charts als Drill-Down |
| **Canopy / AgTech** | Kartenraster für Multi-Plant-Übersicht; Umgebungsgruppierung (Indoor/Outdoor, Zelt A/B) |

**Learning:** Drei Ebenen etablieren – **Übersicht (Dashboard)** → **Entität (Pflanze/Raum)** → **Detail (Analyse/Log/Chart)**. Desktop: Sidebar + Content-Bereich (CannAlyse-Ansatz passt); Mobile später: Bottom-Navigation mit max. 5–6 Bereichen.

---

## 3. Typografie

| App | Muster |
|-----|--------|
| **Grow with Jane** | v2.5: **komplettes UI-Refresh inkl. neuer Typografie**; klare Hierarchie (Header → Section → Meta) |
| **Pulse Grow** | Große **Zahlenwerte** für Live-Metriken, kleine Einheiten (°C, %, kPa); Labels dezent |
| **AgTech-Best-Practice** | **Schwere Schriftschnitte** (SemiBold/Bold) für Werte, die aus 1–2 m Entfernung lesbar sein müssen |

**Learning:** Typografie-Hierarchie strikt: **Display** (große Metrik/Score, z. B. „78% Wohlbefinden“) → **Section** (15–18 px, Bold) → **Body** (11–13 px) → **Caption** (9–10 px, gedämpft). Zahlen und Einheiten visuell trennen (Wert groß, Einheit klein).

---

## 4. Status-Indikatoren

| App | Muster |
|-----|--------|
| **Pulse Grow** | **Min/Max-Schwellen** für pH, RH, CO₂; Werte außerhalb Range = visuell hervorgehoben; VPD als Kern-KPI |
| **Grow with Jane** | **Stage-Chips** und **Age-Chips** im Pflanzen-Header (Vegetative, Flower, Tag 42); Trend-Charts mit Summary Stats |
| **Branche** | Fortschrittsbalken, Ampel-Badges, Confidence-Scores bei KI-Empfehlungen |

**Learning:** Status nie nur als Text – kombinieren aus **Chip/Badge** + **Farbe** + optional **Sparkline/Trend**. Für CannAlyse-Analyse: z. B. Trichom-Reife, Stress-Level, Ernte-Fenster als sofort erkennbare visuelle Signale (nicht nur Prozentzahl).

---

## 5. Card-Design

| App | Muster |
|-----|--------|
| **Grow with Jane** | v1.4: **vereinheitlichte Action-Card-Styles**; Pflanzenkarten mit Avatar/Foto, Strain, Stage; Reminder-Cards im Dashboard |
| **Pulse Grow** | **Metrik-Karten** pro Sensorwert (Icon + Label + großer Wert + Trend); abgerundete Ecken, leichte Schatten/Borders |
| **AgTech** | Foto-zentrierte Karten für Pflanzen-Journal; Gruppierung nach Umgebung |

**Learning:** Zwei Card-Typen definieren – **(A) Metrik/Status-Card** (kompakt, scannbar) und **(B) Aktions-/Journal-Card** (mehr Kontext, Foto, Zeitstempel). Einheitliche `CornerRadius` (6–12 px), konsistente Padding-Werte, dezente Border statt starker Schatten (Desktop-Ästhetik).

---

## 6. Navigation

| App | Muster |
|-----|--------|
| **Grow with Jane** | Tab-/Bottom-Nav: Garden, Explore/Community, Profile; Dashboard-Toolbar anpassbar; Deep Links zu Growlogs |
| **Pulse Grow** | Geräte-Liste → Raum-Dashboard → Einstellungen/Alerts; Account-Settings mit Theme-Switch |
| **CannAlyse (aktuell)** | **Sidebar** mit 6 Bereichen + Header (Suche, Theme) + **StatusBar** unten |

**Learning:** Navigation nach **Nutzer-Intent** statt Feature-Liste: „Wie geht es meinen Pflanzen?“ (Dashboard) → „Analysieren“ → „Planen“ → „Wissen“ → „Berichte“ → „Einstellungen“. Globale Suche und Privacy-Status im Header (CannAlyse-Differenzierung). Shortcuts (Strg+1–6) für Power-User beibehalten.

---

## 7. Charts & Datenvisualisierung

| App | Muster |
|-----|--------|
| **Grow with Jane** | v3.1: **automatisierte Growlog-Charts** mit Trend, Summary Stats, Timeline-Filter für Logs/Aktionen/Fotos |
| **Pulse Grow** | Historische Verläufe pro Metrik; VPD-Rechner und Charts als Lern-Ressource |
| **Trend 2026 (AgTech)** | **Agentic UI**: nicht nur „Was?“ sondern „Was jetzt tun?“ – Empfehlung neben Chart |

**Learning:** Charts als **sekundäre Ebene** – primär Score/Status auf einen Blick, Chart erst bei Tap/Expand. Für CannAlyse: Analyse-Verlauf über Zeit (Trichom-Entwicklung, Stress-Trend) als optionaler Drill-Down, nicht als Startbildschirm.

---

## 8. Theme, Kontext & Vertrauen

| App | Muster |
|-----|--------|
| **Grow with Jane** | Dark/Black für Nacht-Grows; Light für Tageslicht; Community + AI „Jane“ als Vertrauensanker |
| **Pulse Grow** | Expliziter **Light/Dark-Toggle** in User Settings; klare Gerätebenennung |
| **CannAlyse** | **100% lokal, keine Cloud** – Privacy als UX-Element (nicht nur Legal-Text) |

**Learning:** Theme-Switch (Light/Dark) früh einplanen. **Vertrauen visuell verankern**: Offline-Badge, „Letzter Scan“, „Daten auf diesem Gerät“ in StatusBar – das ist CannAlyse-USP und sollte designseitig prominent, aber nicht aufdringlich sein.

---

## Was CannAlyse bewusst ANDERS machen sollte

| Benchmark-Muster | CannAlyse-Differenzierung |
|------------------|---------------------------|
| Cloud-Sync, Social Feed (Jane) | Kein Community-Tab, kein öffentliches Growlog |
| Hardware-Sensor-Fokus (Pulse) | **Bild-/KI-Analyse** im Zentrum, nicht Live-Sensor-Grid |
| Generisches Grow-Grün | **Eigene Farbidentität** – z. B. analytisch/wissenschaftlich statt „Leafy Green App #47“ |
| Feature-Überladung | Fokus auf 6 klare Bereiche, progressive Offenlegung komplexer Daten |

---

## Nächste Schritte (Design, nicht Implementierung)

1. **Design Tokens** definieren (Farben, Radii, Spacing, Typo-Skala) – unabhängig von aktuellem `#2E7D32`-Hardcoding  
2. **Zwei Card-Komponenten** spezifizieren (Metrik vs. Journal)  
3. **Status-System** dokumentieren (OK / Attention / Critical + Icon-Set)  
4. **Dark-Theme-Palette** als Ergänzung zu Light, nicht nur Farbumkehrung  
5. **CannAlyse-Mockups** erstellen, die keiner Referenz-App ähneln

---

## Fancy UI-Enhancements (DesignResearchAgent v0.2.1)

**Kurze Ergänzung:** Konkrete Vorschläge, um das aktuelle Design (bereits mit ersten Gradienten, BoxShadows und Hover-Scales in App.axaml) von schlicht zu etwas **Ausgefallenerem** zu machen – mehr visuelle Tiefe, botanische Details, Motion, Akzente und Elevation, ohne generischen Template-Look. 

**Strikt an Identität:** botanisch-wissenschaftlich (Mikroskop/Herbarium/Lab-Glas/Petri), privacy-first (visuell verankert), lokal, Farben: Deep Green (#1A3328, #2D5A3D) + Amber (#C9A227) + Sage-Akzente. Keine Funktionalitätsänderungen. Nur visuelle/Style-Enhancements in Styles, Brushes und leichten XAML-Deko-Elementen.

**Basierend auf DESIGN_BENCHMARK-Analyse (Grow with Jane, Pulse Grow, Canopy etc.):**
- Jane: Unified Cards mit Strain/Stage-Chips, Avataren, Action-Cards, Dark/Black für Grow-Räume, Timeline-Visuals → Learning: reichhaltige, sofort scannbare Status-Elemente + Cards mit Kontext.
- Pulse: Metrik-Grid mit großen Werten, Trends, dezenten Akzenten, Schwellen-Highlights → Learning: Metriken prominent, ruhige Surfaces + farbige Daten.
- Canopy/AgTech: Kartenraster, Gruppierungen → Learning: visuelle Hierarchie durch Elevation und Gruppierung.
- Allgemein: Erdtöne/Waldgrün, keine Neon; dezente Elevation; Status via Chip+Farbe+optional Sparkline. 
- CannAlyse-Differenzierung: Statt Copy → eigenständiges "Botanical Lab"-Feeling mit wissenschaftlicher Präzision + Naturdetails. Privacy als UX-Highlight (lokale Badges prominent, nicht nur Text).

**7 konkrete Fancy-Verbesserungsvorschläge:**

1. **Subtile botanische Textur-Overlays**  
   Blattadern- (Leaf Vein) oder Trichom-Muster als DrawingBrush oder eingebettetes low-opacity SVG (Opacity 4–8 %) als Background auf `card`, `result-card`, `inset-panel` und Content-Bereichen. Nur bei genauer Betrachtung erkennbar – wie Objektträger unter Mikroskop oder gepresste Herbarium-Proben. In Dark Mode: wärmere amberfarbene Adern für "Nacht-Grow"-Stimmung. Verleiht wissenschaftliche Tiefe ohne Aufdringlichkeit.

2. **Mehrschichtige Elevation und Material-Differenzierung**  
   Erhöhe visuelle Tiefe: Cards mit gestaffelten BoxShadows (ambient soft + directional + optional Amber-Accent-Shadow). Zusätzlich 1px Top-Highlight-Gradient für "Lab-Glas"- oder "Harzoberflächen"-Effekt. 
   - Metrik-/Result-Cards: Petri-Dish-Ästhetik (runde, inset, leichte Bevel).
   - Journal-/Planungs-Cards: Herbarium-Press-Look (etwas texturierter Rand, gedämpfterer Fill).
   Baut auf bestehenden 14px Corners + Shadows auf, macht Elevation spürbarer und nicht flach.

3. **Amber-Resin-Glows und Akzent-Highlights**  
   Für Amber-Buttons (accent), positive Wellbeing, Ernte-Reminders und ausgewählte Items: sanfter Amber-Glow via erweitertem BoxShadow (#C9A227 mit niedriger Opacity). Auf Interaktion (Hover/Active/Status-Change): dezente Puls-Animation (kleine RenderTransform-Scale kombiniert mit Opacity, 180–250ms). Amber symbolisiert Trichom-Harz-Glanz und hebt privacy-relevante Aktionen (z. B. Ernte) hervor – ohne Neon.

4. **Botanisch erweiterte Status- und Chip-Visuals**  
   Ersetze/ergänze einfache Badges durch "Leaf-Stage"- oder "Trichom-Ring"-Chips: abgerundete Formen mit inneren Ader-Linien (via Border oder Path), sanften Farbverläufen (DeepGreen zu Sage). 
   Wellbeing: segmentierter oder radialer Balken mit botanischem Twist (z. B. Blatt-Silhouetten als Stops). 
   Critical/Attention: Amber-Rand + subtiler Pulse. 
   Kombiniere mit Trend-Indikatoren (Mini-Pfeile oder Platzhalter für Sparklines). Erfüllt Benchmark-Learning zu "Chip + Farbe + Sparkline".

5. **Dezente, kontextuelle Motion-Micro-Interactions**  
   Erweitere vorhandene scale-Transforms: 
   - Analyse-Ergebnis-Karten und Result-Grid: Enter-Animation mit Fade + leichter Slide (Opacity + TranslateTransform).
   - Sidebar-Selected: animierter Amber-Linksbalken (Sliding Accent).
   - Generelle Hovers: natural Lift (leichte Y-Translation + Scale) mit easing.
   Dauer 120–300ms, immer subtil und funktional (kein Eye-Candy). Passt zu fokussiertem, lokalem Tool-Charakter. Nutzt Avalonia-Transitions.

6. **Layered Gradients für immersive Tiefe**  
   Header: Linear-Gradient erweitern um Edge- oder Radial-Elemente (simuliert Licht aus Grow-Raum-Fenster). 
   Metrik-Panels und Wellbeing: soft radial Gradient (Mitte heller, Ränder tiefer) für fokussiertes "Labor-Licht". 
   Buttons (bereits gradient): Multi-Stop-Gradients mit Amber-Highlight am oberen Rand bei .accent. 
   Erzeugt visuelle Dimension statt flacher Flächen.

7. **Dekorative botanische Elemente + verstärkte Privacy-Visuals**  
   Section-Übergänge: "Stängel-Divider" (horizontale Linien mit Node-Punkten via Path oder Border-Styles) statt simpler Trennlinien. Wiederholte kleine Blatt- oder Trichom-Motive als dezente Eck-Accente. 
   CA-Logo: Inneres stilisiertes Blatt-Silhouette (kleines Path-Element in Amber) innerhalb des Rings. 
   Privacy-Badges ("100% lokal"): embossed Look + kombinierter Leaf+Lock-Motiv; StatusBar mit warmem Amber-Rand. Macht Privacy zum charakteristischen, nicht nur textuellen Merkmal (wie im Benchmark empfohlen).

**Umsetzungs-Hinweise (keine Funktionsänderung):**
- Erweitere Tokens aus DESIGN_SYSTEM.md (keine neuen Farben).
- Technik: LinearGradientBrush / RadialGradientBrush, BoxShadow (multi), RenderTransform + Storyboard/Transitions, DrawingBrush/Path für botanische Deko, ggf. leichte zusätzliche Border-Layer in Views.
- Dark-Theme gezielt als "kontrollierter Nacht-Grow-Labor": tiefere, samtige Surfaces, Amber als primäres warmes Licht, leichte Vignette/Edge-Gradients für Immersion.
- Kontrast & Usability: Bei typischem Grow-Licht (starkes Rot/Blau) weiterhin hochkontrastig halten.
- Nächste Schritte ergänzen: Nach Tokens/Cards → diese Enhancements als "Botanical Depth Layer" priorisieren.

Diese Vorschläge heben CannAlyse von schlichtem Utility zu einem einzigartigen, haptisch anmutenden botanisch-wissenschaftlichen Desktop-Tool mit Charakter und Tiefe – passend zu privacy-first und lokal. Nicht "schöner", sondern **ausgefallener und unverwechselbar**.

*Ergänzt durch DesignResearchAgent gemäß Composer-Rahmenplan – 11.07.2026. Quellen: Bestehendes DESIGN_BENCHMARK.md + Ist-Analyse der .axaml-Dateien (App.axaml, MainWindow.axaml, Views/*).*

---

*Quellen: Grow with Jane App Store/Changelog (v1.7–v3.1), Pulse Help Center (Theme-Docs), AgTech UI/UX-Leitfäden, CannAlyse App.axaml (Ist-Zustand)*