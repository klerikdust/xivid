// Copyright (C) 2026 klerikdust. SPDX-License-Identifier: AGPL-3.0-only

using System;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Glasswork.Dalamud;
using Xivid.Windows;

namespace Xivid;

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/xivid";

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly ICommandManager _commands;
    private readonly WindowSystem _windows = new("xivid");
    private readonly MainWindow _window;
    private readonly DetailWindow _detail;
    private readonly Translation _translation;
    private readonly IPluginLog _log;
    private GlassworkHost? _glasswork;

    public Plugin(
        IDalamudPluginInterface pluginInterface,
        ICommandManager commands,
        IDataManager data,
        IFramework framework,
        ISigScanner scanner,
        IGameInteropProvider interop,
        IPluginLog log)
    {
        _pluginInterface = pluginInterface;
        _commands = commands;
        _log = log;
        var configuration = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        _translation = new Translation(configuration, pluginInterface, data, framework, scanner, interop, log);
        _window = new MainWindow(_translation, configuration);
        _detail = new DetailWindow(_translation, configuration);
        _windows.AddWindow(_window);
        _windows.AddWindow(_detail);

        commands.AddHandler(Command, new CommandInfo(Open) { HelpMessage = "Membuka pengaturan. \"/xivid detail\" membuka sakelar per pack dan daftar semua teks." });
        pluginInterface.UiBuilder.Draw += Draw;
        pluginInterface.UiBuilder.OpenMainUi += _window.Toggle;
        pluginInterface.UiBuilder.OpenConfigUi += _window.Toggle;
        _translation.Reload();
    }

    public void Dispose()
    {
        _pluginInterface.UiBuilder.Draw -= Draw;
        _pluginInterface.UiBuilder.OpenMainUi -= _window.Toggle;
        _pluginInterface.UiBuilder.OpenConfigUi -= _window.Toggle;
        _commands.RemoveHandler(Command);
        _glasswork?.Dispose();
        _translation.Dispose();
    }

    private void Open(string command, string arguments)
    {
        if (arguments.Trim().Equals("detail", StringComparison.OrdinalIgnoreCase))
        {
            _detail.Toggle();
        }
        else
        {
            _window.Toggle();
        }
    }

    private void Draw()
    {
        // Glasswork draws only the small window, so until that is opened it costs nothing.
        if (!_window.IsOpen)
        {
            _windows.Draw();
            return;
        }

        _glasswork ??= new GlassworkHost(_pluginInterface, _log) { Look = Theme.Create() };
        Theme.FitText(_glasswork.Look, _pluginInterface.UiBuilder.DefaultFontSpec.SizePx);
        _glasswork.BeginFrame();
        _windows.Draw();
        _glasswork.EndFrame();
    }
}
