# Verder met de Flutter-app

Eenmalige overdracht van 27 december 2026, om op een ander apparaat verder te gaan.
Verwijder dit bestand zodra de draad is opgepikt.

**Zo start je:** vraag aan Claude "Lees `docs/verder-met-flutter.md` en ga verder waar we gebleven zijn."

## Hoe we werken
- `CLAUDE.md` geldt: Claude is coach, de student schrijft de code zelf.
- De student schrijft voor het eerst zelf Dart (kent C# en React). Dus: kleine stappen, exact zeggen
  welk bestand en wat erin moet, nieuwe syntax uitleggen en vergelijken met C#.
- Per stap: uitleg → student schrijft → "klaar" → Claude leest de code na en draait
  `dart analyze lib test` en `flutter test` in `apps/mobile`.
- Eindig met een denkvraag.

## Wat er staat (`apps/mobile`)
| Onderdeel | Bestand |
|---|---|
| Kleuren en tekststijlen uit Figma | `lib/core/theme/` |
| `AppButton`, `LabeledDivider`, `CodeBoxes` | `lib/core/widgets/` |
| Welkomscherm (M-Welcome) | `lib/features/welcome/welcome_screen.dart` |
| Kampcode invullen: 8 vakjes, tikken om te wijzigen | `lib/features/invite/invite_code_screen.dart` |
| Kamp ophalen via de gateway | `lib/features/invite/invite_api.dart`, `invite_preview.dart` |
| "Je bent uitgenodigd" (kaart met kamp) | `lib/features/invite/invite_confirm_screen.dart` |
| 3 widgettests, groen | `test/widget_test.dart` |

De flow welkom → code → kamp bekijken werkt op een echte gsm tegen de lokale backend.

Backend (Camp-service): `GET /api/join/{code}` werkt nu zonder login (`ExecuteAnonymous`);
`POST` vraagt nog altijd een token. De Postman-collectie voor Camp staat in de map `postman` van de service.

## Beslissingen
- **Kampcode:** eerst het kamp tonen zonder login, pas inloggen om in te schrijven.
- Het Figma-scherm met uitnodiger en rol hoort bij de *persoonlijke* uitnodiging (token in een link),
  niet bij een kampcode. Daarom staan die twee niet op ons scherm.
- Knoppen zijn 48 hoog in plaats van 42 (Figma): makkelijker te raken.
- Material komt uit `package:material_ui/material_ui.dart`; `package:flutter/material.dart` is verouderd.
  Let op: de snippets `stless`/`stful` zetten soms nog de oude import.

## Hier verdergaan
1. **Bug in `lib/core/utils/format_period.dart`:** bij twee maanden in hetzelfde jaar staat er een dubbele spatie
   (`28 juni  - 3 juli 2026`). Eerst `test/format_period_test.dart` schrijven en rood zien, dan herstellen.
   - 5 tot 12 juli 2026 → `5 – 12 juli 2026` (lang streepje `–`, zoals in Figma)
   - 28 juni tot 3 juli 2026 → `28 juni – 3 juli 2026`
   - 28 december 2026 tot 3 januari 2027 → `28 december 2026 – 3 januari 2027`
2. **Kleine correcties:**
   - icoonvakje in `invite_confirm_screen.dart`: radius 16 in plaats van 22
   - overbodige import op regel 1 van `code_boxes.dart`
   - `<summary>` van `JoinController` en `api/camp-service.openapi.yaml` (`GET /api/join/{code}`):
     bekijken kan nu zonder login; commentaar boven `ExecuteAnonymous`
3. **Volgende grote stap: inloggen** met `flutter_appauth` (authorization code + PKCE):
   - eerst "Inloggen" op het welkomscherm, daarna "Doorgaan met inschrijven" (de kampcode onthouden)
   - client `kampconnect-app` bestaat al, redirect `be.kampconnect.app:/callback`; vraag ook `offline_access`
   - refresh token in `flutter_secure_storage`
   - eerst uitzoeken: lokaal of via staging testen? De lokale Identity gebruikt een ontwikkelcertificaat
     dat een gsm niet vertrouwt. Staging heeft de nieuwe anonieme `GET` pas na een deploy.
4. **Later:** QR-code scannen, inschrijven (`POST /api/join/{code}`), organisatie kiezen, kampen en chat.

## Nog te beslissen
- De locatie van het kamp is zichtbaar voor iedereen met een code. Verbergen tot na het inloggen?
- De naam van de organisatie toevoegen aan `InvitePreviewDto`?
- Eén tenant per token voor ouders met meerdere organisaties (zie `CLAUDE.md`). Voorstel voor versie 1:
  inloggen zonder tenant, laten kiezen en opnieuw `/oauth2/authorize` met `tenant_id`.

## Nieuw apparaat klaarzetten
- Flutter 3.50.4 of nieuwer, dan `flutter pub get` in `apps/mobile` en `flutter doctor`.
- User secrets en lokale databases zitten **niet** in git: opnieuw instellen met `dotnet user-secrets`.
- Backend lokaal starten; de app gebruikt de gateway op `http://localhost:5246`
  (aanpasbaar met `--dart-define=API_URL=...`).
- Echte gsm via USB, na elke keer aansluiten: `adb reverse tcp:5246 tcp:5246`
  (`adb` staat in `platform-tools` van de Android SDK).
- Voor een geldige kampcode: maak in het dashboard een kamp, **publiceer** het en genereer een code.
- Figma: verbind de Figma-koppeling in Claude (`/mcp`). Bestand `S8UVVRrQnRmdc3ZgJs0Yba`;
  M-Welcome `1199:2017`, M-Invite-Code `1199:2057`, M-Invite-Confirm `401:556`, M-Signing-In `1202:2514`.
