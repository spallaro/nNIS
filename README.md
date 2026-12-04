# nNIS

[![NuGet version](https://img.shields.io/nuget/v/nNIS.svg)](https://www.nuget.org/packages/nNIS/)
[![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.6.2%20|%204.7.2-white)](https://learn.microsoft.com/lifecycle/products/microsoft-net-framework)
[![Target Framework](https://img.shields.io/badge/.NET-6%20|%208%20|%2010-white)](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)
[![Native AOT](https://img.shields.io/badge/.NET%20AOT-8%20|%2010-white)](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)
[![License: MIT](https://img.shields.io/badge/License-MIT-white.svg)](https://opensource.org/licenses/MIT)

> **Please note:** this project is AI-assisted.

Reads the **NIS** (Numero Identificativo Servizi) of the Italian electronic identity card (**CIE 3.0**) with a PC/SC
reader, contactless (NFC) or contact, in .NET. No PIN is needed.

## What the NIS is

The NIS is the content of the file EF.ID_Servizi (file identifier `10 01`, short file identifier `01`) of the CIE:
12 decimal digits written as ASCII. The card lets anyone read it, without the PIN or the CAN and without secure
messaging, so that services can recognize a card with a tap. It identifies the card, not the person: a new card has
a new NIS. It is not signed by itself, so reading it proves nothing about the card being genuine.

## How it is read

`CieNisReader` sends these commands, and reports every exchange through its `ApduExchanged` event:

| Step | Command | APDU |
|------|---------|------|
| 1 | SELECT of the IAS application (AID `A0 00 00 00 30 80 00 00 00 09 81 60 01`) | `00 A4 04 00 0D A0 00 00 00 30 80 00 00 00 09 81 60 01` |
| 2 | READ BINARY of EF.ID_Servizi by SFI, 12 bytes | `00 B0 81 00 0C` |
| 3 | If the card refuses step 2: SELECT of the file, then READ BINARY | `00 A4 02 04 02 10 01`, `00 B0 00 00 0C` |
| 4 | If the file is not found: SELECT of the CIE application (AID `A0 00 00 00 00 39`), then step 3 again | `00 A4 04 0C 06 A0 00 00 00 00 39` |
| 5 | The 12 bytes must be 12 ASCII digits | |

Step 4 is the path of the official CIE middleware (`IAS::SelectAID_CIE` and `IAS::ReadIdServizi` in
[cie-middleware](https://github.com/italia/cie-middleware)). Steps 3 and 4 are tried only after the status words
that mean "not here" (`6A82`, `6A86`, `6981`, `6982`, `6986`, `6A81`, `6B00`, `6D00`); any other error ends the
reading. `61 XX` is followed by GET RESPONSE, and `6C XX` sends the command again with the right Le.

## Usage

```csharp
using nNIS;

// Wait for a card on any reader (Ctrl+C or the token stop the wait).
string readerName = PcscReaders.WaitForCard(
    onStateChanged: state => Console.WriteLine(state == ReaderWaitState.NoReader
        ? "Connect a reader..."
        : "Place the CIE on the reader..."));

using var transport = new PcscTransport(readerName);
var reader = new CieNisReader(transport);
reader.ApduExchanged += (_, exchange) => Console.WriteLine(exchange); // step, command, data, SW

try
{
    Nis nis = reader.ReadNis();
    Console.WriteLine($"NIS: {nis.Value}");
}
catch (CardRemovedException)
{
    Console.WriteLine("The card was removed too early: place it again.");
}

// Before reading the next card:
PcscReaders.WaitForRemoval(readerName);
```

The exceptions all derive from `NisReaderException`:

| Exception | When |
|-----------|------|
| `NoReaderException` | The reader is not there, or the smart card service is not running. |
| `CardRemovedException` | The card left the reader (or was reset) before the reading was complete. |
| `NotACieException` | The card has neither the IAS nor the CIE application. |
| `CardCommandException` | The card answered with an error status word (`StatusWord`, `Exchange`). |
| `InvalidNisException` | EF.ID_Servizi is not 12 ASCII digits (`Content` has the bytes read). |

`CieNisReader` works on any `IApduTransport`, so it can read through another channel than PC/SC (Android NFC, for
example) by implementing `Transmit(byte[]) → byte[]`.

## The command-line tool

`nNIS.Cli` (.NET 6, 8 and 10) waits for a card, reads its NIS, waits for the card to be removed and starts again, until Ctrl+C. It logs
every APDU in hexadecimal, with SW1 SW2 and their meaning.

```
dotnet run --project nNIS.Cli -f net10.0
dotnet run --project nNIS.Cli -f net10.0 -- --once --reader cyberJack
```

| Option | |
|--------|-|
| `-r`, `--reader <text>` | Watch only the readers whose name contains `<text>` (case ignored). |
| `-1`, `--once` | Read one card and exit; the exit code says how it went. |
| `-q`, `--quiet` | Don't log the APDUs. |
| `-l`, `--list` | List the readers and exit. |

Exit codes: `0` read (or stopped, without `--once`), `-1` invalid arguments, `-2` stopped before reading, `-10` reader
error, `-11` card removed, `-20` not a CIE, `-30` error status word, `-31` invalid content.

On .NET 8 and 10 the tool can be published in Native AOT, as a single executable without the .NET runtime (Visual Studio's C++ tools
are needed on Windows, and `vswhere.exe` in the PATH):

```
dotnet publish nNIS.Cli -c Release -f net10.0 -r win-x64
```

## Building and testing

```
dotnet build
dotnet test
```

The tests run on all five targets. They use a simulated card (`nNIS.Tests/FakeCard.cs`) and check the commands sent, the fallbacks, `61 XX` and
`6C XX`, and the validation of the content. A Release build also produces the NuGet package
(`nNIS/bin/Release/nNIS.<version>.nupkg`).

## Static analysis

The repository is analyzed with a local SonarQube (project key `nNIS`), including test coverage. From PowerShell,
with an analysis token in `$token`:

```powershell
dotnet-sonarscanner begin /k:"nNIS" /n:"nNIS" /v:"0.1.0" /d:sonar.host.url="http://localhost:9000" /d:sonar.token="$token" /d:sonar.cs.opencover.reportsPaths="nNIS.Tests/TestResults/**/coverage.opencover.xml" /d:sonar.coverage.exclusions="nNIS.Cli/**"
dotnet build nNIS.sln --no-incremental
dotnet test nNIS.sln --no-build --collect:"XPlat Code Coverage" --results-directory nNIS.Tests/TestResults
dotnet-sonarscanner end /d:sonar.token="$token"
```

`nNIS.Cli` is left out of the coverage: it is a demo program, run by hand. `PcscTransport` and `PcscReaders` need a
real reader, so the tests don't reach them. Delete `nNIS.Tests/TestResults` before each analysis, so that only the
last coverage is read. From Git Bash, set `MSYS_NO_PATHCONV=1` first: otherwise arguments like `/k:` are turned into
paths.

## Targets

.NET 10, .NET 8, .NET 6, .NET Framework 4.7.2 and .NET Framework 4.6.2, the same as nMRTD and MiniBer. Native AOT
compatible on .NET 8 and 10, trimming compatible on .NET 6 and later. The only dependency is
[PCSC](https://github.com/danm-de/pcsc-sharp) (WinSCard on Windows, PC/SC-lite on Linux and macOS), the same used by
nMRTD; on .NET Framework also `System.Memory`.

## License

[MIT](LICENSE).
