# Preparare il PC e la serata

## Cosa serve

- Un **PC Windows** (anche un portatile normale va benissimo: con 100 telefoni collegati l'app usa circa 250 MB di RAM).
- Un **router Wi-Fi** dedicato alla festa. Il PC può essere collegato via cavo o in Wi-Fi.
- Un **tablet** per il pass e uno per ogni postazione (Fritti, Panino salsiccia, Panino pulled pork). Vanno bene anche telefoni.
- Facoltativo: uno **schermo grande** (TV con browser o PC collegato) per il tabellone.
- Facoltativo, solo per WhatsApp: una **connessione a Internet** sul PC (vedi [whatsapp.md](whatsapp.md)).

## Una volta sola, qualche giorno prima

1. **Scarica il pacchetto:** su GitHub vai su **Actions → Pacchetto Windows → ultima esecuzione → Artifacts**
   e scarica `OrderFood-windows`. Estrai lo ZIP in una cartella del PC, es. `C:\OrderFood`.
   Non serve installare .NET.
2. **Apri il firewall:** clic destro su `apri-firewall.bat` → **Esegui come amministratore**.
3. **Indirizzo fisso del PC:** nelle impostazioni del router assegna al PC un **IP fisso** (spesso si chiama
   "prenotazione DHCP" o "IP statico"), es. `192.168.1.10`. Così il QR stampato resta valido tutte le sere.
4. **Configura** `appsettings.json` nella cartella dell'app:
   - `"PublicUrl": "http://192.168.1.10:5000"` (con l'IP del punto 3);
   - `"Pin"` dentro `"Staff"`: scegli un PIN diverso da 1234.
5. **Menu:** controlla nomi e prezzi in `menu.json` e il nome della festa in `eventName`.
6. **Prova generale:** avvia con `avvia.bat`, collega un telefono al Wi-Fi della festa, inquadra il QR da
   `/qr` e fai qualche ordine passando da postazioni e pass. Poi esegui `nuova-serata.bat` per azzerare.
7. **Stampa il QR** dalla pagina `/qr` (pulsante Stampa) e appendilo vicino alla cassa e ai tavoli,
   insieme al nome e alla password del Wi-Fi.

## Ogni sera

1. Accendi router e PC. **Disattiva lo standby** del PC (Impostazioni → Sistema → Alimentazione:
   "Sospensione: Mai") e tienilo collegato alla corrente.
2. Doppio clic su **`avvia.bat`**: si apre la pagina `/cucina`. Non chiudere la finestra nera.
3. Su ogni tablet apri `http://192.168.1.10:5000/cucina`, inserisci il PIN e scegli la postazione.
   Conviene disattivare il blocco schermo automatico dei tablet.
4. Sullo schermo grande apri `http://192.168.1.10:5000/tabellone` (a tutto schermo con F11).

## A fine serata

1. Chiudi la finestra di `avvia.bat`.
2. Esegui **`nuova-serata.bat`**: gli ordini vengono spostati in `archivio\dati-AAAAMMGG-HHMM`
   e la sera dopo la numerazione riparte da 1.

## Se qualcosa va storto

| Problema | Cosa fare |
|---|---|
| Il PC si riavvia o l'app si chiude | Rilancia `avvia.bat`: ordini e numerazione sono salvati e ripartono da dove erano. |
| I telefoni non aprono la pagina | Controlla che siano sul Wi-Fi della festa (non sui dati mobili) e che `apri-firewall.bat` sia stato eseguito. |
| Il QR porta a un indirizzo sbagliato | Controlla `PublicUrl` in `appsettings.json` e l'IP del PC (comando `ipconfig`). |
| Un piatto è finito | In `menu.json` aggiungi `"available": false` al prodotto e salva: vale subito, senza riavviare. |
| Un cliente ha chiuso la pagina | Può riaprire `http://192.168.1.10:5000/ordine/NUMERO`, oppure guardare il tabellone. |
| Una postazione ha toccato "Fatto" per sbaglio | In fondo alla pagina della postazione, tocca il numero in "Appena fatti". |
| Il pass ha toccato "Pronto" per sbaglio | Nella sezione "Pronti" tocca ↩ per rimettere l'ordine in coda. |

## Risultati della prova di carico

Eseguita con `dotnet test --filter Category=Load` e con 100 telefoni simulati in un browser vero:

- **400 ordini** arrivati a raffica (25 alla volta): tutti registrati, con numeri da 1 a 400 senza buchi né doppioni,
  in 2,5 secondi in tutto (95% degli ordini registrati in meno di 0,35 s).
- **Cucina:** 400 ordini passati da postazioni, pronto e ritirato, con 150 telefoni che controllano la coda: 9 secondi in tutto.
- **100 telefoni collegati insieme:** circa 250 MB di RAM; quando il pass tocca "Pronto" il telefono del cliente
  si aggiorna in circa 0,25 s, e anche la coda di tutti gli altri.
- Dati di una serata da 400 ordini sul disco: meno di 1 MB.
