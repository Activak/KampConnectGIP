---
name: gip-logboek
description: "Logboek-entries schrijven voor mijn GIP-logboek op Smartschool, in mijn eigen stijl, en ze bijhouden in docs/logboek/ in de repo. Gebruik dit als ik vraag om iets te loggen, een logboek-entry te schrijven, of mijn commits/wijzigingen van vandaag (of een periode) samen te vatten voor het logboek."
---

# GIP-logboek (Smartschool)

Mijn logboek staat op Smartschool in het GIP-vak (26-27 GIP 6ICW) onder **Logboek**.
Ik maak daar zelf een nieuwe entry aan en plak de tekst erin. Smartschool zet er automatisch
"Auteur: Van Nuffel Xander" en "Aangemaakt op: <datum tijd>" bij, dus dat schrijf je NIET.
Bestanden upload ik zelf in de juiste map onder "02. Eigen werk" (zie onderaan).

## Werkwijze
1. Verzamel wat er gedaan is:
   - Commits: `git log --since="<datum> 00:00" --until="<datum> 23:59" --format="%h %ad %s" --date=format:%H:%M --stat`
   - Nog niet gecommit: `git status` en `git diff --stat`, plus nieuwe (untracked) bestanden.
   - Lees de diffs zelf om te begrijpen WAT er functioneel veranderd is. Niet gokken op basis van bestandsnamen.
2. Groepeer per onderwerp (bv. backend-service, mobiele app, GIP-bundel). Eén entry per onderwerp
   of per werkdag. Werk dat bij elkaar hoort mag samen in één entry.
3. Vraag wat je niet weet, verzin het nooit:
   - **Aantal uren** (de tijden van de commits mogen helpen om te schatten, maar ik beslis).
   - **Versienummer van de zip/het bestand** dat ik upload (bv. welke `KampConnect.Backend.Vx.zip` de volgende is).
   Zet anders een duidelijke placeholder: `+/- ?u` en `V?`.
   Stel het volgende versienummer voor door in `docs/logboek/` het hoogste nummer van dat bestand
   te zoeken (bv. `grep -ho "KampConnect.Backend.V[0-9]*" docs/logboek/*.md | sort -V | tail -1`) en er 1 bij te tellen.
4. Schrijf de entry in de repo (zie "Kopie in de repo") én geef ze in je antwoord als platte tekst
   die ik zo in Smartschool kan plakken. Geen markdown-opsommingen in de tekst zelf.
5. Commit niet zelf. Stel enkel een commitboodschap voor, bv. `docs(logboek): 29/12`.

## Kopie in de repo
Smartschool is het officiële logboek; `docs/logboek/` is een kopie die mee in git zit.
- Eén bestand per maand: `docs/logboek/JJJJ-MM.md`, met als eerste regel `# Logboek – <maand> <jaar>`
  (bv. `# Logboek – december 2026`). Bestaat het bestand nog niet, maak het aan.
- Elke entry is een `##`-kop met de titel en daarna de tekst:
  `## <Onderwerp> (<datum> +/- <uren>u)`. In de repo staat de titel dus als kop, niet als `**vet**`.
- Nieuwe entries komen **onderaan** (oudste bovenaan, zoals op Smartschool). Het bestand volgt de
  maand van de **werkdatum** in de titel, niet de datum waarop ik log.
- Placeholders (`?u`, `V?`) vervang je zodra ik de uren of het versienummer geef.
- Bestaande entries zijn een letterlijke kopie van Smartschool: verbeter er geen taalfouten in
  tenzij ik het vraag, want dan klopt de kopie niet meer.
- De repo is publiek: zet er geen enquêteresultaten, namen van mensen uit andere organisaties,
  geheimen of andere persoonsgegevens in. Vind je zoiets in een entry, meld het eerst.

## Vorm van een entry
**Titel** (vet) gevolgd door, niet vet, de datum en de uren tussen haakjes:

```
**<Onderwerp>** (<datum> +/- <uren>u)

<tekst>
```

- Datum als `DD/MM` (bv. `29/12`, `1/10`). Over meerdere dagen: `25/09 - 29/09`.
- Uren met `+/-` en een komma als decimaalteken: `+/- 2u`, `+/- 1,5u`, `+/- 12u`.
- Titel: kort en concreet, wat het onderwerp is. Meerdere onderwerpen met `&` of `+`.
  Voorbeelden: "Tenant service (/current endpoint)", "Dashboard layout & logout",
  "Setup .NET Solution & Migratie van identity service naar KampConnect".

## Schrijfstijl van de tekst
- Ik-vorm, Nederlands, lopende tekst in 1 tot 3 alinea's. Geen opsommingstekens.
- Begin vaak met "Vandaag heb ik ...", "Afgelopen tijd/week ben ik bezig geweest met ...",
  of "Verder gewerkt aan ...". Verbind met "Daarnaast", "Ook heb ik", "Verder", "Tot slot".
- Beschrijf **wat** ik gemaakt heb en **wat het nu doet** (functioneel), met een korte **waarom**
  als er een keuze achter zit (bv. "want bellen werkt niet zonder relay op strenge netwerken").
- Noem gevonden problemen of gaten en hoe ik ze oploste ("Daarbij een gat gevonden bij ...").
- Concreet, met tellingen of onderdelen waar dat kan ("8/11 van de services is nu uitgewerkt",
  "deeltje 5.3.3 toegevoegd").
- Technische termen mogen (JWT, endpoint, migratie, OAuth), maar geen lijsten van klassen- of
  bestandsnamen. Hooguit één of twee namen als het echt verduidelijkt.
- Toon: zakelijk maar persoonlijk, niet overdreven formeel. Geen marketingtaal.
- Lengte: kort werk (0,5–2u) = 1–3 zinnen; een grote dag = één tot drie alinea's.

## Afsluitende zin: waar het te vinden is
Elke entry eindigt met waar het resultaat staat, als pad met `->` en elk deel tussen dubbele
aanhalingstekens:

```
De nieuwe versie van de backend is te vinden onder "02. Eigen werk" -> "04. Code" -> "01. Backend" -> "KampConnect.Backend.V4.zip".
```

Bij meerdere uploads: noem ze allemaal in dezelfde zin ("... en de nieuwe versie van de backend op ...").
Is er niets geüpload (bv. enkel onderzoek), laat de zin dan weg.

## Structuur van mijn map op Smartschool
```
01. Dossier
02. Eigen werk
    01. Diagrammen
    03. GIP Bundel            -> GIP_XANDER_VAN_NUFFEL_2026_27_V<n>.pdf
    04. Code
        01. Backend           -> KampConnect.Backend.V<n>.zip
        02. Frontend
            01. Dashboard     -> KampConnect.Frontend.Dashboard.V<n>.zip
            02. Landing page
            03. Mobile
03. Probleemstelling
04. Requirements
05. Presentaties              -> bv. "01. Oktober" -> GIP_XVN_PRESENTATIE_19_OKTOBER_V<n>
06. Zelfevaluatie             -> GIP_XANDER_VAN_NUFFEL_ZELFREFLECTIE_<n>.xlsx
07. Verzamelde informatie
08. Planning
09. Evaluatie Rubrics
Logboek
Beoordelingen
```
- Welk deel van de repo waar hoort: `backend/` -> "01. Backend", de organisatie-webapp ->
  "01. Dashboard", de publieke site -> "02. Landing page", `apps/mobile/` -> "03. Mobile".
  API-documentatie (`api/`) hoort bij de backend, tenzij ik iets anders zeg.
- Voor de Landing page en Mobile ken ik nog geen vaste bestandsnaam. Vraag het, of stel voor:
  `KampConnect.Frontend.LandingPage.V<n>.zip` en `KampConnect.Frontend.Mobile.V<n>.zip`.

## Voorbeeld (echte entry uit mijn logboek)
```
**Dashboard layout & logout** (21/10 +/- 4u)

Vandaag heb ik verder gewerkt aan het dashboard voor organisaties. De layout van het dashboard is opgezet, zodat er nu een vaste structuur is waarin de verschillende onderdelen later geplaatst kunnen worden. Daarnaast werkt het uitloggen nu ook: de JWT wordt verwijderd en je wordt teruggestuurd naar het inlogscherm. In de identity service heb ik ook een paar kleine aanpassingen gedaan. De nieuwe versie van de frontend is te vinden op "02. Eigen werk" -> "04. Code" -> "02. Frontend" -> "01. Dashboard" -> "KampConnect.Frontend.Dashboard.V2.zip" en de nieuwe versie van de backend op "02. Eigen werk" -> "04. Code" -> "01. Backend" -> "KampConnect.Backend.V3.zip".
```
