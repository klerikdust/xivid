// Copyright (C) 2026 nabil. SPDX-License-Identifier: AGPL-3.0-only

using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Xivid.Windows;

namespace Xivid;

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/xivid";

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly ICommandManager _commands;
    private readonly WindowSystem _windows = new("xivid");
    private readonly MainWindow _window;
    private readonly Translation _translation;

    public Plugin(
        IDalamudPluginInterface pluginInterface,
        ICommandManager commands,
        IDataManager data,
        IFramework framework,
        ISigScanner scanner,
        IGameInteropProvider interop,
        IGameGui gui,
        IPluginLog log)
    {
        _pluginInterface = pluginInterface;
        _commands = commands;
        var configuration = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        _translation = new Translation(configuration, pluginInterface, data, framework, scanner, interop, gui, log);
        _window = new MainWindow(_translation, configuration);
        _windows.AddWindow(_window);

        commands.AddHandler(Command, new CommandInfo((_, _) => _window.Toggle()) { HelpMessage = "Opens the switches and the list of lines." });
        pluginInterface.UiBuilder.Draw += _windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi += _window.Toggle;
        pluginInterface.UiBuilder.OpenConfigUi += _window.Toggle;
        _translation.Reload();
    }

    public void Dispose()
    {
        _pluginInterface.UiBuilder.Draw -= _windows.Draw;
        _pluginInterface.UiBuilder.OpenMainUi -= _window.Toggle;
        _pluginInterface.UiBuilder.OpenConfigUi -= _window.Toggle;
        _commands.RemoveHandler(Command);
        _translation.Dispose();
    }
}
