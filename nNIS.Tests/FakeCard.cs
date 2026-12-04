/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

namespace nNIS.Tests;

/// <summary>
/// A card that answers each command with the response given for it, in hexadecimal; a command answered several
/// times takes its responses in order. A command with no response left fails the test.
/// </summary>
internal sealed class FakeCard : IApduTransport
{
    private readonly Dictionary<string, Queue<byte[]>> _responses = [];

    /// <summary>The commands received, in hexadecimal, in order.</summary>
    public List<string> Received { get; } = [];

    public FakeCard On(string command, string response)
    {
        string key = Normalize(command);
        if (!_responses.TryGetValue(key, out Queue<byte[]>? queue))
        {
            queue = new Queue<byte[]>();
            _responses[key] = queue;
        }
        queue.Enqueue(FromHex(Normalize(response)));
        return this;
    }

    public byte[] Transmit(byte[] command)
    {
        string key = Normalize(Hex.Format(command));
        Received.Add(Hex.Format(command));
        if (_responses.TryGetValue(key, out Queue<byte[]>? queue) && queue.Count > 0)
        {
            return queue.Dequeue();
        }
        throw new InvalidOperationException($"Unexpected command {Hex.Format(command)}.");
    }

    private static string Normalize(string hex) => hex.Replace(" ", string.Empty).ToUpperInvariant();

    private static byte[] FromHex(string hex)
    {
        byte[] bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
        {
            bytes[i] = byte.Parse(hex.Substring(2 * i, 2), System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture);
        }
        return bytes;
    }
}
