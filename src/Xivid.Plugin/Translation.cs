// Copyright (C) 2026 klerikdust. SPDX-License-Identifier: AGPL-3.0-only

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
using ExcelModule = Lumina.Excel.ExcelModule;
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
    private LineIndex _lines = LineIndex.Empty;
    private int _on;

    public IReadOnlyList<Pack> Packs { get; private set; } = [];

    /// <summary>The English names of skills, where the game runs in another language.</summary>
    public IReadOnlyList<Line> SkillNames { get; private set; } = [];

    /// <summary>The lines of the packs by what they belong to, for the window.</summary>
    public IReadOnlyList<IGrouping<string, Line>> Sources { get; private set; } = [];

    /// <summary>What is wrong in the text files.</summary>
    public IReadOnlyList<string> Problems { get; private set; } = [];

    /// <summary>Why the game keeps its own text, if something other than a switch is the reason.</summary>
    public string? Failure => _failure ?? _hooks?.Rows.Failure;

    /// <summary>Whether the text files are still being read for the first time.</summary>
    public bool Reading => _layout is null && Failure is null;

    /// <summary>How many lines are switched on.</summary>
    public int LinesOn => _on;

    /// <summary>What the plugin does right now, for the window with the details.</summary>
    public string Status
    {
        get
        {
            if (_layout is null)
            {
                return "Reading the text files...";
            }

            return _on == 0 || _hooks is null
                ? "Nothing is switched on. xivid is not touching the game."
                : $"{_on:N0} lines on. The game has {_hooks.Rows.LinesShown:N0} of them loaded, using {_hooks.Rows.AddedBytes / 1024.0:F1} KB. Time spent so far: {_hooks.Rows.TimeSpent.TotalMilliseconds:F1} ms.";
        }
    }

    /// <summary>The English of a line, for the window.</summary>
    public string English(Line line) => Corpus.EnglishOf(line, data.Excel);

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

                // Lists once opened stay in memory with the module they were opened from. Dalamud's own lasts as long as
                // the game, and a hundred megabytes of quests are only needed here.
                var excel = new ExcelModule(data.GameData);
                var (packs, problems) = Corpus.Read(folder, excel, data.Language.ToLumina(), packsOff, markDrafts);
                List<Line> names = [];
                try
                {
                    names = EnglishNames.Read(excel, data.Language.ToLumina());
                }
                catch (Exception exception)
                {
                    problems.Add($"The English names of skills could not be read: {exception.Message}");
                }

                if (read != Volatile.Read(ref _lastRead))
                {
                    return;
                }

                var lines = new LineIndex(packs.SelectMany(pack => pack.Lines).Concat(names));
                var labels = packs.SelectMany(pack => pack.Lines).Where(line => line.Sheet == WindowLabels.Sheet).ToArray();
                IGrouping<string, Line>[] sources = [.. packs.SelectMany(pack => pack.Lines).GroupBy(line => line.Source)];
                foreach (var problem in problems)
                {
                    log.Warning(problem);
                }

                _layout ??= GameCode.Find(scanner);
                _failure = null;
                await framework.RunOnFrameworkThread(() =>
                {
                    (Packs, SkillNames, Problems, Sources, _lines) = (packs, names, problems, sources, lines);
                    _labels.Know(labels);
                    Apply();
                }).ConfigureAwait(false);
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
            var lines = configuration.Enabled ? _lines.With(configuration.Switches()) : LineIndex.Empty;
            _on = lines.Count;
            if (_on > 0)
            {
                _hooks ??= new GameHooks(_layout, (ExcelLanguage)data.Language.ToLumina(), interop, log);
            }

            _hooks?.Show(lines);
            framework.Update -= Update;
            framework.Update += Update;
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    /// <summary>Only runs until the rows that were loaded before are found and follow the switches.</summary>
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
