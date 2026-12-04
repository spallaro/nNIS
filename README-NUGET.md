# nNIS

Reads the **NIS** (Numero Identificativo Servizi, EF.ID_Servizi) of the Italian electronic identity card
(**CIE 3.0**) with a PC/SC reader, contactless (NFC) or contact. No PIN is needed.

## Features

* Reads EF.ID_Servizi with plain ISO/IEC 7816-4 commands: SELECT of the IAS application and READ BINARY by short file
  identifier, with the fallbacks SELECT of the file and SELECT of the CIE application (the path of the official CIE
  middleware).
* Handles `61 XX` (GET RESPONSE) and `6C XX` (Le corrected).
* Checks that the content is 12 ASCII digits.
* Reports every APDU exchange (command, response, SW1 SW2) through an event, for logs.
* Waits for a reader to be connected and for a card to be placed on it or removed, and reports a card removed during
  the reading with its own exception.
* Any channel: `CieNisReader` works on an `IApduTransport`; `PcscTransport` is the PC/SC one.
* **Targets**: `.NET 10`, `.NET 8`, `.NET 6`, `.NET Framework 4.7.2` and `.NET Framework 4.6.2`.
* **AOT ready**: works in Native AOT applications on .NET 8 and 10, and supports trimming on .NET 6 and later.

## Example

```csharp
using nNIS;

string readerName = PcscReaders.WaitForCard();
using var transport = new PcscTransport(readerName);
var reader = new CieNisReader(transport);
reader.ApduExchanged += (_, exchange) => Console.WriteLine(exchange);
Console.WriteLine($"NIS: {reader.ReadNis()}");
```

## Documentation

The [README on GitHub](https://github.com/spallaro/nNIS#readme) describes the commands sent, the exceptions and the
command-line tool.

## License

MIT.
