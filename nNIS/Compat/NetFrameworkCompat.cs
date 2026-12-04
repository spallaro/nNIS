/*
 * nNIS - Reads the NIS of the Italian electronic identity card (CIE 3.0).
 *
 * Copyright (C) Sebastiano Pallaro.
 *
 * SPDX-License-Identifier: MIT
 */

#if NETFRAMEWORK

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace nNIS.Compat;

/// <summary>
/// The members of the .NET 6+ base library that the code uses and .NET Framework 4.6.2/4.7.2 lacks, as extension
/// members with the same names, so that the code itself has no <c>#if</c> (as in nMRTD). Only compiled for
/// .NET Framework.
/// </summary>
internal static class NetFrameworkCompat
{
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
}

#endif
