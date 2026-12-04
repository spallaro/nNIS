/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

namespace nNIS;

/// <summary>The base of every exception nNIS throws.</summary>
public class NisReaderException : Exception
{
    /// <summary>Creates the exception with a message.</summary>
    public NisReaderException(string message) : base(message)
    {
    }

    /// <summary>Creates the exception with a message and the exception that caused it.</summary>
    public NisReaderException(string message, Exception? innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// No PC/SC reader is connected, the reader asked for is not there, or the smart card service is not running
/// (Windows stops it when no reader is connected).
/// </summary>
public class NoReaderException : NisReaderException
{
    /// <summary>Creates the exception with a message.</summary>
    public NoReaderException(string message) : base(message)
    {
    }

    /// <summary>Creates the exception with a message and the exception that caused it.</summary>
    public NoReaderException(string message, Exception? innerException) : base(message, innerException)
    {
    }
}

/// <summary>The card left the reader, or was reset, before the reading was complete.</summary>
public class CardRemovedException : NisReaderException
{
    /// <summary>Creates the exception with a message.</summary>
    public CardRemovedException(string message) : base(message)
    {
    }

    /// <summary>Creates the exception with a message and the exception that caused it.</summary>
    public CardRemovedException(string message, Exception? innerException) : base(message, innerException)
    {
    }
}

/// <summary>The card answered a command with an error status word.</summary>
public class CardCommandException : NisReaderException
{
    /// <summary>Creates the exception for the exchange that failed.</summary>
    public CardCommandException(string message, ApduExchange exchange) : base(message)
    {
        Exchange = exchange;
    }

    /// <summary>The command and the response with the error status word.</summary>
    public ApduExchange Exchange { get; }

    /// <summary>The error status word, <c>SW1 SW2</c> as one number.</summary>
    public ushort StatusWord => Exchange.StatusWord;
}

/// <summary>The card is not a CIE: it doesn't have the IAS application, nor the CIE application.</summary>
public class NotACieException : NisReaderException
{
    /// <summary>Creates the exception with a message and the exception that caused it.</summary>
    public NotACieException(string message, Exception? innerException) : base(message, innerException)
    {
    }
}

/// <summary>EF.ID_Servizi was read, but its content is not 12 ASCII digits.</summary>
public class InvalidNisException : NisReaderException
{
    /// <summary>Creates the exception with a message and the bytes read.</summary>
    public InvalidNisException(string message, byte[] content) : base(message)
    {
        Content = content;
    }

    /// <summary>The bytes read from the file.</summary>
    public byte[] Content { get; }
}
