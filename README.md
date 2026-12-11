# OrderFood: ordini per la festa di paese

Webapp per gestire gli ordini di cibo a una festa di paese. I clienti inquadrano un QR code,
scelgono dal menu e inviano l'ordine. La cucina lo riceve con un numero progressivo e il cliente
vede in tempo reale quanti ordini ha davanti e quando il suo è pronto.

Backend con [Microsoft Orleans](https://learn.microsoft.com/dotnet/orleans/), frontend con Blazor (Interactive Server).
Tutto gira in un unico programma su un PC collegato alla rete Wi-Fi della festa.

## Usarla alla festa

Segui **[docs/giorno-della-festa.md](docs/giorno-della-festa.md)**: pacchetto Windows già pronto (senza installare .NET),
script di avvio, firewall e nuova serata, e una checklist per la serata.

## Provarla senza installare nulla (GitHub Codespaces)

1. Sulla pagina del repository: **Code** → scheda **Codespaces** → **Create codespace on main**.
2. Attendi qualche minuto: l'app si compila e si avvia da sola, e si apre una scheda del browser.
   Se non si apre, vai nella scheda **Ports** in basso e clicca sull'icona del globo accanto alla porta 5000.
3. Per aprirla anche dal telefono: nella scheda **Ports**, clic destro sulla porta 5000 →
   **Port visibility** → **Public**. Poi apri `/qr` e inquadra il codice.
4. Quando hai finito, ferma il Codespace (menu **Codespaces** in basso a sinistra → **Stop current codespace**)
   per non consumare le ore gratuite.

## Requisiti

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Avvio

```bash
cd src/FestaOrdini.Web
dotnet run
```

L'app ascolta su `http://<ip-del-pc>:5000` su tutte le interfacce di rete.
Se il firewall di Windows chiede il permesso, consenti l'accesso alla rete privata.

| Pagina | Per chi | Indirizzo |
|---|---|---|
| Menu e ordine | Clienti | `/` |
| Stato dell'ordine | Clienti | `/ordine/{numero}` |
| Menu dello staff | Staff, chiede il PIN | `/cucina` |
| Pass (ordini completi) | Staff, chiede il PIN | `/pass` |
| Postazione della cucina | Staff, chiede il PIN | `/postazione/{id}` (es. `/postazione/fritti`) |
| Tabellone per lo schermo grande | Pubblico | `/tabellone` |
| QR code da stampare | Staff, chiede il PIN | `/qr` |

### Come lavora la cucina

1. Ogni postazione (definita in `menu.json` alla voce `stations`) vede solo i propri piatti, ordine per ordine,
   con in alto il **totale da preparare in serie** (es. "5 × Panino con la salsiccia · con cipolle").
2. Quando ha preparato i piatti di un ordine, la postazione tocca **Fatto**. Un errore si annulla
   dalla lista "Appena fatti".
3. Al **pass** ogni ordine mostra lo stato delle postazioni; quando sono tutte fatte l'ordine diventa verde.
   Si compone il vassoio e si tocca **Pronto**: il cliente lo vede sul telefono e il numero compare sul tabellone.
4. Alla consegna si tocca **Ritirato**. Un "Pronto" per sbaglio si annulla con ↩.

## Configurazione (`src/FestaOrdini.Web/appsettings.json`)

| Voce | Significato |
|---|---|
| `Urls` | Indirizzo e porta su cui ascolta l'app (predefinito `http://0.0.0.0:5000`). |
| `PublicUrl` | Indirizzo da mettere nel QR, es. `http://192.168.1.10:5000`. Se vuoto viene ricavato dall'IP del PC. |
| `Menu:Path` | File del menu (predefinito `menu.json`). |
| `Data:Path` | Cartella dove vengono salvati ordini e numerazione (predefinito `dati`). |
| `Staff:Pin` | PIN per le pagine dello staff. **Cambialo prima della festa.** |
| `WhatsApp:*` | Avviso WhatsApp "ordine pronto", spento di default. Vedi [docs/whatsapp.md](docs/whatsapp.md). |

## Menu

Il menu è in `src/FestaOrdini.Web/menu.json`. Ogni prodotto ha un `id`, un nome, un prezzo e la
`station` (postazione della cucina) a cui arriva. Con `"available": false` un prodotto risulta esaurito.
Le modifiche al file valgono subito, senza riavviare.

Un prodotto può avere delle `options` (personalizzazioni):

```json
"options": [
  { "id": "cipolle", "name": "cipolle" },                    // aggiunta: "con cipolle"
  { "id": "coleslaw", "name": "coleslaw", "default": true },  // già compreso: "senza coleslaw" se tolto
  { "id": "bacon", "name": "bacon", "price": 1.00 }           // aggiunta a pagamento
]
```

Il cliente le sceglie con degli interruttori e la cucina le vede scritte sotto il piatto.

## Dati e nuova serata

Ordini e numerazione sono salvati come file JSON nella cartella `dati`, così sopravvivono a un riavvio del PC.
Per ripartire da zero (es. nuova serata) ferma l'app e cancella la cartella `dati`.

## Struttura

- `src/FestaOrdini.Grains`: grain Orleans (numerazione, ordine, coda della cucina).
- `src/FestaOrdini.Web`: app Blazor che ospita anche il silo Orleans.
- `tests/FestaOrdini.Tests`: test dei grain con `Orleans.TestingHost`.

```bash
dotnet test                            # tutti i test
dotnet test --filter Category!=Load    # senza la prova di carico da 400 ordini
```
