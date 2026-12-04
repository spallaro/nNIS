/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

namespace nNIS.Cli;

/// <summary>
/// The exit codes of the tool. In the default mode the tool reads cards until Ctrl+C, and exits with
/// <see cref="Success"/>; with <c>--once</c> the code says how the one reading went.
/// </summary>
/// <remarks>
/// Windows passes the code as a signed 32-bit number. On Linux and macOS a process exit status is a byte, so
/// the shell sees 256 + code (for example -30 as 226).
/// </remarks>
public static class ExitCodes
{
    /// <summary>The NIS was read (with <c>--once</c>), or the tool did what was asked.</summary>
    public const int Success = 0;

    /// <summary>Unknown option, or a missing value.</summary>
    public const int InvalidArguments = -1;

    /// <summary>Stopped with Ctrl+C before a NIS was read (with <c>--once</c>).</summary>
    public const int Cancelled = -2;

    /// <summary>The PC/SC subsystem failed, or the reader went away during the reading.</summary>
    public const int ReaderError = -10;

    /// <summary>The card was removed before the reading was complete.</summary>
    public const int CardRemoved = -11;

    /// <summary>The card is not a CIE: it has neither the IAS nor the CIE application.</summary>
    public const int NotACie = -20;

    /// <summary>The card answered a command with an error status word.</summary>
    public const int CardError = -30;

    /// <summary>EF.ID_Servizi was read, but it is not 12 ASCII digits.</summary>
    public const int InvalidNis = -31;
}
