/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

#if !NET7_0_OR_GREATER

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace nNIS.Compat;

/// <summary>
/// The members of the newer base library that the code uses and the older targets lack, as extension members with
/// the same names, so that the code itself has no <c>#if</c> (as in nMRTD). Only compiled for .NET Framework and
/// .NET 6.
/// </summary>
internal static class NetFrameworkCompat
{
    extension(ObjectDisposedException)
    {
        /// <summary>See <c>ObjectDisposedException.ThrowIf</c> (.NET 7).</summary>
        public static void ThrowIf([DoesNotReturnIf(true)] bool condition, object instance)
        {
            if (condition)
            {
                throw new ObjectDisposedException(instance.GetType().FullName);
            }
        }
    }

#if NETFRAMEWORK
    extension(ArgumentNullException)
    {
        /// <summary>See <c>ArgumentNullException.ThrowIfNull</c> (.NET 6).</summary>
        public static void ThrowIfNull([NotNull] object? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
        {
            if (argument is null)
            {
                throw new ArgumentNullException(paramName);
            }
        }
    }
#endif
}

#endif
