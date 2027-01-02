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

        /// <summary>The line is not among the present ones, such as after its pack was switched off. It may come back.</summary>
        public bool Gone;
    }

    private sealed record Entry(string Sheet, uint RowId, int FixedSize, ushort[] TextColumns, nint Block, int Added, Cell[] Cells);

    // Roomy from the start: growing takes a while, and it would happen in the middle of a frame.
    private readonly Dictionary<nint, Entry> _rows = new(1 << 15);

    // For the row being adopted. One list for all of them, since each new object is garbage a frame later.
    private readonly List<Line> _usable = [];

    // The rows that were held when the lines last changed, and how many of them are in line with that by now.
    private nint[] _changing = [];
    private int _changed;

    /// <summary>Memory the replacements take in the rows held now.</summary>
    public long AddedBytes { get; private set; }

    /// <summary>How many lines are shown in at least one row.</summary>
    public int LinesShown { get; private set; }

    /// <summary>Whether <see cref="Change"/> has rows left.</summary>
    public bool Changing => _changed < _changing.Length;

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
    /// <param name="lines">All lines of the row. Those switched off are put in too, so that a switch needs no new block.</param>
    /// <returns>Whether the row now shows any replacement.</returns>
    public bool Adopt(nint row, string sheet, uint rowId, int fixedSize, ushort[] textColumns, ReadOnlySpan<Line> lines, Switches switches, bool releaseOld)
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

        var usable = _usable;
        usable.Clear();
        var added = 0;
        var anyOn = false;
        foreach (var line in lines)
        {
            line.Differs = !textColumns.Contains(line.Offset) || !Read(TextAt(data + line.Offset)).SequenceEqual(line.Original);
            if (!line.Differs)
            {
                usable.Add(line);
                added += line.Replacement.Length + 1;
                anyOn |= switches.IsOn(line);
            }
        }

        if (!anyOn || used + added > DistanceMask)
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
            Show(ref cells[i], (nint)block, switches.IsOn(line));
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

    /// <summary>From now on other lines or switches hold. <see cref="Change"/> brings the rows held in line with them.</summary>
    public void StartChange()
    {
        _changing = [.. _rows.Keys];
        _changed = 0;
    }

    /// <summary>Brings some of the rows held in line with what is switched on now: shown, hidden or with a new text.</summary>
    public void Change(LineIndex index, int rows)
    {
        for (; rows > 0 && Changing; rows--)
        {
            var row = _changing[_changed++];
            if (!_rows.TryGetValue(row, out var entry) || !IsLive(row, entry))
            {
                continue;
            }

            if (ReferenceEquals(index, LineIndex.Empty))
            {
                LetGo(row, entry);
            }
            else
            {
                Change(row, entry, index.Sheet(entry.Sheet) is { } sheet ? sheet.Row(entry.RowId) : [], index.Switches);
            }
        }

        if (!Changing)
        {
            (_changing, _changed) = ([], 0);
        }
    }

    private void Change(nint row, Entry entry, ReadOnlySpan<Line> lines, Switches switches)
    {
        // Another index has other objects for the same lines, and maybe other texts.
        if (!HoldsAll(entry, lines))
        {
            var missing = 0;
            foreach (var line in lines)
            {
                missing += line.Differs ? 0 : 1;
            }

            foreach (ref var cell in entry.Cells.AsSpan())
            {
                Show(ref cell, entry.Block, false);
                var line = SameText(lines, cell.Line);
                cell.Gone = line is null;
                cell.Line = line ?? cell.Line;
                missing -= line is null ? 0 : 1;
            }

            // A text this block does not have needs a new block, made from the game's. The game may still hold
            // pointers into this one, so it stays allocated.
            if (missing > 0)
            {
                Drop(row, entry);
                Adopt(row, entry.Sheet, entry.RowId, entry.FixedSize, entry.TextColumns, lines, switches, releaseOld: false);
                return;
            }
        }

        foreach (ref var cell in entry.Cells.AsSpan())
        {
            Show(ref cell, entry.Block, !cell.Gone && switches.IsOn(cell.Line));
        }
    }

    /// <summary>Whether a row was made from exactly these lines. True for all of them after a click on a switch.</summary>
    private static bool HoldsAll(Entry entry, ReadOnlySpan<Line> lines)
    {
        var usable = 0;
        foreach (var line in lines)
        {
            usable += line.Differs ? 0 : 1;
        }

        foreach (ref readonly var cell in entry.Cells.AsSpan())
        {
            if (cell.Gone || !Contains(lines, cell.Line))
            {
                return false;
            }
        }

        return usable == entry.Cells.Length;
    }

    private static bool Contains(ReadOnlySpan<Line> lines, Line sought)
    {
        foreach (var line in lines)
        {
            if (ReferenceEquals(line, sought))
            {
                return true;
            }
        }

        return false;
    }

    private static Line? SameText(ReadOnlySpan<Line> lines, Line sought)
    {
        foreach (var line in lines)
        {
            if (line.Offset == sought.Offset && line.Replacement.SequenceEqual(sought.Replacement))
            {
                return line;
            }
        }

        return null;
    }

    /// <summary>Gives every row its own text back and lets go of them. The game frees the blocks as usual.</summary>
    public void Release()
    {
        SafeMemory.Forget();
        foreach (var (row, entry) in _rows.ToArray())
        {
            if (IsLive(row, entry))
            {
                LetGo(row, entry);
            }
        }

        (_changing, _changed) = ([], 0);
    }

    private void LetGo(nint row, Entry entry)
    {
        foreach (ref var cell in entry.Cells.AsSpan())
        {
            Show(ref cell, entry.Block, false);
        }

        Drop(row, entry);
    }

    /// <summary>Whether a row still points at our block. If not, it is dropped without being touched.</summary>
    private bool IsLive(nint row, Entry entry)
    {
        if (SafeMemory.Readable(row, sizeof(nint)) && *(nint*)row == entry.Block)
        {
            return true;
        }

        Drop(row, entry);
        return false;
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
                Count(cell.Line, -1);
            }
        }
    }

    private void Show(ref Cell cell, nint block, bool replaced)
    {
        if (cell.Shown == replaced)
        {
            return;
        }

        Volatile.Write(ref *(uint*)(block + cell.Line.Offset), replaced ? cell.Replacement : cell.Original);
        cell.Shown = replaced;
        Count(cell.Line, replaced ? 1 : -1);
    }

    private void Count(Line line, int rows)
    {
        var before = line.InUse;
        line.InUse += rows;
        LinesShown += (line.InUse > 0 ? 1 : 0) - (before > 0 ? 1 : 0);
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
