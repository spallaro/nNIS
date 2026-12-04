/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

using System.Diagnostics.CodeAnalysis;

namespace nNIS;

/// <summary>
/// The NIS (Numero Identificativo Servizi) of a CIE: the content of EF.ID_Servizi, 12 decimal digits written
/// as ASCII. It identifies the card, not the person: a new card has a new NIS.
/// </summary>
public sealed class Nis : IEquatable<Nis>
{
    /// <summary>The number of digits of a NIS, and of bytes of EF.ID_Servizi.</summary>
    public const int Length = 12;

    private Nis(string value) => Value = value;

    /// <summary>The 12 digits.</summary>
    public string Value { get; }

    /// <summary>
    /// Reads a NIS from the content of EF.ID_Servizi.
    /// </summary>
    /// <exception cref="InvalidNisException">The content is not exactly 12 ASCII digits.</exception>
    public static Nis FromBytes(ReadOnlySpan<byte> content)
    {
        if (TryFromBytes(content, out Nis? nis))
        {
            return nis;
        }

        throw new InvalidNisException(
            content.Length != Length
                ? $"EF.ID_Servizi has {content.Length} bytes instead of {Length}: {Hex.Format(content)}."
                : $"EF.ID_Servizi is not made of {Length} ASCII digits: {Hex.Format(content)}.",
            content.ToArray());
    }

    /// <summary>
    /// Reads a NIS from the content of EF.ID_Servizi; <see langword="false"/> if it is not exactly 12 ASCII digits.
    /// </summary>
    public static bool TryFromBytes(ReadOnlySpan<byte> content, [NotNullWhen(true)] out Nis? nis)
    {
        nis = null;
        if (content.Length != Length)
        {
            return false;
        }

        Span<char> digits = stackalloc char[Length];
        for (int i = 0; i < Length; i++)
        {
            byte b = content[i];
            if (b < (byte)'0' || b > (byte)'9')
            {
                return false;
            }
            digits[i] = (char)b;
        }

        nis = new Nis(new string(digits));
        return true;
    }

    /// <summary>Reads a NIS written as 12 digits; <see langword="false"/> otherwise.</summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out Nis? nis)
    {
        nis = null;
        if (text is null || text.Length != Length)
        {
            return false;
        }

        foreach (char c in text)
        {
            if (c < '0' || c > '9')
            {
                return false;
            }
        }

        nis = new Nis(text);
        return true;
    }

    /// <inheritdoc />
    public bool Equals(Nis? other) => other is not null && Value == other.Value;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is Nis other && Equals(other);

    /// <inheritdoc />
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    /// <summary>The 12 digits.</summary>
    public override string ToString() => Value;
}
