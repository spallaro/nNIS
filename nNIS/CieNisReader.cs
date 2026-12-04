/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

namespace nNIS;

/// <summary>
/// Reads the NIS (EF.ID_Servizi) of a CIE 3.0. The file is readable without the PIN and without secure
/// messaging, so the reading is a short sequence of plain ISO/IEC 7816-4 commands.
/// </summary>
/// <remarks>
/// <para>The sequence:</para>
/// <list type="number">
///   <item><description>
///     <c>SELECT</c> by name of the IAS application, AID <c>A0 00 00 00 30 80 00 00 00 09 81 60 01</c>:
///     <c>00 A4 04 00 0D A0 00 00 00 30 80 00 00 00 09 81 60 01</c>.
///   </description></item>
///   <item><description>
///     <c>READ BINARY</c> of EF.ID_Servizi by short file identifier (SFI 1, so P1 = <c>0x80 | 0x01</c>),
///     12 bytes: <c>00 B0 81 00 0C</c>.
///   </description></item>
///   <item><description>
///     If the card doesn't accept the read by SFI, <c>SELECT</c> of the file by identifier
///     (<c>00 A4 02 04 02 10 01</c>) and <c>READ BINARY</c> from offset 0 (<c>00 B0 00 00 0C</c>).
///   </description></item>
///   <item><description>
///     If the IAS application is missing or doesn't have the file, <c>SELECT</c> of the CIE application,
///     AID <c>A0 00 00 00 00 39</c> (<c>00 A4 04 0C 06 A0 00 00 00 00 39</c>), where the official CIE middleware
///     reads EF.ID_Servizi (<c>IAS::SelectAID_CIE</c> and <c>IAS::ReadIdServizi</c> in <c>cie-middleware</c>).
///     Under it, the same two reads again: <c>READ BINARY</c> by SFI, then <c>SELECT</c> of the file and
///     <c>READ BINARY</c>. On a CIE without the IAS application, the read by SFI under the CIE application
///     takes three commands in all, instead of five.
///   </description></item>
///   <item><description>The 12 bytes read must be 12 ASCII digits (<see cref="Nis.FromBytes"/>).</description></item>
/// </list>
/// <para>
/// Two status words are handled here rather than reported as errors, as ISO/IEC 7816-4 asks: <c>61 XX</c>
/// (XX more bytes are available: they are fetched with <c>GET RESPONSE</c>) and <c>6C XX</c> (wrong Le:
/// the command is sent again with Le = XX).
/// </para>
/// <para>
/// Every exchange with the card is reported by <see cref="ApduExchanged"/>, retries and <c>GET RESPONSE</c>
/// included. The class writes nothing to the console: the caller decides what to log.
/// </para>
/// <para>An instance is not thread-safe; use one per card session.</para>
/// </remarks>
public sealed class CieNisReader
{
    /// <summary>The AID of the IAS application of the CIE.</summary>
    public static readonly IReadOnlyList<byte> IasAid =
        [0xA0, 0x00, 0x00, 0x00, 0x30, 0x80, 0x00, 0x00, 0x00, 0x09, 0x81, 0x60, 0x01];

    /// <summary>The AID of the CIE application, under which the official middleware reads EF.ID_Servizi.</summary>
    public static readonly IReadOnlyList<byte> CieAid = [0xA0, 0x00, 0x00, 0x00, 0x00, 0x39];

    /// <summary>The file identifier of EF.ID_Servizi.</summary>
    public const ushort IdServiziFileId = 0x1001;

    /// <summary>The short file identifier of EF.ID_Servizi.</summary>
    public const byte IdServiziSfi = 0x01;

    /// <summary>Success.</summary>
    private const ushort SwSuccess = 0x9000;

    /// <summary>End of file reached before reading Le bytes: the data is what the file has.</summary>
    private const ushort SwEndOfFile = 0x6282;

    /// <summary>
    /// The status words that mean "this way of reaching the file doesn't work on this card", after which the
    /// next way is tried. Any other error status word ends the reading.
    /// </summary>
    private static readonly HashSet<ushort> TryNextPathStatusWords =
    [
        0x6981, // Command incompatible with file structure
        0x6982, // Security status not satisfied
        0x6986, // Command not allowed (no current EF)
        0x6A81, // Function not supported
        0x6A82, // File or application not found
        0x6A86, // Incorrect parameters P1-P2
        0x6B00, // Wrong parameters P1-P2
        0x6D00, // Instruction code not supported
    ];

    /// <summary>The most <c>GET RESPONSE</c> commands sent for one command, against a card that never stops.</summary>
    private const int MaxGetResponses = 16;

    private readonly IApduTransport _transport;

    /// <param name="transport">The channel to the card, for example a <see cref="PcscTransport"/>.</param>
    public CieNisReader(IApduTransport transport)
    {
        ArgumentNullException.ThrowIfNull(transport);
        _transport = transport;
    }

    /// <summary>Raised after every command sent to the card, with the command and the response.</summary>
    public event EventHandler<ApduExchange>? ApduExchanged;

    /// <summary>Reads EF.ID_Servizi and returns the NIS.</summary>
    /// <exception cref="NotACieException">The card has neither the IAS nor the CIE application.</exception>
    /// <exception cref="CardCommandException">The card answered with an error status word.</exception>
    /// <exception cref="InvalidNisException">The file was read, but it is not 12 ASCII digits.</exception>
    /// <exception cref="CardRemovedException">The card left the reader during the reading.</exception>
    /// <exception cref="NisReaderException">Any other transport failure.</exception>
    public Nis ReadNis() => Nis.FromBytes(ReadIdServizi());

    /// <summary>Reads the raw content of EF.ID_Servizi, without checking it.</summary>
    /// <inheritdoc cref="ReadNis" path="/exception"/>
    public byte[] ReadIdServizi()
    {
        // Step 1: the IAS application. Its failure is not fatal yet: on some cards the official middleware
        // selects the master file instead, and the CIE application may still be found below.
        Response selectIas = Send("SELECT IAS application", SelectByName(IasAid));
        bool iasSelected = selectIas.StatusWord == SwSuccess;

        // Steps 2 and 3: READ BINARY by SFI, then SELECT of the file by identifier and READ BINARY.
        if (iasSelected)
        {
            byte[]? inIas = ReadBySfi() ?? SelectAndRead();
            if (inIas is not null)
            {
                return inIas;
            }
        }

        // Step 4: the CIE application, as the official middleware does.
        Response selectCie = Send("SELECT CIE application", SelectByName(CieAid, returnFci: false));
        if (selectCie.StatusWord != SwSuccess)
        {
            Response failed = iasSelected ? selectCie : selectIas;
            throw new NotACieException(
                $"The card has neither the IAS application nor the CIE application (SW {failed.StatusWord:X4}).",
                new CardCommandException("SELECT failed.", failed.Exchange));
        }

        // The same two reads under the CIE application.
        return ReadBySfi() ?? SelectAndRead() ?? throw new CardCommandException(
            "EF.ID_Servizi (1001) is not on the card.", _lastFailure!.Exchange);
    }

    /// <summary>
    /// The last response of <see cref="ReadBySfi"/> or <see cref="SelectAndRead"/> that sent the reading to the
    /// next path.
    /// </summary>
    private Response? _lastFailure;

    /// <summary>
    /// READ BINARY of EF.ID_Servizi by SFI in the current application, with no file selection.
    /// <see langword="null"/> if the card doesn't read it this way (a status word of
    /// <see cref="TryNextPathStatusWords"/>).
    /// </summary>
    private byte[]? ReadBySfi()
    {
        Response bySfi = Send("READ BINARY EF.ID_Servizi (SFI)", ReadBinaryBySfi(IdServiziSfi, Nis.Length));
        if (IsData(bySfi))
        {
            return bySfi.Data;
        }
        ThrowUnlessTryNext(bySfi);
        _lastFailure = bySfi;
        return null;
    }

    /// <summary>
    /// SELECT EF.ID_Servizi by file identifier and READ BINARY from offset 0. <see langword="null"/> if the file
    /// is not in the current application (a status word of <see cref="TryNextPathStatusWords"/>).
    /// </summary>
    private byte[]? SelectAndRead()
    {
        Response select = Send("SELECT EF.ID_Servizi (FID 1001)", SelectFile(IdServiziFileId));
        if (select.StatusWord != SwSuccess)
        {
            ThrowUnlessTryNext(select);
            _lastFailure = select;
            return null;
        }

        Response read = Send("READ BINARY EF.ID_Servizi", ReadBinary(0, Nis.Length));
        if (IsData(read))
        {
            return read.Data;
        }
        ThrowUnlessTryNext(read);
        _lastFailure = read;
        return null;
    }

    private static bool IsData(Response response) =>
        response.StatusWord == SwSuccess || response.StatusWord == SwEndOfFile;

    private static void ThrowUnlessTryNext(Response response)
    {
        if (!TryNextPathStatusWords.Contains(response.StatusWord))
        {
            throw new CardCommandException(
                $"{response.Exchange.Step} failed: SW {response.StatusWord:X4} ({DescribeStatusWord(response.StatusWord)}).",
                response.Exchange);
        }
    }

    // ---- Command APDUs ----

    /// <summary>
    /// <c>SELECT</c> by DF name (P1 = 04), first or only occurrence, no Le: <c>00 A4 04 00 Lc AID</c>, or with
    /// P2 = <c>0C</c> (no response data) as the official middleware selects the CIE application.
    /// </summary>
    internal static byte[] SelectByName(IReadOnlyList<byte> aid, bool returnFci = true)
    {
        var command = new byte[5 + aid.Count];
        command[1] = 0xA4;
        command[2] = 0x04;
        command[3] = returnFci ? (byte)0x00 : (byte)0x0C;
        command[4] = (byte)aid.Count;
        for (int i = 0; i < aid.Count; i++)
        {
            command[5 + i] = aid[i];
        }
        return command;
    }

    /// <summary>
    /// <c>SELECT</c> of an EF under the current DF (P1 = 02), returning the FCP (P2 = 04), no Le:
    /// <c>00 A4 02 04 02 FID</c>.
    /// </summary>
    internal static byte[] SelectFile(ushort fileId) =>
        [0x00, 0xA4, 0x02, 0x04, 0x02, (byte)(fileId >> 8), (byte)fileId];

    /// <summary><c>READ BINARY</c> by short file identifier, from offset 0: <c>00 B0 (80|SFI) 00 Le</c>.</summary>
    internal static byte[] ReadBinaryBySfi(byte sfi, int length) =>
        [0x00, 0xB0, (byte)(0x80 | (sfi & 0x1F)), 0x00, (byte)length];

    /// <summary><c>READ BINARY</c> of the current EF from an offset below 32768: <c>00 B0 offset Le</c>.</summary>
    internal static byte[] ReadBinary(int offset, int length) =>
        [0x00, 0xB0, (byte)((offset >> 8) & 0x7F), (byte)offset, (byte)length];

    /// <summary><c>GET RESPONSE</c>: <c>00 C0 00 00 Le</c>.</summary>
    internal static byte[] GetResponse(byte length) => [0x00, 0xC0, 0x00, 0x00, length];

    // ---- Transmission ----

    /// <summary>
    /// Sends a command, handles <c>6C XX</c> and <c>61 XX</c>, and returns the final response with all its data.
    /// </summary>
    private Response Send(string step, byte[] command)
    {
        ApduExchange exchange = Exchange(step, command);

        // 6C XX: wrong Le, XX is the right one. Only meaningful for a command that has Le (case 2: 5 bytes).
        if (exchange.SW1 == 0x6C && command.Length == 5)
        {
            byte[] retry = (byte[])command.Clone();
            retry[4] = exchange.SW2;
            exchange = Exchange(step + " (Le corrected)", retry);
        }

        byte[] data = exchange.Data.ToArray();

        // 61 XX: XX more bytes are waiting (00 means 256 or more).
        for (int i = 0; exchange.SW1 == 0x61; i++)
        {
            if (i == MaxGetResponses)
            {
                throw new NisReaderException($"{step}: the card keeps answering 61 XX after {MaxGetResponses} GET RESPONSE.");
            }
            exchange = Exchange(step + " (GET RESPONSE)", GetResponse(exchange.SW2));
            data = [.. data, .. exchange.Data.Span];
        }

        return new Response(exchange, data);
    }

    /// <summary>Sends one command APDU as it is and reports the exchange.</summary>
    private ApduExchange Exchange(string step, byte[] command)
    {
        byte[] response = _transport.Transmit(command);
        if (response is null || response.Length < 2)
        {
            throw new NisReaderException(
                $"{step}: the card answered {Hex.Format(response)}, without a status word.");
        }

        var exchange = new ApduExchange(step, command, response);
        ApduExchanged?.Invoke(this, exchange);
        return exchange;
    }

    /// <summary>A short description of the common ISO/IEC 7816-4 status words, for error messages.</summary>
    public static string DescribeStatusWord(ushort statusWord) => statusWord switch
    {
        0x9000 => "success",
        0x6282 => "end of file reached before Le bytes",
        0x6700 => "wrong length",
        0x6981 => "command incompatible with file structure",
        0x6982 => "security status not satisfied",
        0x6985 => "conditions of use not satisfied",
        0x6986 => "command not allowed, no current EF",
        0x6A81 => "function not supported",
        0x6A82 => "file or application not found",
        0x6A86 => "incorrect parameters P1-P2",
        0x6B00 => "wrong parameters P1-P2",
        0x6D00 => "instruction not supported",
        0x6E00 => "class not supported",
        0x6F00 => "no precise diagnosis",
        _ when (statusWord >> 8) == 0x6C => $"wrong Le, {statusWord & 0xFF} bytes available",
        _ when (statusWord >> 8) == 0x61 => $"{statusWord & 0xFF} more bytes available",
        _ => "unknown status",
    };

    /// <summary>The final exchange of a command and all the data it returned, <c>GET RESPONSE</c> included.</summary>
    private sealed record Response(ApduExchange Exchange, byte[] Data)
    {
        public ushort StatusWord => Exchange.StatusWord;
    }
}
