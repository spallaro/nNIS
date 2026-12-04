/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

namespace nNIS.Tests;

public class CieNisReaderTests
{
    private const string SelectIas = "00 A4 04 00 0D A0 00 00 00 30 80 00 00 00 09 81 60 01";
    private const string ReadBySfi = "00 B0 81 00 0C";
    private const string SelectIdServizi = "00 A4 02 04 02 10 01";
    private const string ReadBinary = "00 B0 00 00 0C";
    private const string SelectCie = "00 A4 04 0C 06 A0 00 00 00 00 39";

    /// <summary>"123456789012" in ASCII.</summary>
    private const string NisBytes = "31 32 33 34 35 36 37 38 39 30 31 32";

    [Fact]
    public void Reads_by_SFI_after_selecting_the_IAS_application()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "90 00")
            .On(ReadBySfi, NisBytes + " 90 00");

        Nis nis = new CieNisReader(card).ReadNis();

        Assert.Equal("123456789012", nis.Value);
        Assert.Equal([SelectIas, ReadBySfi], card.Received);
    }

    [Fact]
    public void Selects_the_file_when_the_card_refuses_the_SFI()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "90 00")
            .On(ReadBySfi, "6A 86")
            .On(SelectIdServizi, "90 00")
            .On(ReadBinary, NisBytes + " 90 00");

        Assert.Equal("123456789012", new CieNisReader(card).ReadNis().Value);
        Assert.Equal([SelectIas, ReadBySfi, SelectIdServizi, ReadBinary], card.Received);
    }

    [Fact]
    public void Selects_the_CIE_application_when_the_file_is_not_under_IAS()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "90 00")
            .On(ReadBySfi, "6A 82")
            .On(SelectIdServizi, "6A 82")
            .On(SelectCie, "90 00")
            .On(ReadBySfi, NisBytes + " 90 00");

        Assert.Equal("123456789012", new CieNisReader(card).ReadNis().Value);
        Assert.Equal([SelectIas, ReadBySfi, SelectIdServizi, SelectCie, ReadBySfi], card.Received);
    }

    /// <summary>The answers of a real CIE without the IAS application (ATR historical bytes "ITJ4C").</summary>
    [Fact]
    public void Reads_by_SFI_under_the_CIE_application_when_the_IAS_application_is_missing()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "6A 82")
            .On(SelectCie, "90 00")
            .On(ReadBySfi, NisBytes + " 90 00");

        Assert.Equal("123456789012", new CieNisReader(card).ReadNis().Value);
        Assert.Equal([SelectIas, SelectCie, ReadBySfi], card.Received);
    }

    [Fact]
    public void Selects_the_file_under_the_CIE_application_when_the_card_refuses_the_SFI()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "6A 82")
            .On(SelectCie, "90 00")
            .On(ReadBySfi, "6A 82")
            .On(SelectIdServizi, "90 00")
            .On(ReadBinary, NisBytes + " 90 00");

        Assert.Equal("123456789012", new CieNisReader(card).ReadNis().Value);
        Assert.Equal([SelectIas, SelectCie, ReadBySfi, SelectIdServizi, ReadBinary], card.Received);
    }

    [Fact]
    public void A_CIE_application_without_the_file_is_reported()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "6A 82")
            .On(SelectCie, "90 00")
            .On(ReadBySfi, "6A 82")
            .On(SelectIdServizi, "6A 82");

        CardCommandException ex = Assert.Throws<CardCommandException>(() => new CieNisReader(card).ReadNis());
        Assert.Equal(0x6A82, ex.StatusWord);
    }

    [Fact]
    public void A_card_without_IAS_and_CIE_applications_is_not_a_CIE()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "6A 82")
            .On(SelectCie, "6A 82");

        Assert.Throws<NotACieException>(() => new CieNisReader(card).ReadNis());
    }

    [Fact]
    public void Sends_the_command_again_with_the_Le_of_6C()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "90 00")
            .On(ReadBySfi, "6C 0C")
            .On(ReadBySfi, NisBytes + " 90 00");

        Assert.Equal("123456789012", new CieNisReader(card).ReadNis().Value);
        Assert.Equal([SelectIas, ReadBySfi, ReadBySfi], card.Received);
    }

    [Fact]
    public void Fetches_the_rest_with_GET_RESPONSE_on_61()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "61 10")
            .On("00 C0 00 00 10", "6F 0E 84 0D A0 00 00 00 30 80 00 00 00 09 81 60 01 90 00")
            .On(ReadBySfi, "31 32 33 34 35 36 61 06")
            .On("00 C0 00 00 06", "37 38 39 30 31 32 90 00");

        Assert.Equal("123456789012", new CieNisReader(card).ReadNis().Value);
    }

    [Fact]
    public void Reports_every_exchange()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "90 00")
            .On(ReadBySfi, NisBytes + " 90 00");
        var reader = new CieNisReader(card);
        var exchanges = new List<ApduExchange>();
        reader.ApduExchanged += (_, e) => exchanges.Add(e);

        reader.ReadNis();

        Assert.Equal(2, exchanges.Count);
        Assert.Equal(SelectIas, Hex.Format(exchanges[0].Command.Span));
        Assert.Equal(0x9000, exchanges[0].StatusWord);
        Assert.Equal(NisBytes, Hex.Format(exchanges[1].Data.Span));
        Assert.Equal(0x90, exchanges[1].SW1);
        Assert.Equal(0x00, exchanges[1].SW2);
    }

    [Fact]
    public void An_error_status_word_that_is_not_about_the_path_stops_the_reading()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "90 00")
            .On(ReadBySfi, "67 00");

        CardCommandException ex = Assert.Throws<CardCommandException>(() => new CieNisReader(card).ReadNis());
        Assert.Equal(0x6700, ex.StatusWord);
    }

    [Theory]
    [InlineData("31 32 33 34 35 36 37 38 39 30 31")]          // 11 bytes
    [InlineData("31 32 33 34 35 36 37 38 39 30 31 41")]       // a letter
    [InlineData("31 32 33 34 35 36 37 38 39 30 31 00")]       // a padding byte
    public void Content_that_is_not_12_digits_is_rejected(string content)
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "90 00")
            .On(ReadBySfi, content + " 90 00");

        InvalidNisException ex = Assert.Throws<InvalidNisException>(() => new CieNisReader(card).ReadNis());
        Assert.Equal(content, Hex.Format(ex.Content));
    }

    [Fact]
    public void A_short_file_ending_with_6282_is_rejected_as_too_short()
    {
        FakeCard card = new FakeCard()
            .On(SelectIas, "90 00")
            .On(ReadBySfi, "31 32 33 62 82");

        Assert.Throws<InvalidNisException>(() => new CieNisReader(card).ReadNis());
    }

    [Fact]
    public void A_response_without_status_word_is_an_error()
    {
        FakeCard card = new FakeCard().On(SelectIas, "90");

        Assert.Throws<NisReaderException>(() => new CieNisReader(card).ReadNis());
    }
}
