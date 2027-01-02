// Adapted on 2026-12-29 from FFXIV-Spanish-Patcher v0.7.5, src/FFXIVSpanishPatcher.Plugin/Engine/SafeMemory.cs
// (https://github.com/JadeArkadian/FFXIV-Spanish-Patcher).
// Copyright (C) 2027 Jade Arkadian and contributors. SPDX-License-Identifier: AGPL-3.0-only
// Changes: keeps only the readability checks; asks page by page, at a cost that does not grow with the size of the
// game's heap; measures a text instead of copying it.

using System;
using System.Runtime.InteropServices;
using System.Threading;
using FFXIVClientStructs.FFXIV.Common.Component.Excel;

namespace Xivid.Engine;

/// <summary>Asks Windows whether memory can be read, before following a pointer that may be wrong.</summary>
internal static unsafe partial class SafeMemory
{
    private const int PageSize = 0x1000;

    // A power of two. Each page has one place, so looking one up costs the same however many are known.
    private const int KnownPages = 2048;

    // The user-mode range of a Windows x64 process.
    private const long LowestAddress = 0x10000;
    private const long HighestAddress = 0x7FFF_FFFF_FFFF;

    // VirtualQuery would answer for a whole region at once, but it walks every page of it first: 10 ms for 1 GB in use.
    // Reading one byte takes 1 to 10 us, wherever the page is, and fails without an exception.
    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ReadProcessMemory(nint process, nint address, out byte buffer, nint size, nint read);

    private const nint ThisProcess = -1;

    // Pages this thread already read from. They count until the next Forget, on any thread: the low bits of each, which
    // are 0 in an address, hold the generation it was read in. So forgetting costs nothing until these bits run out.
    [ThreadStatic]
    private static nint[]? _pages;

    [ThreadStatic]
    private static uint _pagesGeneration;

    private static uint _generation;

    /// <summary>Asks again from now on: the game may have freed what was readable before.</summary>
    public static void Forget() => Interlocked.Increment(ref _generation);

    public static bool Readable(nint address, int size)
    {
        if (address < LowestAddress || address > HighestAddress - size)
        {
            return false;
        }

        for (var page = address & -PageSize; page < address + size; page += PageSize)
        {
            if (!ReadablePage(page))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Length of the text at this address, or null when it cannot be read to its end.</summary>
    public static int? TextLength(byte* text, int max = 0x100000)
    {
        for (var length = 0; length < max;)
        {
            var at = text + length;
            if (!Readable((nint)at, 1))
            {
                return null;
            }

            var onThisPage = Math.Min(max - length, PageSize - (int)((nint)at & (PageSize - 1)));
            var end = new ReadOnlySpan<byte>(at, onThisPage).IndexOf((byte)0);
            if (end >= 0)
            {
                return length + end;
            }

            length += onThisPage;
        }

        return null;
    }

    /// <summary>Whether this looks like one of the game's sheets: readable, with a short plain name.</summary>
    public static bool IsSheet(ExcelSheet* sheet)
        => Readable((nint)sheet, sizeof(ExcelSheet))
            && TextLength(sheet->SheetNameVar.SheetNamePtr.Value, 64) is > 0 and var length
            && new ReadOnlySpan<byte>(sheet->SheetNameVar.SheetNamePtr.Value, length).IndexOfAnyExceptInRange((byte)0x20, (byte)0x7E) < 0;

    private static bool ReadablePage(nint page)
    {
        var pages = _pages ??= new nint[KnownPages];
        var generation = Volatile.Read(ref _generation);
        if (_pagesGeneration / PageSize != generation / PageSize)
        {
            Array.Clear(pages);
        }

        _pagesGeneration = generation;
        var read = page | (nint)(generation & (PageSize - 1));
        ref var known = ref pages[(int)(page / PageSize) & (KnownPages - 1)];
        if (known == read)
        {
            return true;
        }

        if (!ReadProcessMemory(ThisProcess, page, out _, 1, 0))
        {
            return false;
        }

        known = read;
        return true;
    }
}
