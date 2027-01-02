// Adapted on 2026-12-29 from FFXIV-Spanish-Patcher v0.7.5, src/FFXIVSpanishPatcher.Plugin/Engine/GameHooks.cs and
// GameHooks.Adoption.cs (https://github.com/JadeArkadian/FFXIV-Spanish-Patcher).
// Copyright (C) 2027 Jade Arkadian and contributors. SPDX-License-Identifier: AGPL-3.0-only
// Changes: split from the hooks; sheets without lines are skipped unread; the lines can change while the game runs;
// every row that is found by searching is checked; a search can stop and go on within a sheet.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Common.Component.Excel;
using FFXIVClientStructs.FFXIV.Component.Excel;
using Xivid.Packs;

namespace Xivid.Engine;

/// <summary>
/// Follows the game's rows while they are in memory: puts the replacements in as the game stores a row, lets go as
/// it frees one, and finds the rows that were there before. Nothing here runs when the game reads a text.
/// </summary>
internal sealed unsafe class LoadedRows(GameLayout layout, ExcelLanguage language, IGameHeap heap, IPluginLog log)
{
    // Beyond these the memory is not what the layout says: the search stops instead of reading on.
    private const int MaxSheets = 100_000;
    private const uint MaxBlocks = 4096;
    private const uint MaxSlots = 0x10000;
    private const uint MaxRingRows = 0x100000;

    // The game's own calls are checked fully until this many have passed. By then the layout is known to match.
    private const int CheckedCalls = 256;

    // Held rows follow the switches in groups of this size. In between, the game's other threads can store theirs.
    private const int RowsAtOnce = 32;

    /// <param name="Lines">The lines for this sheet, or null when none of them is switched on.</param>
    private sealed record KnownSheet(byte[] Name, string Key, SheetLines? Lines, ushort[] TextColumns);

    private readonly Lock _gate = new();
    private readonly RowStore _rows = new(heap);
    private readonly Dictionary<nint, KnownSheet> _sheets = [];
    private LineIndex _lines = LineIndex.Empty;
    private int _checkedCalls;
    private long _ticks;

    // Where the search goes on in the next frame, what this round of it has found, and when this frame's part ends.
    // The sheet is counted within its list, so the lists already done are not walked again in every frame.
    private int _nextList;
    private int _nextSheet;
    private int _nextRow;
    private int _foundThisRound;
    private long _deadline;

    /// <summary>Why no more rows are translated. Rows already translated keep working.</summary>
    public string? Failure { get; private set; }

    /// <summary>Whether <see cref="Search"/> has more to do: rows held before have to follow the switches, and others have to be found.</summary>
    public bool Searching { get; private set; }

    /// <summary>Time spent on rows as the game stored them.</summary>
    public TimeSpan TimeSpent => Stopwatch.GetElapsedTime(0, Interlocked.Read(ref _ticks));

    /// <inheritdoc cref="RowStore.AddedBytes"/>
    public long AddedBytes
    {
        get
        {
            lock (_gate)
            {
                return _rows.AddedBytes;
            }
        }
    }

    /// <summary>How many lines are shown in at least one row.</summary>
    public int LinesShown => _rows.LinesShown;

    /// <summary>
    /// From now on exactly these lines are shown in every row the game stores. The rows it has already follow during
    /// the next calls of <see cref="Search"/>, since there can be too many for one frame.
    /// </summary>
    public void Show(LineIndex lines)
    {
        lock (_gate)
        {
            _lines = lines;
            _sheets.Clear();
            _rows.StartChange();
            Searching = _rows.Changing || (lines.Count > 0 && Failure is null);
        }

        (_nextList, _nextSheet, _nextRow, _foundThisRound) = (0, 0, 0, 0);
    }

    /// <summary>Gives every row its own text back and lets go of all of them.</summary>
    public void Release()
    {
        lock (_gate)
        {
            _lines = LineIndex.Empty;
            _sheets.Clear();
            _rows.Release();
        }

        Searching = false;
    }

    /// <summary>Any thread, as the game stores a row it has just read. Never throws, since the game is the caller.</summary>
    public void Stored(uint* descriptor, nint row)
    {
        if (row == 0 || Failure is not null)
        {
            return;
        }

        var started = Stopwatch.GetTimestamp();
        try
        {
            if (_checkedCalls < CheckedCalls && Interlocked.Increment(ref _checkedCalls) <= CheckedCalls)
            {
                SafeMemory.Forget();
                if (!IsRow(descriptor, row))
                {
                    Unexpected("a row being stored");
                    return;
                }
            }

            lock (_gate)
            {
                // Any amount of time has passed since this thread's last row. During a search it is one frame at most.
                SafeMemory.Forget();
                Adopt(descriptor, row, releaseOld: true);
            }
        }
        catch (Exception exception)
        {
            Fail(exception);
        }

        Interlocked.Add(ref _ticks, Stopwatch.GetTimestamp() - started);
    }

    /// <summary>Any thread, right before the game frees a row's block. Never throws, since the game is the caller.</summary>
    public void Cleared(nint row)
    {
        try
        {
            lock (_gate)
            {
                _rows.Forget(row);
            }
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    /// <summary>
    /// Framework thread, once per frame while <see cref="Searching"/>: brings the rows held in line with the switches,
    /// then translates rows the game loaded before.
    /// Goes around until a whole round finds nothing new, since the game may reorder its lists between frames.
    /// </summary>
    public void Search(byte* excelModule, double budgetMs)
    {
        SafeMemory.Forget();
        _deadline = Stopwatch.GetTimestamp() + (long)(budgetMs / 1000 * Stopwatch.Frequency);
        try
        {
            while (_rows.Changing)
            {
                lock (_gate)
                {
                    _rows.Change(_lines, RowsAtOnce);
                }

                if (Stopwatch.GetTimestamp() > _deadline)
                {
                    return;
                }
            }

            if (_lines.Count > 0 && Failure is null)
            {
                Continue(excelModule + layout.Sheets.Lists);
            }
            else
            {
                Searching = false;
            }
        }
        catch (Exception exception)
        {
            Fail(exception);
            Searching = false;
        }

        Searching &= Failure is null;
    }

    private void Continue(byte* lists)
    {
        if (!SafeMemory.Readable((nint)lists, layout.Sheets.Buckets * layout.Sheets.Stride))
        {
            Unexpected("the list of loaded sheets");
            return;
        }

        for (; _nextList < layout.Sheets.Buckets; (_nextList, _nextSheet, _nextRow) = (_nextList + 1, 0, 0))
        {
            var list = lists + (_nextList * layout.Sheets.Stride);
            var sheet = *(ExcelSheet**)(list + layout.Sheets.First);
            var count = *(int*)(list + layout.Sheets.Count);
            if (count is < 0 or > MaxSheets)
            {
                Unexpected($"{count} loaded sheets");
                return;
            }

            for (var position = 0; position < count && sheet != null; position++)
            {
                if (!SafeMemory.Readable((nint)sheet, sizeof(ExcelSheet)))
                {
                    Unexpected("a loaded sheet");
                    return;
                }

                var next = sheet->Base.Next;
                if (position >= _nextSheet)
                {
                    if (!SearchSheet(sheet))
                    {
                        return;
                    }

                    (_nextSheet, _nextRow) = (position + 1, 0);
                    if (Stopwatch.GetTimestamp() > _deadline)
                    {
                        return;
                    }
                }

                sheet = next;
            }
        }

        Searching = _foundThisRound > 0;
        (_nextList, _foundThisRound) = (0, 0);
    }

    /// <returns>False when the search has to stop here: the time is up, or something is wrong.</returns>
    private bool SearchSheet(ExcelSheet* sheet)
    {
        var resolver = (byte*)sheet->RowResolver;
        if (resolver == null || !SafeMemory.IsSheet(sheet))
        {
            return true;
        }

        SheetLines? lines;
        lock (_gate)
        {
            lines = Known(sheet).Lines;
        }

        if (lines is null)
        {
            return true;
        }

        if (!SafeMemory.Readable((nint)resolver, sizeof(RingBufferExcelPageRowResolver)) || !SafeMemory.Readable(*(nint*)resolver, 4 * sizeof(nint)))
        {
            Unexpected("the rows of a sheet");
            return false;
        }

        // How a sheet keeps its rows is told by its own function for storing one, which is one of the two hooked.
        // Anything else is left alone.
        var store = (*(nint**)resolver)[3];
        if (store == layout.StoreTable)
        {
            return SearchTable(resolver, lines);
        }

        return store != layout.StoreRing || SearchRing((RingBufferExcelPageRowResolver*)resolver, lines);
    }

    private bool SearchTable(byte* resolver, SheetLines lines)
    {
        var blocks = *(uint*)(resolver + layout.Table.Blocks);
        var pages = *(byte**)(resolver + layout.Table.Pages);
        if (blocks > MaxBlocks || (blocks > 0 && !SafeMemory.Readable((nint)pages, (int)blocks * layout.Table.PageSize)))
        {
            Unexpected($"a table of {blocks} blocks");
            return false;
        }

        // Rows are counted across all pages, to go on at the same one in the next frame.
        var position = 0;
        for (var block = 0; block < blocks; block++)
        {
            var page = pages + (block * layout.Table.PageSize);
            var count = *(uint*)(page + layout.Table.Used);
            var slots = *(byte**)(page + layout.Table.Slots);
            if (count > MaxSlots || (count > 0 && !SafeMemory.Readable((nint)slots, (int)count * GameCode.TableLayout.SlotSize)))
            {
                Unexpected($"a page of {count} rows");
                return false;
            }

            for (var i = Math.Max(0, _nextRow - position); i < count; i++)
            {
                var slot = slots + (i * GameCode.TableLayout.SlotSize);
                if (!Found((uint*)(slot + layout.Table.SlotDescriptor), *(nint*)(slot + layout.Table.SlotRow), lines))
                {
                    _nextRow = position + i + 1;
                    return false;
                }
            }

            position += (int)count;
        }

        return true;
    }

    private bool SearchRing(RingBufferExcelPageRowResolver* ring, SheetLines lines)
    {
        var count = ring->RowsAllocated;
        if (count > MaxRingRows)
        {
            Unexpected($"a ring of {count} rows");
            return false;
        }

        // Going on starts at the first row again. That costs little: the game's largest ring holds 600 rows.
        var position = 0;
        for (var node = ring->First.Next; position < count && node != null; position++, node = node->LinkedList.Next)
        {
            if (!SafeMemory.Readable((nint)node, sizeof(RingBufferExcelPageRowResolver.RowWrapperList)))
            {
                Unexpected("a row in a ring");
                return false;
            }

            if (position >= _nextRow && !Found((uint*)&node->RowDescriptor, (nint)node->RowWrapper.Row, lines))
            {
                _nextRow = position + 1;
                return false;
            }
        }

        return true;
    }

    /// <returns>False when the search has to stop here: the time is up, or something is wrong.</returns>
    private bool Found(uint* descriptor, nint row, SheetLines lines)
    {
        if (row == 0 || !AnyOn(lines.Row(*descriptor), _lines.Switches))
        {
            return true;
        }

        if (!IsRow(descriptor, row))
        {
            Unexpected("a loaded row");
            return false;
        }

        lock (_gate)
        {
            // The game may have this row on screen, so its old block is left allocated.
            _foundThisRound += Adopt(descriptor, row, releaseOld: false) ? 1 : 0;
        }

        return Stopwatch.GetTimestamp() < _deadline;
    }

    private static bool AnyOn(ReadOnlySpan<Line> lines, Switches switches)
    {
        foreach (var line in lines)
        {
            if (switches.IsOn(line))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsRow(uint* descriptor, nint row)
        => SafeMemory.Readable((nint)descriptor, 8) && SafeMemory.Readable(row, sizeof(ExcelRow))
            && (((ExcelRow*)row)->Sheet == null || SafeMemory.IsSheet(((ExcelRow*)row)->Sheet));

    private bool Adopt(uint* descriptor, nint row, bool releaseOld)
    {
        var sheet = ((ExcelRow*)row)->Sheet;
        var data = (nint)((ExcelRow*)row)->Data;

        // Bit 0 marks a row without data. The memory layout is only known for files of version 3 and later, and
        // sheets with several rows per id are not translated.
        if (sheet == null || data == 0 || (data & 1) != 0 || sheet->Version < 3 || ((ExcelRowDescriptor*)descriptor)->SubRowCount != 0
            || (sheet->Language != ExcelLanguage.None && sheet->Language != language))
        {
            return false;
        }

        var known = Known(sheet);
        if (known.Lines is null)
        {
            return false;
        }

        var lines = known.Lines.Row(*descriptor);
        if (!AnyOn(lines, _lines.Switches) || _rows.Holds(row))
        {
            return false;
        }

        return _rows.Adopt(row, known.Key, *descriptor, (int)sheet->DataOffset, known.TextColumns, lines, _lines.Switches, releaseOld);
    }

    private KnownSheet Known(ExcelSheet* sheet)
    {
        // The game may free a sheet and use its address for another, so the name is compared every time.
        var name = MemoryMarshal.CreateReadOnlySpanFromNullTerminated(sheet->SheetNameVar.SheetNamePtr.Value);
        if (_sheets.TryGetValue((nint)sheet, out var known) && name.SequenceEqual(known.Name))
        {
            return known;
        }

        var key = Encoding.UTF8.GetString(name).ToLowerInvariant();
        var lines = _lines.Sheet(key) is { } all && all.AnyOn(_lines.Switches) ? all : null;
        List<ushort> columns = [];
        if (lines is not null)
        {
            foreach (var column in sheet->ColumnDefinitionSpan)
            {
                if (column.ColumnType == ExcelColumnType.String)
                {
                    columns.Add(column.Offset);
                }
            }
        }

        return _sheets[(nint)sheet] = new KnownSheet(name.ToArray(), key, lines, [.. columns]);
    }

    private void Unexpected(string what)
    {
        if (Failure is null)
        {
            Failure = $"The game's memory is not laid out as expected ({what}), probably after a patch. No more text is replaced.";
            log.Error(Failure);
        }
    }

    private void Fail(Exception exception)
    {
        Failure ??= $"Something went wrong ({exception.Message}). No more text is replaced.";
        log.Error(exception, "No more text is replaced.");
    }
}
