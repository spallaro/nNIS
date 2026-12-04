/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

namespace nNIS;

/// <summary>
/// One command sent to the card and the response it gave, as reported by <see cref="CieNisReader.ApduExchanged"/>.
/// </summary>
public sealed class ApduExchange
{
    private readonly byte[] _command;
    private readonly byte[] _response;

    /// <param name="step">What the command is for, for example <c>SELECT IAS application</c>.</param>
    /// <param name="command">The command APDU, as sent.</param>
    /// <param name="response">The whole response APDU: data, then SW1 and SW2.</param>
    public ApduExchange(string step, byte[] command, byte[] response)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(response);
        if (response.Length < 2)
        {
            throw new ArgumentException("A response APDU has at least the two status word bytes.", nameof(response));
        }

        Step = step;
        _command = (byte[])command.Clone();
        _response = (byte[])response.Clone();
    }

    /// <summary>What the command is for, for example <c>SELECT IAS application</c>.</summary>
    public string Step { get; }

    /// <summary>The command APDU, as sent.</summary>
    public ReadOnlyMemory<byte> Command => _command;

    /// <summary>The whole response APDU: data, then SW1 and SW2.</summary>
    public ReadOnlyMemory<byte> Response => _response;

    /// <summary>The data of the response, without the status word.</summary>
    public ReadOnlyMemory<byte> Data => _response.AsMemory(0, _response.Length - 2);

    /// <summary>The first status byte.</summary>
    public byte SW1 => _response[^2];

    /// <summary>The second status byte.</summary>
    public byte SW2 => _response[^1];

    /// <summary>The status word, <c>SW1 SW2</c> as one number (<c>0x9000</c> for success).</summary>
    public ushort StatusWord => (ushort)((SW1 << 8) | SW2);

    /// <summary>A one-line description: step, command, data and status word in hexadecimal.</summary>
    public override string ToString() =>
        $"{Step}: >> {Hex.Format(_command)} << {Hex.Format(Data.Span)} SW={SW1:X2} {SW2:X2}";
}
