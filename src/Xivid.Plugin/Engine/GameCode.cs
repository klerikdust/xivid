// Adapted on 2026-12-29 from FFXIV-Spanish-Patcher v0.7.5, src/FFXIVSpanishPatcher.Plugin/Engine/GameCode.cs
// (https://github.com/JadeArkadian/FFXIV-Spanish-Patcher).
// Copyright (C) 2027 Jade Arkadian and contributors. SPDX-License-Identifier: AGPL-3.0-only
// Changes: keeps only what is needed to follow the game's text rows; everything is found in one call.

using System;
using System.Buffers.Binary;
using System.Linq;
using Dalamud.Plugin.Services;

namespace Xivid.Engine;

/// <summary>Where the running game keeps what the engine needs.</summary>
internal sealed record GameLayout(
    nint StoreTable, nint StoreRing, nint Clear, nint Allocator, GameCode.TableLayout Table, GameCode.SheetListLayout Sheets);

/// <summary>
/// Everything read from the game's own code: four functions found by their byte pattern, and the memory
/// layouts read from their instructions. A patch that changes one of them is noticed here, before
/// anything in the game is touched.
/// </summary>
internal static unsafe class GameCode
{
    // Field offsets are wildcards, so a patch that only moves a field still finds the function.
    public const string StoreTable = "48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 20 44 8B 49 ?? 33 C0 49 8B F0 48 8B FA";
    public const string StoreRing = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 48 89 7C 24 20 41 54 41 56 41 57 48 83 EC 20 48 8B 59 ?? 48 8D 41 ?? 45 33 F6";
    public const string Clear = "40 56 48 83 EC 20 0F B6 01";

    /// <summary>ExcelModule's lookup of the n-th loaded sheet.</summary>
    public const string SheetList = "4C 8D 91 ?? ?? ?? ?? 33 C9 4D 8D 42 ??";

    /// <summary>Virtual functions of the allocator that <see cref="Clear"/> frees rows with.</summary>
    public const int AllocateSlot = 1;

    public const int FreeSlot = 2;

    /// <summary>How many bytes from a function's start its layout is read from.</summary>
    public const int Window = 0x100;

    /// <summary>Only reads. Throws when any of it is not as expected. Takes a while: not for the framework thread.</summary>
    public static GameLayout Find(ISigScanner scanner)
    {
        nint Single(string pattern) => scanner.ScanAllText(pattern) is [var address]
            ? address
            : throw new InvalidOperationException("The game's code changed, probably with a patch. Nothing was touched, and xivid needs an update.");

        var (storeTable, storeRing, clear) = (Single(StoreTable), Single(StoreRing), Single(Clear));
        if (ReadTableLayout(CodeAt(storeTable)) is not { } table
            || ReadSheetListLayout(CodeAt(Single(SheetList))) is not { } sheets
            || ReadAllocatorLoad(CodeAt(clear)) is not { } offset)
        {
            throw new InvalidOperationException("The game's memory layout changed, probably with a patch. Nothing was touched, and xivid needs an update.");
        }

        var load = clear + offset;
        return new GameLayout(storeTable, storeRing, clear, load + 7 + *(int*)(load + 3), table, sheets);
    }

    private static ReadOnlySpan<byte> CodeAt(nint address) => new((void*)address, Window);

    /// <summary>Where a table of rows keeps its pages and rows, read from the table's own StoreRow.</summary>
    internal readonly record struct TableLayout(int Blocks, int Pages, int PageSize, int Used, int Slots, int SlotDescriptor, int SlotRow)
    {
        public const int SlotSize = 5 * 8;
    }

    internal static TableLayout? ReadTableLayout(ReadOnlySpan<byte> code)
        => FindOnce(code, "44 8B 49 ??") is { } blocks                                          // mov r9d,[rcx+blocks]
            && FindOnce(code, "4C 8B 59 ??") is { } pages                                       // mov r11,[rcx+pages]
            && FindOnce(code, "48 69 D9 ?? ?? ?? ??") is { } pageSize                           // imul rbx,rcx,pageSize
            && FindOnce(code, "8B 43 ?? 48 8D 0C 80 48 8B 43 ?? 48 8D 49 ??") is { } slots     // used, slots, descriptor
            && FindOnce(code, "48 89 74 C8 ??") is { } row                                      // mov [rax+rcx*8+row],rsi
            ? new TableLayout(code[blocks + 3], code[pages + 3], BinaryPrimitives.ReadInt32LittleEndian(code[(pageSize + 3)..]),
                code[slots + 2], code[slots + 10], code[slots + 14] * 8, code[row + 4])
            : null;

    /// <summary>
    /// Where ExcelModule keeps the loaded sheets: <see cref="Buckets"/> lists of <see cref="Stride"/> bytes,
    /// each with its first sheet at <see cref="First"/> and its length at <see cref="Count"/>.
    /// </summary>
    internal readonly record struct SheetListLayout(int Lists, int Buckets, int Stride, int First, int Count);

    internal static SheetListLayout? ReadSheetListLayout(ReadOnlySpan<byte> code)
        => FindOnce(code, SheetList) is { } lists
            && FindOnce(code, "49 83 C0 ?? 83 F9 ??") is { } loop                               // add r8,stride / cmp ecx,buckets
            && FindOnce(code, "4E 8B 44 11 ??") is { } first                                    // mov r8,[rcx+r10+first]
            ? new SheetListLayout(BinaryPrimitives.ReadInt32LittleEndian(code[(lists + 3)..]), code[loop + 6], code[loop + 3],
                code[first + 4], code[lists + 12])
            : null;

    /// <summary>
    /// Offset of the instruction in <see cref="Clear"/> that loads the allocator. Its last four bytes say where
    /// the allocator is.
    /// </summary>
    internal static int? ReadAllocatorLoad(ReadOnlySpan<byte> clear)
        => FindOnce(clear, "48 8B 0D ?? ?? ?? ?? 48 8B 01 FF 50 10");

    /// <summary>Where the only match of <paramref name="pattern"/> starts, or null when there is none or more than one.</summary>
    internal static int? FindOnce(ReadOnlySpan<byte> code, string pattern)
    {
        var bytes = pattern.Split(' ').Select(token => token == "??" ? -1 : Convert.ToInt32(token, 16)).ToArray();
        int? found = null;
        for (var i = 0; i + bytes.Length <= code.Length; i++)
        {
            var j = 0;
            while (j < bytes.Length && (bytes[j] < 0 || code[i + j] == bytes[j]))
            {
                j++;
            }

            if (j < bytes.Length)
            {
                continue;
            }

            if (found is not null)
            {
                return null;
            }

            found = i;
        }

        return found;
    }
}
