/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

namespace nNIS.Tests;

public class NisTests
{
    [Fact]
    public void Twelve_ASCII_digits_are_a_NIS()
    {
        Assert.True(Nis.TryFromBytes("000123456789"u8, out Nis? nis));
        Assert.Equal("000123456789", nis.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345678901")]
    [InlineData("1234567890123")]
    [InlineData("12345678901a")]
    [InlineData(" 12345678901")]
    public void Anything_else_is_not(string text)
    {
        Assert.False(Nis.TryParse(text, out _));
        Assert.False(Nis.TryFromBytes(System.Text.Encoding.ASCII.GetBytes(text), out _));
    }

    [Fact]
    public void Two_NIS_with_the_same_digits_are_equal()
    {
        Assert.True(Nis.TryParse("123456789012", out Nis? a));
        Assert.Equal(a, Nis.FromBytes("123456789012"u8));
        Assert.Equal(a.GetHashCode(), Nis.FromBytes("123456789012"u8).GetHashCode());
    }

    [Fact]
    public void Hex_formats_bytes_as_spaced_pairs()
    {
        Assert.Equal("00 A4 0F", Hex.Format([0x00, 0xA4, 0x0F]));
        Assert.Equal(string.Empty, Hex.Format([]));
    }

    [Fact]
    public void The_commands_are_the_ones_of_the_specification()
    {
        Assert.Equal("00 A4 04 00 0D A0 00 00 00 30 80 00 00 00 09 81 60 01",
            Hex.Format(CieNisReader.SelectByName(CieNisReader.IasAid)));
        Assert.Equal("00 B0 81 00 0C", Hex.Format(CieNisReader.ReadBinaryBySfi(0x01, 12)));
        Assert.Equal("00 A4 02 04 02 10 01", Hex.Format(CieNisReader.SelectFile(0x1001)));
        Assert.Equal("00 B0 00 00 0C", Hex.Format(CieNisReader.ReadBinary(0, 12)));
    }
}
