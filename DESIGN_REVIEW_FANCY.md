# DESIGN_REVIEW_FANCY – Sign-off Review (Composer Rahmenplan)

**Reviewer:** Design-Reviewer / Sign-off Agent  
**Datum:** 11.07.2026  
**Scope:** App.axaml, MainWindow.axaml, Views/*.axaml (Dashboard, Analyse, Planung, CannaBible, Berichte, Einstellungen)  
**Referenz:** DESIGN_SYSTEM.md (Botanical Lab v0.2.1 – eigenständig, botanisch-wissenschaftlich, privacy-first)  
**Vergleich:** Gegen vorheriges simples Amateur-Design (plain Fluent, harte Farben, keine Elevation/Hover/Gradients)

## Konsistenz mit Design-System

- **Farbpalette & Tokens:** Vollständig konsistent. Alle Views verwenden ausschließlich Klassen (`card`, `card-elevated`, `result-card`, `inset-panel`, `badge`, `badge-warn`, `page-title`, `page-subtitle`, `section-header`, `metric-value`, `metric-label`, `caption`, `privacy-note`). Keine harten Farb-Hardcodes in Views (Ausnahme: Logo-Ring in MainWindow.axaml mit exakten Tokens #2D5A3D / #C9A227 / #1A3328 – passt exakt).
- **Komponenten:** Sehr gute Abdeckung. Buttons mit `.accent` (Harvest/Primary Action), `.secondary`, `.ghost` korrekt eingesetzt. Cards überall korrekt geschachtelt (z. B. Analyse: 6+ result-cards mit linker Akzent-Bar + Empfehlungs-Card; Planung: elevated für Multi-Plant + normale Cards).
- **Shell:** Header (`header` + Gradient + CA-Monogramm mit Ring), Sidebar-Shell, Content-Area, Status-Bar mit lokalem Privacy-Status und "100% lokal"-Badge – alles vorhanden und mit Styles verknüpft.
- **Privacy-first:** Durchgängig sichtbar (privacy-note am Ende fast jeder View, Tooltips, Badge "100% lokal", Status-Bar). Passt zur Identität.
- **Typografie & Abstände:** Hierarchie korrekt. Section-Header-Margins inline (Design-konform), UserControl-Margin="12" + Content-Padding einheitlich.

**Gesamt-Konsistenz:** Hoch (95%+). Keine Abweichungen von der botanisch-wissenschaftlichen, ruhigen, präzisen Ästhetik.

## Bewertung: "Ausgefallener" & deutlich besser als simples Amateur-Design?

**Ja – klarer Fortschritt.** Das Design wirkt jetzt premium und eigenständig (kein Template-Fluent-Grün mehr).

- **Gradients:** Reichhaltig umgesetzt – Primary-Buttons mit 3-Stop-Diagonal-Gradient (#2D5A3D → #1F4630 → #162F23), Amber-Accent-Buttons mit Highlight, Header-Gradient, sogar Secondary mit dezentem Gradient. Sieht hochwertig und "botanisch tief" aus.
- **Elevation:** BoxShadow auf allen Cards (Base: `0 3 10 0 #1A332815`, Elevated: `0 5 18 0`, Hover-Lift bis `0 6 18 0`). Result-Cards mit linker Akzent-Bar (#3D9B6E) für wissenschaftlichen "Messwert"-Look. Deutlich besser als flache Cards vorher.
- **Hovers:** Interaktiv und lebendig – `scale(1.008..1.025)` + stärkere Shadow + Farb-Shift + bei Accent sogar Amber-Glow-Simulation (`#C9A22740/60`). Pressed: Scale-down. Fühlt sich modern und hochwertig an (nicht amateurhaft).
- **Akzente:** Amber (#C9A227) als starker Kontrast zu Deep-Green für Actions/Harvest/Logo-Ring/Selected-State. Passt perfekt zur "Lab + Ernte"-Identität. Linke Akzent-Bars auf result-cards und (intendiert) Sidebar.
- **Weiteres:** CornerRadius 10-14px, saubere 8-12px Paddings, ProgressBar-Style, Badges abgerundet. Dark-Mode-Basis (Overrides für Cards/Text) + Theme-Toggle vorhanden. Gesamteindruck: Professionell, ruhig, wissenschaftlich – nicht buntes Hobby-Grow-App.

Vergleich zu vorher (aus Releases/Plan): Früher plain, harte Kanten, keine Hover-Effekte, keine Shadow-Depth, Standard-Buttons. Jetzt fühlt es sich wie ein dediziertes Botanical-Lab-Tool an.

**Einschränkung:** Nicht überall 100% "ausgefallen" realisiert (siehe Kritik).

## Konstruktive Kritik (kritisch, aber fair)

1. **Sidebar nicht fully fancy:** `ListBox.sidebar` ist da, aber `ListBoxItem.sidebar-item` + `:selected` (mit Amber linker Akzentbalken `BorderThickness="4,0,0,0"`) und PointerOver werden **nicht angewendet**. In MainWindow.axaml fehlt `ItemContainerStyle` oder Klassen-Zuweisung auf den Items. Sidebar sieht daher plain aus – der "linker Akzent bei selected" (explizit als "ausgefallener Look" kommentiert) fehlt. Das ist der größte visuelle Bruch.
2. **Dark Mode unvollständig:** 
   - Buttons/Secondary/Accent haben keine Dark-spezifischen Overrides (Gradients bleiben hellgrün/amber-lastig, können in `#0F1A15` Umgebung kontrastarm oder nicht "dark premium" wirken).
   - Header/Sidebar/TextBox-Styles nicht vollständig für `.theme-dark` angepasst (obwohl Header/Sidebar bereits dunkel sind).
   - Nur partielle Overrides (Cards, Text, Status). Bei Theme-Wechsel kann der "fancy"-Effekt leiden.
3. **Technische Feinheiten & Cleanup:**
   - Transitions nur für `RenderTransform` auf Window-Level definiert. Background-, Border- und Shadow-Änderungen bei Hover/Pressed sind abrupt (keine `Transitions` für Color/Brush). Wirkt etwas "hart".
   - Unbenutzte Styles: `Border.accent-gold` und `Border.decor-gradient` (definiert, aber nirgends in MainWindow/Views verwendet) – Datei-Clutter.
   - Minimale Inline-Styles: Ein `FontSize="12"` in EinstellungenView, MinWidth auf manchen result-cards (funktional ok, aber nicht 100% token-basiert). Content-Padding (4px) + View-Margin (12px) kann bei manchen Layouts zu ungleichmäßigen Rändern führen.
   - Logo in MainWindow.axaml: Hardcoded (gut für Monogramm), aber keine `Classes` für Wiederverwendbarkeit.
4. **Kleine Inkonsistenzen:** StackPanel-Spacing variiert (6/8/10/12) – nicht zentral tokenisiert. Einige Views haben sehr dichte Cards, andere mehr Luft (ok für Inhalt, aber nicht einheitlich).

Keine funktionalen Änderungen oder Privacy-Verstöße entdeckt. Alle Privacy-Notes, Badges und Tooltips sind korrekt und prominent.

## Vorgeschlagene kleine weitere Verbesserungen (2–3, rein visuell, keine Funktionsänderung)

1. **Sidebar-Fancy aktivieren (höchste Priorität):** In MainWindow.axaml dem ListBox eine `ItemContainerStyle` hinzufügen:
   ```xml
   <ListBox.ItemContainerStyle>
     <Style Selector="ListBoxItem" x:DataType="...">
       <Setter Property="Classes" Value="sidebar-item" />
     </Style>
   </ListBox.ItemContainerStyle>
   ```
   Oder direkt Klassen in Template. Dann leuchten Amber-Akzent + Hover sofort auf – komplettiert den "ausgefallenen" Shell-Look.

2. **Dark-Mode Buttons & Shell vervollständigen:** In App.axaml dedizierte Overrides für `.theme-dark Button`, `.theme-dark Button.secondary/accent` (dunklere Gradient-Stops, z. B. angepasste #243D32-Basis + mehr Kontrast) + für Header-TextBox und Sidebar-Selected ergänzen. Macht Theme-Wechsel wirklich "fancy" statt nur "umgefärbt".

3. **Transitions & Cleanup:**
   - Transitions auf mehr Properties ausweiten (wo möglich: z. B. `BorderBrushTransition`, `BackgroundTransition` für Buttons/Cards – falls in Avalonia verfügbar) oder Dauer auf 0.2s anpassen für weichere Hovers.
   - Unbenutzte Styles (`accent-gold`, `decor-gradient`) entfernen oder mit Kommentar "für zukünftige Akzente" versehen. Optional: Ein zentrales Spacing-Token (z. B. via Resource) für Views.

Diese 3 sind klein, lokal in AXAML, halten strikt am Rahmenplan (keine neuen Features, eigenständiges Design).

## Fazit & Sign-off-Empfehlung

Das aktuelle Design ist **deutlich ausgefallener, professioneller und identitätsstärker** als das vorherige simple Design. Es erfüllt die Vorgaben aus DESIGN_SYSTEM.md (eigenständig, botanisch-wissenschaftlich, privacy-first) sehr gut und nutzt Gradients, Elevation, Hovers und Akzente wirkungsvoll.

**Kleine Lücken** (hauptsächlich Sidebar-Application + Dark-Completeness) verhindern ein perfektes "Wow". Mit den 3 Vorschlägen würde es Sign-off-ready sein.

**Bedingter Sign-off:** Ja, für v0.2.1 (mit Hinweis auf Sidebar-Fix als Quick-Win). Nach Behebung der Kritikpunkte 1+2: Volles Go für eigenständiges Botanical-Lab-Design.

**Nächster Schritt:** Review in Composer-Plan aufnehmen, dann ggf. die 3 Mini-Verbesserungen umsetzen (rein visuell).

---
*Review erstellt gemäß Composer Rahmenplan. Keine Funktionsänderungen vorgenommen. Dateipfade: H:\CannAlyse.Client\App.axaml, H:\CannAlyse.Client\MainWindow.axaml, H:\CannAlyse.Client\Views\*.axaml, H:\CannAlyse.Client\DESIGN_SYSTEM.md, H:\CannAlyse.Client\DESIGN_REVIEW_FANCY.md*
