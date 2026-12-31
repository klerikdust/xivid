// Copyright (C) 2026 nabil. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Common.Component.Excel;
using Xivid.Engine;
using Xivid.Packs;

namespace Xivid;

/// <summary>Connects the switches, the text files and the engine.</summary>
internal sealed class Translation(
    Configuration configuration,
    IDalamudPluginInterface pluginInterface,
    IDataManager data,
    IFramework framework,
    ISigScanner scanner,
    IGameInteropProvider interop,
    IPluginLog log) : IDisposable
{
    private readonly WindowLabels _labels = new(log);
    private GameLayout? _layout;
    private GameHooks? _hooks;
    private string? _failure;
    private int _lastRead;
    private bool _disposed;
    private List<Line> _on = [];
    private (long At, int Lines) _loaded;

    public IReadOnlyList<Pack> Packs { get; private set; } = [];

    /// <summary>The English names of skills, where the game runs in another language.</summary>
    public IReadOnlyList<Line> SkillNames { get; private set; } = [];

    /// <summary>What is wrong in the text files.</summary>
    public IReadOnlyList<string> Problems { get; private set; } = [];

    /// <summary>Why the game keeps its own text, if something other than a switch is the reason.</summary>
    public string? Failure => _failure ?? _hooks?.Rows.Failure;

    /// <summary>What the plugin does right now, for the window.</summary>
    public string Status
    {
        get
        {
            if (_layout is null)
            {
                return "Reading the text files...";
            }

            if (_on.Count == 0 || _hooks is null)
            {
                return "Nothing is switched on. xivid is not touching the game.";
            }

            // The window asks in every frame, and there can be hundreds of thousands of lines.
            if (Environment.TickCount64 - _loaded.At >= 500)
            {
                _loaded = (Environment.TickCount64, _on.Count(line => line.InUse > 0));
            }

            return $"{_on.Count:N0} lines on. The game has {_loaded.Lines:N0} of them loaded, using {_hooks.Rows.AddedBytes / 1024.0:F1} KB. Time spent so far: {_hooks.Rows.TimeSpent.TotalMilliseconds:F1} ms.";
        }
    }

    /// <summary>Reads the text files again, then shows what is switched on.</summary>
    public void Reload()
    {
        var read = Interlocked.Increment(ref _lastRead);
        var packsOff = configuration.PacksOff.ToHashSet();
        var markDrafts = configuration.MarkDrafts;
        _ = Task.Run(async () =>
        {
            try
            {
                var folder = Corpus.Find(pluginInterface.AssemblyLocation.DirectoryName)
                    ?? throw new DirectoryNotFoundException("The folder \"corpus\" was not found, neither beside the plugin nor in the repository it was built from.");
                var (packs, problems) = Corpus.Read(folder, data.Excel, data.Language.ToLumina(), packsOff, markDrafts);
                List<Line> names = [];
                try
                {
                    names = EnglishNames.Read(data.Excel, data.Language.ToLumina());
                }
                catch (Exception exception)
                {
                    problems.Add($"The English names of skills could not be read: {exception.Message}");
                }

                if (read != Volatile.Read(ref _lastRead))
                {
                    return;
                }

                (Packs, SkillNames, Problems) = (packs, names, problems);
                foreach (var problem in problems)
                {
                    log.Warning(problem);
                }

                _layout ??= GameCode.Find(scanner);
                _failure = null;
                await framework.RunOnFrameworkThread(Apply).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        });
    }

    /// <summary>Saves the switches and shows what is on now.</summary>
    /// <param name="reread">For switches that decide which files are opened, or what is read from them.</param>
    public void SwitchesChanged(bool reread)
    {
        pluginInterface.SavePluginConfig(configuration);
        if (reread)
        {
            Reload();
        }
        else
        {
            _ = framework.RunOnFrameworkThread(Apply);
        }
    }

    private List<Line> LinesOn()
        => configuration.Enabled ? [.. Packs.SelectMany(pack => pack.Lines).Concat(SkillNames).Where(configuration.IsOn)] : [];

    /// <summary>Framework thread.</summary>
    private void Apply()
    {
        // Without a layout the files are still being read, or the game is not one this version knows.
        if (_disposed || _layout is null)
        {
            return;
        }

        try
        {
            _labels.Know(Packs.SelectMany(pack => pack.Lines));
            (_on, _loaded) = (LinesOn(), default);
            if (_on.Count > 0)
            {
                _hooks ??= new GameHooks(_layout, (ExcelLanguage)data.Language.ToLumina(), interop, log);
            }

            _hooks?.Show(new LineIndex(_on));
            framework.Update -= Update;
            framework.Update += Update;
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    /// <summary>Only runs until the rows that were loaded before are found.</summary>
    private void Update(IFramework _)
    {
        if (_hooks?.Rows.Searching == true)
        {
            _hooks.Search();
        }

        if (_hooks?.Rows.Searching != true)
        {
            framework.Update -= Update;
            if (_hooks is not null)
            {
                _labels.Refresh();
            }
        }
    }

    private void Fail(Exception exception)
    {
        _failure = exception.Message;
        log.Error(exception, "The game keeps its own text.");
    }

    /// <summary>Framework thread.</summary>
    public void Dispose()
    {
        _disposed = true;
        framework.Update -= Update;
        if (_hooks is not null)
        {
            _hooks.Dispose();
            _labels.Refresh();
        }
    }
}
