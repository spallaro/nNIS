/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

using nNIS;
using nNIS.Cli;

const string Usage = """
    nNIS.Cli - reads the NIS (EF.ID_Servizi) of an Italian electronic identity card (CIE 3.0).

    Usage: nNIS.Cli [options]

    Waits for a card on a PC/SC reader, reads its NIS, waits for the card to be removed, and starts
    again, until Ctrl+C.

    Options:
      -r, --reader <text>  Watch only the readers whose name contains <text> (case ignored).
      -1, --once           Read one card and exit; the exit code says how it went.
      -q, --quiet          Don't log the APDUs.
      -l, --list           List the readers and exit.
      -h, --help           Show this help.
    """;

string? readerText = null;
bool once = false, quiet = false, list = false;
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "-r" or "--reader" when i + 1 < args.Length:
            readerText = args[++i];
            break;
        case "-1" or "--once":
            once = true;
            break;
        case "-q" or "--quiet":
            quiet = true;
            break;
        case "-l" or "--list":
            list = true;
            break;
        case "-h" or "--help" or "/?":
            Console.WriteLine(Usage);
            return ExitCodes.Success;
        default:
            await Console.Error.WriteLineAsync($"Unknown option or missing value: {args[i]}");
            await Console.Error.WriteLineAsync(Usage);
            return ExitCodes.InvalidArguments;
    }
}

try
{
    IReadOnlyList<string> readers = PcscReaders.List();
    if (list)
    {
        if (readers.Count == 0)
        {
            Console.WriteLine("No PC/SC reader is connected.");
        }
        foreach (string reader in readers)
        {
            Console.WriteLine(reader);
        }
        return ExitCodes.Success;
    }

    Console.WriteLine(readers.Count == 0
        ? "No PC/SC reader is connected."
        : "Readers:" + string.Concat(readers.Select(r => Environment.NewLine + "  " + r)));
}
catch (NisReaderException ex)
{
    await Console.Error.WriteLineAsync(ex.Message);
    return ExitCodes.ReaderError;
}

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    // Let the wait end cleanly instead of killing the process in the middle of a PC/SC call.
    e.Cancel = true;
    cancellation.Cancel();
};

Func<string, bool>? filter = readerText is null
    ? null
    : name => name.Contains(readerText, StringComparison.OrdinalIgnoreCase);

try
{
    while (true)
    {
        string reader = PcscReaders.WaitForCardMatching(filter, state => Console.WriteLine(state switch
        {
            ReaderWaitState.NoReader => readerText is null
                ? "Waiting for a reader to be connected... (Ctrl+C to exit)"
                : $"Waiting for a reader whose name contains \"{readerText}\"... (Ctrl+C to exit)",
            _ => "Place the CIE on the reader... (Ctrl+C to exit)",
        }), cancellation.Token);

        Console.WriteLine();
        Console.WriteLine($"Card on \"{reader}\".");
        int result = ReadCard(reader, quiet);
        if (once)
        {
            return result;
        }

        Console.WriteLine();
        Console.WriteLine("Remove the card to read another one.");
        PcscReaders.WaitForRemoval(reader, cancellation.Token);
        Console.WriteLine();
    }
}
catch (OperationCanceledException)
{
    Console.WriteLine("Stopped.");
    return once ? ExitCodes.Cancelled : ExitCodes.Success;
}
catch (NisReaderException ex)
{
    await Console.Error.WriteLineAsync(ex.Message);
    return ExitCodes.ReaderError;
}

/// <summary>Reads the NIS of the card on the reader, printing the APDUs and the result.</summary>
static int ReadCard(string readerName, bool quiet)
{
    try
    {
        using var transport = new PcscTransport(readerName);
        Console.WriteLine($"ATR: {Hex.Format(transport.GetAtr())}");

        var reader = new CieNisReader(transport);
        if (!quiet)
        {
            reader.ApduExchanged += (_, exchange) => ApduLog.Write(exchange);
        }

        Nis nis = reader.ReadNis();
        Console.WriteLine();
        Console.WriteLine($"NIS: {nis}");
        return ExitCodes.Success;
    }
    catch (CardRemovedException ex)
    {
        Console.Error.WriteLine($"The card was removed before the reading was complete. Place it again. ({ex.Message})");
        return ExitCodes.CardRemoved;
    }
    catch (NotACieException ex)
    {
        Console.Error.WriteLine($"This card is not a CIE: {ex.Message}");
        return ExitCodes.NotACie;
    }
    catch (InvalidNisException ex)
    {
        Console.Error.WriteLine(ex.Message);
        return ExitCodes.InvalidNis;
    }
    catch (CardCommandException ex)
    {
        Console.Error.WriteLine(ex.Message);
        return ExitCodes.CardError;
    }
    catch (NisReaderException ex)
    {
        Console.Error.WriteLine(ex.Message);
        return ExitCodes.ReaderError;
    }
}
