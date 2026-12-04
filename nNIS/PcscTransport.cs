/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

using PCSC;
using PCSC.Exceptions;

namespace nNIS;

/// <summary>
/// A connection to the card on a PC/SC reader (WinSCard on Windows, PC/SC-lite on Linux and macOS), through the
/// <c>PCSC</c> package, the same used by nMRTD. Contactless readers present a CIE placed on them as a card
/// in the reader, like a contact card.
/// </summary>
public sealed class PcscTransport : IApduTransport, IDisposable
{
    /// <summary>
    /// The receive buffer: EF.ID_Servizi needs 14 bytes, but a SELECT may return an FCP and a reader may return
    /// up to 256 bytes and the status word in a short APDU.
    /// </summary>
    private const int ReceiveBufferSize = 258;

    private readonly ISCardContext _context;
    private readonly ICardReader _reader;
    private bool _disposed;

    /// <summary>Connects to the card on a reader.</summary>
    /// <param name="readerName">The PC/SC name of the reader, as <see cref="PcscReaders.List"/> gives it.</param>
    /// <exception cref="NoReaderException">The reader is not there, or the smart card service is not running.</exception>
    /// <exception cref="CardRemovedException">There is no card on the reader.</exception>
    /// <exception cref="NisReaderException">Any other failure, for example a card that doesn't answer.</exception>
    public PcscTransport(string readerName)
    {
        ArgumentNullException.ThrowIfNull(readerName);
        ReaderName = readerName;

        try
        {
            _context = ContextFactory.Instance.Establish(SCardScope.System);
        }
        catch (PCSCException ex)
        {
            throw Translate(ex, "Cannot reach the smart card service");
        }

        try
        {
            // Any protocol: contactless readers report T=1, contact readers may choose T=0.
            _reader = _context.ConnectReader(readerName, SCardShareMode.Shared, SCardProtocol.Any);
        }
        catch (PCSCException ex)
        {
            _context.Dispose();
            throw Translate(ex, $"Cannot connect to the card on \"{readerName}\"");
        }
    }

    /// <summary>The PC/SC name of the reader.</summary>
    public string ReaderName { get; }

    /// <summary>The ATR of the card (for a contactless card, the pseudo-ATR the reader builds).</summary>
    public byte[] GetAtr()
    {
        ThrowIfDisposed();
        try
        {
            return _reader.GetStatus().GetAtr();
        }
        catch (PCSCException ex)
        {
            throw Translate(ex, "Cannot read the ATR");
        }
    }

    /// <inheritdoc />
    public byte[] Transmit(byte[] command)
    {
        ArgumentNullException.ThrowIfNull(command);
        ThrowIfDisposed();

        byte[] buffer = new byte[ReceiveBufferSize];
        int received;
        try
        {
            received = _reader.Transmit(command, buffer);
        }
        catch (PCSCException ex)
        {
            throw Translate(ex, $"Transmission of {Hex.Format(command)} failed");
        }

        return buffer.AsSpan(0, received).ToArray();
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(PcscTransport));
        }
    }

    /// <summary>Disconnects from the card (leaving it as it is) and releases the PC/SC context.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;

        try
        {
            _reader.Disconnect(SCardReaderDisposition.Leave);
        }
        catch (PCSCException)
        {
            // The card or the reader may already be gone.
        }
        _reader.Dispose();
        _context.Dispose();
    }

    /// <summary>Turns a PC/SC error into the nNIS exception that says what happened.</summary>
    internal static NisReaderException Translate(PCSCException ex, string what) => ex.SCardError switch
    {
        SCardError.RemovedCard or SCardError.ResetCard or SCardError.NoSmartcard or SCardError.UnpoweredCard
            => new CardRemovedException($"{what}: the card was removed ({ex.SCardError}).", ex),
        SCardError.NoService or SCardError.ServiceStopped or SCardError.NoReadersAvailable
            or SCardError.UnknownReader or SCardError.ReaderUnavailable
            => new NoReaderException($"{what}: the reader is not available ({ex.SCardError}).", ex),
        _ => new NisReaderException($"{what}: {ex.SCardError} ({ex.Message}).", ex),
    };
}
