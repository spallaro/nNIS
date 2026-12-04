/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

namespace nNIS;

/// <summary>Hexadecimal formatting of APDUs, for logs.</summary>
public static class Hex
{
    /// <summary>
    /// The bytes as uppercase hexadecimal pairs separated by spaces, for example <c>00 A4 04 00</c>.
    /// An empty sequence gives an empty string.
    /// </summary>
    public static string Format(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
        {
            return string.Empty;
        }

        const string digits = "0123456789ABCDEF";
        char[] chars = new char[bytes.Length * 3 - 1];
        for (int i = 0; i < bytes.Length; i++)
        {
            int position = i * 3;
            if (i > 0)
            {
                chars[position - 1] = ' ';
            }
            chars[position] = digits[bytes[i] >> 4];
            chars[position + 1] = digits[bytes[i] & 0x0F];
        }
        return new string(chars);
    }
}
