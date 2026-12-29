// Adapted on 2026-12-29 from FFXIV-Spanish-Patcher v0.7.5, src/FFXIVSpanishPatcher.Plugin/Engine/SafeMemory.cs
// (https://github.com/JadeArkadian/FFXIV-Spanish-Patcher).
// Copyright (C) 2027 Jade Arkadian and contributors. SPDX-License-Identifier: AGPL-3.0-only
// Changes: keeps only the readability checks; measures a text instead of copying it.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using FFXIVClientStructs.FFXIV.Common.Component.Excel;

namespace Xivid.Engine;

/// <summary>Asks Windows whether memory can be read, before following a pointer that may be wrong.</summary>
internal static unsafe partial class SafeMemory
{
    private const uint Committed = 0x1000;
    private const uint ReadableAccess = 0x02 | 0x04 | 0x08 | 0x20 | 0x40 | 0x80;
    private const uint Guard = 0x100;

    // The user-mode range of a Windows x64 process.
    private const long LowestAddress = 0x10000;
    private const long HighestAddress = 0x7FFF_FFFF_FFFF;

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryInfo
    {
        public nint BaseAddress;
        public nint AllocationBase;
        public uint AllocationProtect;
        public ushort PartitionId;
        public nint RegionSize;
        public uint State;
        public uint Protect;
        public uint Type;
    }

    [LibraryImport("kernel32.dll")]
    private static partial nint VirtualQuery(nint address, out MemoryInfo info, nint length);

    // Regions this thread already asked about. They count until the next Forget, on any thread.
    [ThreadStatic]
    private static List<(nint Start, nint End)>? _regions;

    [ThreadStatic]
    private static int _regionsGeneration;

    private static int _generation;

    /// <summary>Asks again from now on: the game may have freed what was readable before.</summary>
    public static void Forget() => Interlocked.Increment(ref _generation);

    public static bool Readable(nint address, int size)
    {
        if (address < LowestAddress || address > HighestAddress - size)
        {
            return false;
        }

        var at = address;
        while (at < address + size)
        {
            if (ReadableRegionEnd(at) is not { } end)
            {
                return false;
            }

            at = end;
        }

        return true;
    }

    /// <summary>Length of the text at this address, or null when it cannot be read to its end.</summary>
    public static int? TextLength(byte* text, int max = 0x100000)
    {
        if (!Readable((nint)text, 1) || ReadableRegionEnd((nint)text) is not { } end)
        {
            return null;
        }

        var length = new ReadOnlySpan<byte>(text, (int)Math.Min(max, end - (nint)text)).IndexOf((byte)0);
        return length < 0 ? null : length;
    }

    /// <summary>Whether this looks like one of the game's sheets: readable, with a short plain name.</summary>
    public static bool IsSheet(ExcelSheet* sheet)
        => Readable((nint)sheet, sizeof(ExcelSheet))
            && TextLength(sheet->SheetNameVar.SheetNamePtr.Value, 64) is > 0 and var length
            && new ReadOnlySpan<byte>(sheet->SheetNameVar.SheetNamePtr.Value, length).IndexOfAnyExceptInRange((byte)0x20, (byte)0x7E) < 0;

    private static nint? ReadableRegionEnd(nint address)
    {
        var regions = _regions ??= [];
        var generation = Volatile.Read(ref _generation);
        if (_regionsGeneration != generation)
        {
            regions.Clear();
            _regionsGeneration = generation;
        }

        foreach (var (start, end) in regions)
        {
            if (address >= start && address < end)
            {
                return end;
            }
        }

        if (VirtualQuery(address, out var info, sizeof(MemoryInfo)) == 0
            || info.State != Committed || (info.Protect & ReadableAccess) == 0 || (info.Protect & Guard) != 0)
        {
            return null;
        }

        if (regions.Count >= 64)
        {
            regions.RemoveAt(0);
        }

        regions.Add((info.BaseAddress, info.BaseAddress + info.RegionSize));
        return info.BaseAddress + info.RegionSize;
    }
}
