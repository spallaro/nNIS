/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

namespace nNIS;

/// <summary>
/// Sends command APDUs to a card. <see cref="PcscTransport"/> does it through a PC/SC reader; another
/// implementation can use any channel (Android NFC, a simulator in tests).
/// </summary>
public interface IApduTransport
{
    /// <summary>Sends a command APDU and returns the whole response APDU, status word included.</summary>
    /// <exception cref="CardRemovedException">The card left the reader.</exception>
    /// <exception cref="NisReaderException">Any other transport failure.</exception>
    byte[] Transmit(byte[] command);
}
