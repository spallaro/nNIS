# Changelog for nNIS

## 0.1.2

### Added

- The package has an icon.

## 0.1.1

### Changed

- Under the CIE application, EF.ID_Servizi is read by short file identifier first, as under the IAS application,
  and selected by file identifier only if the card refuses that. On a CIE without the IAS application the reading
  takes three commands instead of five.

## 0.1.0

First version.

### Added

- `CieNisReader` reads EF.ID_Servizi of a CIE 3.0 without the PIN: SELECT of the IAS application, READ BINARY by
  short file identifier, and the fallbacks SELECT of the file by identifier and SELECT of the CIE application (the
  path of the official CIE middleware). It handles `61 XX` (GET RESPONSE) and `6C XX` (Le corrected) and reports
  every exchange through the `ApduExchanged` event.
- `Nis` checks that the content is 12 ASCII digits.
- `PcscTransport` connects to a card through PC/SC (the `PCSC` package); `PcscReaders` lists the
  readers and waits for a card to be placed on a reader or removed from it, and for a reader to be connected.
- `IApduTransport`, to read through another channel.
- Targets: .NET 10, .NET 8, .NET 6, .NET Framework 4.7.2 and 4.6.2; Native AOT compatible on .NET 8
  and 10.
- The command-line tool `nNIS.Cli` (.NET 6, 8 and 10, not in the package): reads every card placed on the reader, or one with `--once`,
  and logs the APDUs in hexadecimal.
