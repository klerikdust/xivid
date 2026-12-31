// Copyright (C) 2026 nabil. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace Xivid.Engine;

/// <summary>
/// The labels that are part of the layout of the skill tooltip. The game puts them in only once, when it builds that
/// window after login, so a switch would not reach them before the next login. The other labels are put in each
/// time the tooltip opens.
/// </summary>
internal static unsafe class TooltipLabels
{
    private const string Window = "ActionDetail";

    /// <summary>Rows of the game's list of interface texts: "More: Ctrl+Alt", "Acquired" and "Affinity".</summary>
    private static readonly uint[] Rows = [700, 711, 712];

    /// <summary>Framework thread: puts the labels in again as the game itself does, from the rows as they are now.</summary>
    public static void Refresh(IGameGui gui, IPluginLog log)
    {
        try
        {
            var texts = RaptureTextModule.Instance();
            var window = (AtkUnitBase*)gui.GetAddonByName(Window).Address;
            if (texts == null || window == null)
            {
                return;
            }

            var outdated = Outdated(window, row => (nint)texts->GetAddonText(row).Value);
            foreach (var (label, text) in outdated)
            {
                ((AtkTextNode*)label)->SetText((byte*)text);
            }

            log.Debug($"{outdated.Count} labels of the skill tooltip were put in again.");
        }
        catch (Exception exception)
        {
            log.Error(exception, "The labels of the skill tooltip stay as they are until the next login.");
        }
    }

    /// <summary>The labels that do not show their row's present text, with that text.</summary>
    /// <param name="textOf">The game's text for a row. It stays allocated as long as the row, as the label needs.</param>
    internal static List<(nint Label, nint Text)> Outdated(AtkUnitBase* window, Func<uint, nint> textOf)
    {
        List<(nint Label, nint Text)> outdated = [];
        if (window->UldManager.LoadedState != AtkLoadState.Loaded || window->UldManager.NodeList == null)
        {
            return outdated;
        }

        for (var i = 0; i < window->UldManager.NodeListCount; i++)
        {
            var node = window->UldManager.NodeList[i];
            if (node == null || node->Type != NodeType.Text)
            {
                continue;
            }

            // A label keeps the number of the row it was made from.
            var label = (AtkTextNode*)node;
            if (Array.IndexOf(Rows, label->TextId) >= 0 && textOf(label->TextId) is var text && text != 0 && text != (nint)label->OriginalTextPointer.Value)
            {
                outdated.Add(((nint)label, text));
            }
        }

        return outdated;
    }
}
