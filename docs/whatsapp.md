# Attivare l'avviso WhatsApp "ordine pronto"

Quando il pass tocca **Pronto**, l'app manda al cliente (se ha lasciato il numero) un messaggio WhatsApp
tramite la **WhatsApp Cloud API** di Meta. Il campo telefono è facoltativo: chi non lo inserisce
vede comunque lo stato sul telefono e il numero sul tabellone.

> **Serve Internet sul PC della festa.** I clienti possono restare sulla rete Wi-Fi locale,
> ma il PC deve poter raggiungere `graph.facebook.com` (es. con una chiavetta 4G o un hotspot).

## Costi (dicembre 2026)

Meta fa pagare ogni messaggio. In Italia un messaggio di tipo *utility* costa circa **0,03 USD**
(listino in vigore dal 1° luglio 2026). Dal 1° ottobre 2026 sono a pagamento anche i messaggi
inviati entro 24 ore da un messaggio del cliente. Con 400 ordini, se tutti lasciano il numero,
sono circa **12 USD a serata**. Verifica le tariffe aggiornate su
<https://developers.facebook.com/docs/whatsapp/pricing>.

## 1. Account Meta

1. Crea (o usa) un **portafoglio business** su <https://business.facebook.com>.
2. Su <https://developers.facebook.com> crea un'app di tipo **Business** e aggiungi il prodotto **WhatsApp**.
3. In **WhatsApp → API Setup** Meta fornisce un **numero di prova** gratuito, che può scrivere fino a
   5 numeri che verifichi tu. È perfetto per le prime prove.

## 2. Numero vero

1. Sempre in **API Setup**, aggiungi il numero della festa. Deve essere un numero **non** già usato
   sull'app WhatsApp normale (oppure va prima cancellato da lì).
2. Verificalo con il codice via SMS o chiamata e imposta il **nome visualizzato** (es. "Festa di Paese"),
   che Meta deve approvare.
3. Aggiungi un **metodo di pagamento** nel WhatsApp Manager.
4. Annota il **Phone number ID** (non è il numero di telefono: è un codice numerico mostrato in API Setup).

## 3. Modello del messaggio

In **WhatsApp Manager → Modelli di messaggio → Crea modello**:

| Campo | Valore |
|---|---|
| Categoria | **Utility** |
| Nome | `ordine_pronto` |
| Lingua | Italiano (`it`) |
| Tipo di variabili | **Numero** (`{{1}}`, `{{2}}`) |
| Corpo | `Ciao {{1}}, il tuo ordine n. {{2}} è pronto! Vieni a ritirarlo al bancone.` |
| Esempi | `{{1}}` = `Mario`, `{{2}}` = `42` |

L'ordine delle variabili conta: **{{1}} è il nome, {{2}} il numero dell'ordine**.
L'approvazione di solito arriva in pochi minuti, ma può richiedere fino a un giorno.

## 4. Token di accesso permanente

Il token temporaneo di API Setup scade dopo 24 ore. Per la festa serve un token permanente:

1. **Impostazioni business → Utenti → Utenti di sistema → Aggiungi** (ruolo amministratore).
2. **Assegna risorse**: la tua app e il tuo account WhatsApp, con controllo completo.
3. **Genera token**, scegli l'app, scadenza **Mai**, permessi `whatsapp_business_messaging`
   e `whatsapp_business_management`.
4. Copia il token e **non metterlo su GitHub**.

## 5. Configurare l'app

In `src/FestaOrdini.Web/appsettings.json`:

```json
"WhatsApp": {
  "Enabled": true,
  "DryRun": false,
  "PhoneNumberId": "il-tuo-phone-number-id",
  "TemplateName": "ordine_pronto",
  "LanguageCode": "it"
}
```

Il token va in una **variabile d'ambiente**, non nel file. Su Windows (PowerShell), prima di `dotnet run`:

```powershell
$env:WhatsApp__AccessToken = "IL_TUO_TOKEN"
dotnet run
```

Per salvarlo in modo permanente sul PC: `setx WhatsApp__AccessToken "IL_TUO_TOKEN"` e riapri il terminale.

## Provare senza Meta

Con `"Enabled": true` e `"DryRun": true` il campo telefono compare e, quando un ordine è pronto,
nel terminale appare la riga `[WhatsApp prova] a 39333...: ordine N pronto per ...` senza inviare nulla.

## Se un messaggio non arriva

Gli errori compaiono nel terminale con la risposta di Meta. I più comuni:

- **132001 / modello non trovato**: nome o lingua del modello diversi da quelli in `appsettings.json`, o modello non ancora approvato.
- **131030 / destinatario non consentito**: con il numero di prova puoi scrivere solo ai 5 numeri verificati.
- **190 / token non valido**: token scaduto o copiato male.

Gli errori di rete vengono ritentati 3 volte; gli errori di configurazione no.
