# Plejd Support- & Kvalitetsportal (Case: Plejd)

Ett B2B-inriktat supportsystem för Plejd AB byggt i **.NET 9 Web API**, **Entity Framework Core (SQLite)** och ett responsivt webbgränssnitt. Elinstallatörer rapporterar problem på kundinstallationer, installatörssupporten felsöker och avslutar ärenden med utfall, och kvalitetsavdelningen följer upp produkt- och firmwarestatistik samt granskar bakomliggande ärenden i läsläge.

## Externa länkar
* **Driftsatt applikation (Del B):** https://plejd-support-portal.onrender.com *(byt ut om din Render-URL fick ett suffix)*
* **GitHub Project:** [Klistra in din länk till GitHub Project här]
* **Klickbar prototyp (Figma):** [Klistra in din Figma-länk här]

---

## Testkonton per roll (Lösenord för samtliga: `Test1234!`)

Applikationen seedar automatiskt följande testkonton, företag och exempelärenden vid uppstart:

| Roll | Namn | E-postadress | Lösenord | Företag / Behörighet |
| :--- | :--- | :--- | :--- | :--- |
| **Elektriker** | Markus Lindqvist | `elektriker@molndalsel.se` | `Test1234!` | Mölndals El & Teknik AB (Företag A) |
| **Elektriker (Kollega)** | Johan Ekström | `johan@molndalsel.se` | `Test1234!` | Mölndals El & Teknik AB (Delar Företag A:s ärenden) |
| **Elektriker (Annat bolag)** | Anna Bergström | `elektriker@vastkustel.se` | `Test1234!` | Västkustens Elinstallationer AB (Företag B – isolerad data) |
| **Installatörssupport** | Sara Holm | `support@plejd.se` | `Test1234!` | Plejd Support (Ser alla ärenden, äldsta först, stänger med utfall) |
| **Kvalitet** | Henrik Berg | `kvalitet@plejd.se` | `Test1234!` | Plejd Kvalitet (Statistik, läsrätt på ärenden, flaggar modeller) |

> **Säkerhet & VG-funktioner:** Konton låses automatiskt i 15 minuter efter 5 misslyckade inloggningsförsök (`HTTP 423 Locked`). Rollspecifik åtkomstkontroll och IDOR-skydd (`403 Forbidden`) kan testas direkt via säkerhetspanelen längst ner i gränssnittet.

---

## Hur man kör applikationen lokalt

### Förutsättningar
* [.NET 9 SDK](https://dotnet.microsoft.com/download) (eller Docker)

### Kör med .NET CLI
```bash
git clone [https://github.com/saadaq12/plejd-support-portal.git](https://github.com/saadaq12/plejd-support-portal.git)
cd plejd-support-portal/PlejdSupportPortal
dotnet run