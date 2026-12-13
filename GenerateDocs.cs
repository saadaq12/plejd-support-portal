using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

Directory.CreateDirectory("docs/05-design");
Directory.CreateDirectory("docs/board");

var files = new Dictionary<string, string>
{
    ["README.md"] = """"
# Plejd Support- & Kvalitetsportal (Case: Plejd)

Ett internt och B2B-inriktat supportsystem för Plejd AB där elinstallatörer rapporterar problem på kundinstallationer, installatörssupporten felsöker och stänger ärenden med utfall, och kvalitetsavdelningen följer upp produkt- och firmwarestatistik.

## 📑 Dokumentation (Del A – Förstå kunden)
* [01. Företaget, intressenter, personas & scope](docs/01-foretaget.md)
* [02. Kundfrågor & kravförtydliganden](docs/02-kundfragor.md)
* [03. Use Cases & diagram](docs/03-use-cases.md)
* [04. User Stories & Missbruksberättelser](docs/04-user-stories.md)
* [05. Design, skisser & prototyp](docs/05-design/design-oversikt.md)
* [06. Teknisk plan, ER-diagram, API & behörighetsmatris](docs/06-teknisk-plan.md)
* [AI-logg](docs/ai-logg.md)
* [Skärmdumpar av GitHub Project](docs/board/)

## 🔗 Externa länkar
* **GitHub Project:** `[Lägg in länk till ditt GitHub Project här]`
* **Klickbar prototyp (Figma):** `[Lägg in länk till din Figma-prototyp här]`
* **Driftsatt applikation (Del B):** `[Lägg in URL när driftsatt]`

## 📊 Mätvärden (VG-uppföljning)
1. **Andel undvikta återbesök:** `[Redovisas efter mätning i Del B]`
2. **Genomsnittlig svarstid (Ny ➔ Hanteras):** `[Redovisas efter mätning i Del B]`
"""",

    ["docs/01-foretaget.md"] = """"
# 01. Företaget, Intressenter, Personas & Scope

## Företaget med egna ord
Plejd AB är ett svenskt teknik- och produktbolag med huvudkontor och egen utveckling i Krokslätts Fabriker i Mölndal. Bolaget utvecklar smarta belysnings- och styrsystem (dimmers, reläer, termostater, trådlösa tryckknappar och gateways) som kommunicerar via ett lokalt Bluetooth Mesh-nätverk och kopplas upp mot molnet. Produkter installeras av behöriga elinstallatörer och styrs i vardagen av slutkunder via Plejd-appen.

**Källor:**
* Plejd AB – Om oss & teknisk dokumentation (plejd.com)
* Casebeskrivning och kundmöte med Alex (chef för installatörssupport) i Learnpoint

## Problemformulering (i en mening)
Installatörssupporten saknar ett strukturerat sätt att ta emot felsökningsärenden kopplade till specifika kundinstallationer, driva dem till avslut på distans och ge kvalitetsavdelningen spårbar statistik över vilka produktmodeller och firmware-versioner som orsakar fel.

## Intressenter
* **Elinstallatörer (Elektriker):** Vill snabbt kunna rapportera problem på kundinstallationer och få hjälp på distans utan att behöva åka ut på obetalda återbesök.
* **Installationsföretag:** Äger kundrelationen och vill att alla elektriker på firman ska ha insyn i företagets pågående supportärenden.
* **Installatörssupporten (Alex team):** Vill hantera ärenden i rätt turordning (äldsta först), se om slutkunden är påverkad, peka ut felande produkt och mäta hur många återbesök som sparas.
* **Kvalitetsavdelningen:** Vill upptäcka systematiska hårdvaru- eller firmwarefel tidigt genom filtrerbar statistik och kunna flagga produkter under utredning.
* **Slutkunder (Indirekt intressent):** Påverkas när belysning eller värme strular, men använder inte själva portalen.

## Personas

### Persona 1: Markus Lindqvist, 34 år – Serviceelektriker (Elektriker)
* **Bakgrund:** Jobbar på *Mölndals El & Teknik AB* med 12 anställda elektriker. Installerar Plejd i villor och lägenheter dagligen.
* **Mål:** Kunna registrera en kunds anläggning utan krångel och få snabbt svar från Plejd-supporten medan han fortfarande är på plats eller innan han bokar återbesök.
* **Frustration:** Att sitta i telefonkö och förklara om och om igen vilka puckar och firmware-versioner som sitter i väggen.

### Persona 2: Sara Holm, 29 år – Teknisk supporttekniker (Support)
* **Bakgrund:** Jobbar på Plejds installatörssupport i Mölndal.
* **Mål:** Ha en tydlig kö där äldsta öppna ärende ligger överst, snabbt se om en slutkund står utan fungerande ljus och enkelt kunna stänga ärenden med tydligt utfall.
* **Frustration:** När elektriker glömmer ange symtom eller när ingen vet vem i supportteamet som håller i ett ärende.

### Persona 3: Henrik Berg, 41 år – Kvalitetsingenjör (Kvalitet)
* **Bakgrund:** Ansvarar för produktkvalitet och firmware-utrullningar på Plejd.
* **Mål:** Kunna filtrera felrapporter per produktmodell (t.ex. `DIM-01`) och firmware-version över tid för att snabbt stoppa eller utreda buggar.
* **Frustration:** När felrapporter bara ligger som ostrukturerad fritext i mejl så att trender inte går att mäta.

## Scope (Avgränsning för v1.0)

### Vad som ÄR med (In Scope)
* Rollbaserad inloggning för `Elektriker`, `Support` och `Kvalitet`.
* Företagsbaserad dataisolering (elektriker ser endast sitt eget installationsföretags data).
* Registrering av installationer med alias (t.ex. *"Villa Ekbacken"*), systemgenererat referensnummer, byggnadstyp, yta och produkter (modell + firmware).
* Skapande av supportärenden med symtom (lista + fritext), starttid och markering för om slutkund är påverkad.
* Kommentarsflöde mellan elektriker och support (originalbeskrivning skrivskyddad).
* Supportens ärendehantering: kö (äldsta först), överlämning till kollega, statusbyten (`Ny` ➔ `Hanteras` ⇄ `Väntar på elektriker` ➔ `Avslutad`), utpekande av felande produkt och obligatoriskt utfall (`Löst på distans`, `Återbesök behövs`, `Produktbyte`).
* Kvalitetsvy med filtrering per modell/firmware/tidsperiod samt flaggning *"Under utredning"*.

### Vad som INTE är med (Out of Scope i v1.0)
* Lagring av slutkunders personuppgifter, personnummer eller gatuadresser (endast alias och referensnummer används).
* Manuella prioritetsnivåer (Låg/Medel/Hög) på ärenden (bortvalt enligt kundens önskemål).
* Automatisk stängning av inaktiva ärenden via bakgrundsjobb.
* Direkt integration mot Plejds riktiga moln-API eller hårdvara.
"""",

    ["docs/02-kundfragor.md"] = """"
# 02. Kundfrågor & Kravförtydliganden

**Kund:** Plejd AB (fiktivt case – Alex, chef för installatörssupport)  
**Syfte:** Klargöra användarroller, affärsregler, gränsfall och mätvärden innan implementation.

## Del 1: Mina egna kundfrågor & designbeslut

| Nr | Fråga | Antagande / Svar | Vad detta ändrade i min lösning |
| :--- | :--- | :--- | :--- |
| **1** | Kan en elektriker byta installationsföretag i systemet – och vad händer då med historiska ärenden? | Historiska installationer och ärenden ägs alltid av `InstallationCompany`, aldrig av individen. | Foreign Key för ägarskap läggs på `Installation.CompanyId` i stället för enbart `CreatedByUserId`. |
| **2** | Ska flera elektriker på samma installationsföretag kunna kommentera i ett pågående ärende som en kollega startade? | Ja, hela installationsföretaget samarbetar kring sina anläggningar. | Behörighetskontrollen för att posta kommentarer validerar att användarens `CompanyId` matchar ärendets `Installation.CompanyId`. |
| **3** | Vad händer om en elektriker försöker registrera en installation med ett alias som redan finns på företaget? | Alias behöver inte vara unikt; det systemgenererade referensnumret garanterar unikhet. | Ingen unik-constraint på `Alias`, men databasen genererar ett unikt `ReferenceNumber` (t.ex. `INS-2026-XXXX`). |
| **4** | Ska elektrikern kunna uppdatera en befintlig installation (t.ex. lägga till en ny puck eller ändra firmware) i efterhand? | Ja, anläggningen kan byggas ut över tid, men ändringar får inte skriva över gamla ärendens historik. | Endpoint `PUT /api/installations/{id}` tillåter tillägg av produkter och firmware-uppdatering för behörig elektriker. |
| **5** | Hur många produkter eller symtom kan som mest kopplas till en och samma installation eller ett ärende? | Rimliga systemgränser behövs för prestanda och validering (max 50 produkter per installation, minst 1 symtom per ärende). | Validering begränsar listorna i DTO:er och returnerar `400 Bad Request` vid överskridande. |
| **6** | När supporten pekar ut en felande produkt vid avslut – kan det vara fler än en produkt i samma ärende, eller alltid exakt en? | Supporten pekar ut en huvudorsakande produkt per ärende i v1.0. | `Ticket` får en nullable `DiagnosedInstalledProductId` (`1-till-1`-koppling till en produkt i installationen). |
| **7** | Ska kvalitetsavdelningen kunna se kommentarer och fritext från ärenden, eller enbart anonymiserad statistik? | Enbart aggregerad statistik per produktmodell och firmware (ingen fritext eller företagsdata). | Kvalitets-endpoints returnerar enbart grupperade DTO:er (`ModelName`, `Firmware`, `TicketCount`) utan ärendedetaljer. |
| **8** | Vad händer med öppna ärenden om en produktmodell flaggas som "Under utredning" av kvalitetsavdelningen? | Flaggan fungerar som en tydlig visuell varning för supporten, men ändrar inte status på öppna ärenden automatiskt. | `ProductModel` får en boolean `IsUnderInvestigation` som visas som en varningsbadge i supportvyn. |
| **9** | Ska det finnas en tidsgräns eller påminnelse för hur länge ett ärende får ligga i status "Väntar på elektriker" innan det stängs automatiskt? | Ingen automatisk stängning i v1.0 för att hålla flödet enkelt och förutsägbart. | Inga bakgrundsjobb byggs för autostängning; status styrs manuellt av supporten. |
| **10** | Vilket konkret mål eller mätvärde vill ni helst följa upp efter lansering (utöver andelen "Löst på distans")? | Ledtid från skapat ärende (`Ny`) till påbörjad hantering (`Hanteras`), dvs. svarstid till elektriker. | `Ticket` lagrar både `CreatedAt` och `FirstHandledAt` så att genomsnittlig svarstid kan mätas i API och README. |

## Del 2: Anteckningar från gemensamt kundmöte (svar från Alex i Learnpoint)

* **Roller & Företag:** Varje elektriker tillhör ett installationsföretag och ser endast sitt företags installationer och ärenden. Support och Kvalitet ser alla ärenden/statistik.
* **Installationer:** Skapas med valfritt alias (t.ex. *"Villa Ekbacken"*), systemgenererat referensnummer, byggnadstyp, ungefärlig yta och produkter (modell + firmware ur en lista). Inga riktiga adresser eller personnummer.
* **Ärendeskapande:** Kopplas till installationen (inte en enskild produkt). Symtom (lista + fritext), när det började och om slutkunden är påverkad. Originalbeskrivningen får inte ändras; kompletteringar sker via kommentarer.
* **Status & Avslut:** `Ny` ➔ `Hanteras` ⇄ `Väntar på elektriker` ➔ `Avslutad`. Endast support ändrar status, kan överlämna ärenden till kollega, pekar ut felande produkt och väljer utfall vid avslut: `Löst på distans` (räknas som undvikt återbesök), `Återbesök behövs` eller `Produktbyte`.
* **Återöppning:** Elektriker kan återöppna avslutat ärende inom 30 dagar vid samma fel, samt markera *"Jag behövde ändå åka ut"* inom 7 dagar om ärendet stängdes som `Löst på distans`.
* **Prioritering:** Ingen manuell prioritet i v1.0 – supporten vill se **äldsta öppna ärendet först**, samt om slutkunden är påverkad.
"""",

    ["docs/03-use-cases.md"] = """"
# 03. Use Cases & Diagram

## Use Case-diagram

```mermaid
flowchart LR
    Elektriker((Elektriker))
    Support((Installatörssupport))
    Kvalitet((Kvalitetsavdelning))

    subgraph Plejd Support- & Kvalitetsportal
        UC1[UC-1: Registrera installation]
        UC2[UC-2: Skapa supportärende]
        UC3[UC-3: Komplettera & återöppna ärende]
        UC4[UC-4: Hantera, diagnostisera & avsluta ärende]
        UC5[UC-5: Analysera produktkvalitet & flagga modell]
    end

    Elektriker --> UC1
    Elektriker --> UC2
    Elektriker --> UC3
    Support --> UC4
    Kvalitet --> UC5