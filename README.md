# Genesis · Echoes of Life

**Technology Demonstrator 1.2 — Microkosmos**

Begin als een zwemmende cel en kies vier mutaties. Of open direct het wezenlab. Ontwerp een landdier, bekijk zijn bewegingen en kies hoe de volgende generatie eruitziet. De wereld bevat een weide, een rivier, 45 voedselplekken en zeven andere grazers.

## Spelen

Download [Genesis 1.2 voor de browser](Releases/Genesis-1.2.zip). Pak het archief uit en open `Genesis.html` in een recente desktopbrowser met WebGL 2, WebAssembly en lokale opslag. Het bestand bevat alle middelen die het spel nodig heeft. Als je browser lokale bestanden blokkeert, voer je in de uitgepakte map `python -m http.server 3000 --bind 127.0.0.1` uit en ga je naar `http://127.0.0.1:3000/Genesis.html`.

### Microkosmos

1. Kies **Nieuw leven**, een wereldseed en een moeilijkheidsgraad. Met dezelfde seed en moeilijkheidsgraad krijg je dezelfde beginsituatie.
2. Houd **D** of **→** ingedrukt om de eerste vijf gouden sporen te eten. Zwem met WASD of de pijltjestoetsen. Shift verbruikt energie om te versnellen. In de browser kun je ook met de muis of je vinger de richting aanwijzen en vasthouden.
3. Een spore levert één biomassa op, een paarse grazer twee. De vijf rode jagers zoeken zelf prooien. Op de kaart in de browser zie je de jagers, sporen en je eigen positie. Je cel groeit bij iedere maaltijd.
4. Bij 5, 12, 21 en 32 biomassa kies je een aanpassing. Een zweepstaart verhoogt de snelheid, pantser dempt schade, een filter vergroot je bereik en fotosynthese herstelt leven en energie. Elke keuze geeft je ook een jong dat meehelpt voedsel te zoeken.
5. Na de vierde mutatie kun je een landdier meenemen naar het lab. Pantser en filters bepalen het aantal poten. De vier eigenschappen bepalen de verhoudingen en de vaakst gekozen eigenschap bepaalt de kleur. In de browser pas je het huidige ontwerp aan en kun je dit ongedaan maken. In Unity begint de afstammeling in een nieuwe labwereld met de oceaanseed. Bewaar je oude labwereld eerst handmatig als je die wilt houden.

Met **Esc** of **P** pauzeer je de oceaan. Sla handmatig op via het pauzemenu of **Ctrl+S**. **Doorgaan** opent het laatste automatische controlepunt. De oceaan bewaart je voortgang bij de start, rond mutaties en elke 20 seconden speeltijd. Bij verlies blijft je laatste controlepunt staan. **Nieuw leven** overschrijft alleen de automatische oceaanopslag.

### Wezenlab

| Besturing | Actie |
|---|---|
| WASD en Shift | Lopen en sprinten |
| Rechtermuisknop ingedrukt en slepen | Camera draaien |
| Muiswiel | Zoomen |
| Spatie in de browser, P in Unity | Pauzeren en hervatten |
| Esc | Instellingen en spelstanden |
| F3 | Bewegingsdiagnostiek |

### Eerste experiment

1. Kies zes poten en een blauwe huid. Pas de lengte van poten, staart en lichaam aan. Kies **Lopen** of **Rennen** en bekijk de stappen in **Lab**. De looptest verbruikt geen voedsel of energie. Met WASD neem je zelf de besturing over.
2. Ga naar **Afstamming**. Kies een partner en vergelijk A, B en C. Tijdens het vergelijken staat de wereld stil. In de browser kun je via de onderste knoppen beide ouders en het kind op dezelfde schaal bekijken.
3. Kies **Speel als nakomeling**. Je bestuurt meteen een volwassen dier op dezelfde plek. De wereldtijd en andere dieren blijven behouden. De speler krijgt volle energie en een nieuwe voedselteller. De stamboom bewaart de laatste twaalf kruisingen. In de browser open je de geschiedenis met het klokicoon naast het generatienummer.
4. Zoek in **Wereld** naar oranje vruchten. De eerste vrucht laat je dier groeien, daarna groeit het om de vijf vruchten tot de maximale schaal. Vruchten keren na 24 simulatieseconden terug. Een dag duurt drie simulatieminuten.

## Nieuw in 1.1

- De eigenschappen van het nageslacht komen uit de twee ouders. De speler erft het aantal poten van één ouder. Bij elke verhouding varieert de bijdrage van elke ouder tussen 20 en 80 procent. Per kind verandert één verhouding nog eens 3 tot 8 procentpunten binnen de grenzen van de editor.
- De kleur heeft twee allelen. De voorste kleur in het palet domineert. Een verborgen kleur kan een generatie later zichtbaar worden. De eerste dieren hebben twee gelijke kleurallelen. Een handmatige kleurwijziging overschrijft beide zolang de kleur afwijkt van de geërfde kleur.
- De animatie bewaart geplante voeten tijdens kleine groeistappen en stuurt zwaaiende voeten om andere voeten heen. **Lab** toont de paslengte en de hoogte van elke voet. De browser kan met de stapknop de wereld precies 1/60 seconde vooruitzetten.
- Spelstanden hebben versie 2. Versie 1 wordt bij inlezen opgewaardeerd naar generatie 0. De browser kan JSON exporteren en bij import een hele wereld of alleen lichaamsbouw en kleur overnemen. Alleen de hele wereld draagt de afstammingsgeschiedenis over.

## Spelstanden

De oceaan en het lab hebben elk een aparte handmatige en automatische opslag. In het lab wordt de automatische spelstand geladen zodra je het lab opent. Automatisch opslaan gebeurt elke 45 seconden tijdens het spelen en bij normaal afsluiten.

De browser gebruikt lokale opslag per browserprofiel en herkomst. Gebruik voor het lab **Instellingen → Exporteren** voordat je van apparaat, bestandslocatie of poort wisselt. De oceaan heeft alleen lokale spelstanden. Import in het lab accepteert een geldig Genesis-JSON-bestand tot 1 MB. Unity gebruikt `Application.persistentDataPath`, controleert de tijdelijke JSON vóór vervanging en houdt reservekopieën bij.

## Ontwikkelen

De oceaan gebruikt een XY-speelvlak. In `Primordial` verzorgt `Pond.cs` de wereldgeneratie, mutaties en validatie van spelstanden, `Swimming.cs` de simulatie en `CellMesh.cs` de geanimeerde lichamen. De browser en Unity gebruiken dezelfde C#-code en eigen renderers.

De gedeelde C#-code in `Assets/Scripts` bevat de simulatie, de genetica, de wereldgeneratie, de lichaamsgeometrie en de animatie. `Core` gebruikt Y omhoog en Z vooruit. `Animation/Rig.cs` berekent per dier de stapfasen, tweedelige IK, ademhaling, blik en staart. `CreatureEditor/BioMesh.cs` bouwt de oppervlakken uit de pose. `Genetics/Inheritance.cs` houdt de toevalsreeks voor overerving gescheiden van die voor handmatige mutaties. Voorvertoningen gebruiken een apart skelet. De tijdelijke pose wordt na laden opnieuw berekend.

### Browser en tests

Getest ontwikkelpad met .NET SDK 8.0.410, Node 24 en npm 11. De eerste installatie gebruikt NuGet en npm. Gebruik de projectmap als werkmap.

```sh
dotnet run --project Tests -c Release
cd Web
npm ci
npm run build
npm test
```

`npm run dev` start een ontwikkelserver. Herstart die na C#-wijzigingen. De webversie gebruikt .NET WebAssembly en Three.js en heeft een eigen interface en renderer. De build produceert `Web/dist` en één draagbaar bestand in `Builds/Genesis.html`. De bundelaar verwacht het .NET 8-bootformaat. Licenties voor de runtime, Three.js, Lucide en de lettertypen zijn opgenomen in het HTML-bestand.

De browsertest gebruikt Chromium op `/usr/bin/chromium`. Stel `CHROMIUM` in voor een ander pad. Playwright biedt alleen het HTML-bestand aan en weigert verdere netwerkverzoeken. De cloudbrowser blokkeert rechtstreeks openen via het lokale bestandssysteem.

### Unity-project en Windows

Open de projectmap in een geactiveerde Unity 6000.7.1f1-editor met Windows Build Support. Laat URP 17.7.0 importeren. **Genesis → Prepare project** maakt de scène en rendererassets aan. Open `Assets/Scenes/Genesis.unity` en druk op Play. Gebruik de standaard Input Manager of Both. De editoropdracht **Genesis → Build Windows x64** maakt `Builds/Windows/Genesis.exe`. De uitvoermap moet bij elkaar blijven. Voor een batchbuild vanuit de projectmap kan het volgende commando worden gebruikt met het editorpad in `UNITY`.

```sh
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget Win64 -executeMethod Genesis.Build.Windows -logFile -
```

## Grenzen en verificatie

De acht .NET-testgroepen behandelen beweging, simulatie, genetica, geometrie, terrein, opslag, de oceaancampagne op alle moeilijkheidsgraden en de animatie van de cellen. De Unity-runtimecode is apart gecompileerd tegen UnityEngine-referenties 2021.3.33. **Unity 6.7-import, editorcode, shaders, JsonUtility, Windows-speler en Unity Profiler zijn nog niet gecontroleerd.** De vereiste Unity-editor ontbreekt in de cloudomgeving. Het doel van 60 fps is nog niet op de doelhardware gemeten.

Dit laboratorium ondersteunt één familie van landdieren met twee tot acht poten. Snelle bochten en extreme verhoudingen kunnen nog overlap veroorzaken. Bomen en stenen zijn decoratief. De speler kiest een volwassen opvolger. Dracht, opgroeiende jongen en autonome voortplanting van de grazers zijn nog niet gesimuleerd. De microscopische fase is een korte speelbare proef. De overgang naar land gaat via het lab. De volgende tijdperken zijn nog niet uitgewerkt.
