/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

namespace nNIS.Cli;

/// <summary>Writes the APDU exchanges to the console, for debugging.</summary>
internal static class ApduLog
{
    /// <summary>
    /// Writes one exchange: the step, the command (<c>&gt;&gt;</c>), the response data (<c>&lt;&lt;</c>) and the
    /// status word with its meaning.
    /// </summary>
    public static void Write(ApduExchange exchange)
    {
        ConsoleColor previous = Console.ForegroundColor;
        Console.WriteLine($"[{exchange.Step}]");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  >> {Hex.Format(exchange.Command.Span)}");
        Console.ForegroundColor = exchange.StatusWord == 0x9000 ? ConsoleColor.Green : ConsoleColor.Yellow;
        string data = exchange.Data.IsEmpty ? "(no data)" : Hex.Format(exchange.Data.Span);
        Console.WriteLine($"  << {data}");
        Console.WriteLine(
            $"     SW1 SW2 = {exchange.SW1:X2} {exchange.SW2:X2} ({CieNisReader.DescribeStatusWord(exchange.StatusWord)})");
        Console.ForegroundColor = previous;
    }
}
