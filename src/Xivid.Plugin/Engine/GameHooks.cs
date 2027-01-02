// Adapted on 2026-12-29 from FFXIV-Spanish-Patcher v0.7.5, src/FFXIVSpanishPatcher.Plugin/Engine/GameHooks.cs
// (https://github.com/JadeArkadian/FFXIV-Spanish-Patcher).
// Copyright (C) 2027 Jade Arkadian and contributors. SPDX-License-Identifier: AGPL-3.0-only
// Changes: keeps only the three hooks on storing and freeing a row; they are off while nothing is shown.

using System;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.Framework;
using FFXIVClientStructs.FFXIV.Common.Component.Excel;
using Xivid.Packs;

namespace Xivid.Engine;

/// <summary>Connects <see cref="LoadedRows"/> to the running game. While nothing is shown, none of this runs.</summary>
internal sealed unsafe class GameHooks : IGameHeap, IDisposable
{
    private const double SearchBudgetMs = 2;

    private delegate byte StoreRowDelegate(nint resolver, uint* descriptor, nint row);

    private delegate void ClearDelegate(nint row);

    private readonly nint* _allocator;
    private readonly Hook<StoreRowDelegate> _storeTable;
    private readonly Hook<StoreRowDelegate> _storeRing;
    private readonly Hook<ClearDelegate> _clear;
    private bool _showing;

    public GameHooks(GameLayout layout, ExcelLanguage language, IGameInteropProvider interop, IPluginLog log)
    {
        _allocator = (nint*)layout.Allocator;
        Rows = new LoadedRows(layout, language, this, log);
        _storeTable = interop.HookFromAddress<StoreRowDelegate>(layout.StoreTable, StoreTable);
        _storeRing = interop.HookFromAddress<StoreRowDelegate>(layout.StoreRing, StoreRing);
        _clear = interop.HookFromAddress<ClearDelegate>(layout.Clear, Clear);
    }

    public LoadedRows Rows { get; }

    /// <summary>
    /// Framework thread. With no lines, the rows get their own text back during the next calls of <see cref="Search"/>,
    /// and then the hooks are switched off.
    /// </summary>
    public void Show(LineIndex lines)
    {
        _showing = lines.Count > 0;
        if (_showing)
        {
            // Clear first: a row must never be held without its release being watched.
            _clear.Enable();
            _storeTable.Enable();
            _storeRing.Enable();
        }

        Rows.Show(lines);
        StopIfDone();
    }

    /// <summary>Framework thread, once per frame while <see cref="LoadedRows.Searching"/>.</summary>
    public void Search()
    {
        var framework = Framework.Instance();
        if (framework != null && framework->ExdModule != null && framework->ExdModule->ExcelModule != null)
        {
            Rows.Search((byte*)framework->ExdModule->ExcelModule, SearchBudgetMs);
            StopIfDone();
        }
    }

    private void StopIfDone()
    {
        if (!_showing && !Rows.Searching)
        {
            Stop();
        }
    }

    private void Stop()
    {
        _storeTable.Disable();
        _storeRing.Disable();
        Rows.Release();
        _clear.Disable();
    }

    public nint Allocate(int size)
    {
        var allocator = *_allocator;
        return ((delegate* unmanaged<nint, nint, nint, nint>)(*(nint**)allocator)[GameCode.AllocateSlot])(allocator, size, 0);
    }

    public void Free(nint block)
    {
        var allocator = *_allocator;
        ((delegate* unmanaged<nint, nint, void>)(*(nint**)allocator)[GameCode.FreeSlot])(allocator, block);
    }

    /// <summary>Framework thread.</summary>
    public void Dispose()
    {
        Stop();
        _storeTable.Dispose();
        _storeRing.Dispose();
        _clear.Dispose();
    }

    // The game calls these on any thread, and a call may still be in here while the plugin unloads.
    // OriginalDisposeSafe reaches the game's function even then.
    private byte StoreTable(nint resolver, uint* descriptor, nint row)
    {
        Rows.Stored(descriptor, row);
        return _storeTable.OriginalDisposeSafe(resolver, descriptor, row);
    }

    private byte StoreRing(nint resolver, uint* descriptor, nint row)
    {
        Rows.Stored(descriptor, row);
        return _storeRing.OriginalDisposeSafe(resolver, descriptor, row);
    }

    private void Clear(nint row)
    {
        Rows.Cleared(row);
        _clear.OriginalDisposeSafe(row);
    }
}
