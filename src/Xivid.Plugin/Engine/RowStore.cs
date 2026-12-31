// Adapted on 2026-12-29 from FFXIV-Spanish-Patcher v0.7.5, src/FFXIVSpanishPatcher.Plugin/Engine/RowStore.cs
// (https://github.com/JadeArkadian/FFXIV-Spanish-Patcher).
// Copyright (C) 2027 Jade Arkadian and contributors. SPDX-License-Identifier: AGPL-3.0-only
// Changes: rewritten around single lines that can be switched and replaced; no search index; a line is only
// used where the game's text is exactly the expected one; every row is checked before it is copied.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Xivid.Packs;

namespace Xivid.Engine;

/// <summary>The game's own allocator: a row's block must come from it, because the game frees it.</summary>
internal interface IGameHeap
{
    nint Allocate(int size);

    void Free(nint block);
}

/// <summary>
/// The loaded rows that have a line. Each gets a larger block that holds both texts, so switching
/// rewrites one number per line and no pointer the game may still hold is ever left dangling.
/// Not thread safe: <see cref="LoadedRows"/> holds the lock.
/// </summary>
internal sealed unsafe class RowStore(IGameHeap heap)
{
    // A text cell holds the distance to its text in the low bits and the game's hash of it in the top byte.
    // The game reads 24 bits, the Evercold benchmark 23. No row comes near 8 MB, so 23 suit both.
    private const int DistanceMask = 0x7FFFFF;

    private struct Cell
    {
        public uint Original;
        public uint Replacement;
        public Line Line;
        public bool Shown;
    }

    private sealed record Entry(string Sheet, uint RowId, int FixedSize, ushort[] TextColumns, nint Block, int Added, Cell[] Cells);

    private readonly Dictionary<nint, Entry> _rows = [];

    /// <summary>Memory the replacements take in the rows held now.</summary>
    public long AddedBytes { get; private set; }

    /// <summary>
    /// Whether this row is held. A row that no longer points at our block was freed and its address used
    /// again: it is dropped without being touched.
    /// </summary>
    public bool Holds(nint row)
    {
        if (!_rows.TryGetValue(row, out var entry))
        {
            return false;
        }

        if (*(nint*)row == entry.Block)
        {
            return true;
        }

        Drop(row, entry);
        return false;
    }

    /// <param name="row">The game's row: its first field points at the row's block.</param>
    /// <param name="fixedSize">Size of the block's first part, where the text cells are.</param>
    /// <param name="textColumns">Offset of every text cell of the sheet, translated or not.</param>
    /// <param name="releaseOld">
    /// Only for a row the game has not used yet. Elsewhere the game may hold pointers into the old block,
    /// which is then left allocated.
    /// </param>
    /// <returns>Whether the row now shows any replacement.</returns>
    public bool Adopt(nint row, string sheet, uint rowId, int fixedSize, ushort[] textColumns, Line[] lines, bool releaseOld)
    {
        var data = *(byte**)row;
        if (!SafeMemory.Readable((nint)data, fixedSize))
        {
            return false;
        }

        // The part of the block in use: the fixed data and every text it points to.
        var used = fixedSize;
        foreach (var column in textColumns)
        {
            if (column + sizeof(uint) > fixedSize || SafeMemory.TextLength(TextAt(data + column)) is not { } length)
            {
                return false;
            }

            used = Math.Max(used, (int)(TextAt(data + column) - data) + length + 1);
        }

        var usable = new List<Line>(lines.Length);
        var added = 0;
        foreach (var line in lines)
        {
            line.Differs = !textColumns.Contains((ushort)line.Offset) || !Read(TextAt(data + line.Offset)).SequenceEqual(line.Original);
            if (!line.Differs)
            {
                usable.Add(line);
                added += line.Replacement.Length + 1;
            }
        }

        if (usable.Count == 0 || used + added > DistanceMask)
        {
            return false;
        }

        var block = (byte*)heap.Allocate(used + added);
        if (block == null)
        {
            return false;
        }

        Buffer.MemoryCopy(data, block, used + added, used);
        var cells = new Cell[usable.Count];
        var position = used;
        for (var i = 0; i < cells.Length; i++)
        {
            var line = usable[i];
            line.Replacement.CopyTo(new Span<byte>(block + position, line.Replacement.Length));
            block[position + line.Replacement.Length] = 0;
            cells[i] = new Cell
            {
                Original = *(uint*)(block + line.Offset),
                Replacement = (uint)(position - line.Offset) | ((uint)GameHash(line.Replacement) << 24),
                Line = line,
            };
            Show(ref cells[i], (nint)block, true);
            position += line.Replacement.Length + 1;
        }

        _rows[row] = new Entry(sheet, rowId, fixedSize, textColumns, (nint)block, added, cells);
        AddedBytes += added;

        // Last, once the block is whole: another thread may read the row at any time.
        Volatile.Write(ref *(nint*)row, (nint)block);
        if (releaseOld)
        {
            heap.Free((nint)data);
        }

        return true;
    }

    /// <summary>Must run before the game frees the row's block.</summary>
    public void Forget(nint row)
    {
        if (_rows.TryGetValue(row, out var entry))
        {
            Drop(row, entry);
        }
    }

    /// <summary>Brings every row held in line with what is switched on now: shown, hidden or with a new text.</summary>
    public void Apply(LineIndex index)
    {
        foreach (var (row, entry) in Live())
        {
            var lines = index.Sheet(entry.Sheet)?.GetValueOrDefault(entry.RowId) ?? [];
            if (ShowsAll(entry, lines))
            {
                continue;
            }

            var missing = lines.Count(line => !line.Differs);
            foreach (ref var cell in entry.Cells.AsSpan())
            {
                Show(ref cell, entry.Block, false);
                var held = cell.Line;
                if (Array.Find(lines, line => line.Offset == held.Offset && line.Replacement.AsSpan().SequenceEqual(held.Replacement)) is { } line)
                {
                    cell.Line = line;
                    Show(ref cell, entry.Block, true);
                    missing--;
                }
            }

            if (missing <= 0)
            {
                continue;
            }

            // A text this block does not have needs a new block, made from the game's. The game may still
            // hold pointers into this one, so it stays allocated.
            foreach (ref var cell in entry.Cells.AsSpan())
            {
                Show(ref cell, entry.Block, false);
            }

            Drop(row, entry);
            Adopt(row, entry.Sheet, entry.RowId, entry.FixedSize, entry.TextColumns, lines, releaseOld: false);
        }
    }

    /// <summary>Whether a row shows these lines already. A click on a switch leaves most rows as they are.</summary>
    private static bool ShowsAll(Entry entry, Line[] lines)
    {
        var usable = 0;
        foreach (var line in lines)
        {
            usable += line.Differs ? 0 : 1;
        }

        foreach (ref readonly var cell in entry.Cells.AsSpan())
        {
            if (!cell.Shown || Array.IndexOf(lines, cell.Line) < 0)
            {
                return false;
            }
        }

        return usable == entry.Cells.Length;
    }

    /// <summary>Gives every row its own text back and lets go of them. The game frees the blocks as usual.</summary>
    public void Release()
    {
        foreach (var (row, entry) in Live())
        {
            foreach (ref var cell in entry.Cells.AsSpan())
            {
                Show(ref cell, entry.Block, false);
            }

            Drop(row, entry);
        }
    }

    /// <summary>The rows that still point at our block. The others are dropped without being touched.</summary>
    private List<KeyValuePair<nint, Entry>> Live()
    {
        SafeMemory.Forget();
        List<KeyValuePair<nint, Entry>> live = new(_rows.Count);
        foreach (var held in _rows.ToArray())
        {
            if (SafeMemory.Readable(held.Key, sizeof(nint)) && *(nint*)held.Key == held.Value.Block)
            {
                live.Add(held);
            }
            else
            {
                Drop(held.Key, held.Value);
            }
        }

        return live;
    }

    private void Drop(nint row, Entry entry)
    {
        _rows.Remove(row);
        AddedBytes -= entry.Added;
        foreach (ref var cell in entry.Cells.AsSpan())
        {
            if (cell.Shown)
            {
                cell.Shown = false;
                cell.Line.InUse--;
            }
        }
    }

    private static void Show(ref Cell cell, nint block, bool replaced)
    {
        if (cell.Shown == replaced)
        {
            return;
        }

        Volatile.Write(ref *(uint*)(block + cell.Line.Offset), replaced ? cell.Replacement : cell.Original);
        cell.Shown = replaced;
        cell.Line.InUse += replaced ? 1 : -1;
    }

    private static byte* TextAt(byte* cell) => cell + (*(uint*)cell & DistanceMask);

    private static ReadOnlySpan<byte> Read(byte* text) => MemoryMarshal.CreateReadOnlySpanFromNullTerminated(text);

    /// <summary>The 8-bit summary of a text that the game keeps in the top byte of its cell.</summary>
    internal static byte GameHash(ReadOnlySpan<byte> text)
    {
        byte hash = 0;
        foreach (var value in text)
        {
            hash = (byte)((hash << 1) ^ value);
        }

        return hash;
    }
}
