// Copyright (C) 2026 klerikdust. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Xivid.Packs;

namespace Xivid.Engine;

/// <summary>
/// The labels that are part of a window's layout. The game puts them in only once, when it builds the window, and it
/// keeps many windows after they are closed: some until the next login. This brings the labels of those windows in
/// line with the switches. All other text is put in each time the game draws it again.
/// </summary>
internal sealed unsafe class WindowLabels(IPluginLog log)
{
    /// <summary>The game's list of interface texts, which layouts take their labels from.</summary>
    public const string Sheet = "addon";

    // Parts of a window can have parts of their own. The game's layouts stay far below this.
    private const int DeepestPart = 8;

    /// <summary>Every text a row had since the plugin started. A label with any other text has it from the game.</summary>
    private readonly Dictionary<uint, List<byte[]>> _texts = [];

    /// <summary>Framework thread. To be told of all lines of <see cref="Sheet"/>, also those switched off. Others are ignored.</summary>
    public void Know(IEnumerable<Line> lines)
    {
        foreach (var line in lines.Where(line => line.Sheet == Sheet))
        {
            if (!_texts.TryGetValue(line.Row, out var texts))
            {
                _texts[line.Row] = texts = [line.Original.ToArray()];
            }

            var replacement = line.Replacement.ToArray();
            if (!texts.Exists(text => text.AsSpan().SequenceEqual(replacement)))
            {
                texts.Add(replacement);
            }
        }
    }

    /// <summary>Framework thread: puts the labels in again as the game itself does, from the rows as they are now.</summary>
    public void Refresh()
    {
        try
        {
            var texts = RaptureTextModule.Instance();
            var windows = RaptureAtkUnitManager.Instance();
            if (texts == null || windows == null)
            {
                return;
            }

            SafeMemory.Forget();
            List<(nint Label, nint Text)> outdated = [];
            ref var loaded = ref windows->AtkUnitManager.AllLoadedUnitsList;
            foreach (var window in loaded.Entries[..Math.Min(loaded.Count, loaded.Entries.Length)])
            {
                if (window.Value != null)
                {
                    FindOutdated(&window.Value->UldManager, row => (nint)texts->GetAddonText(row).Value, outdated);
                }
            }

            foreach (var (label, text) in outdated)
            {
                ((AtkTextNode*)label)->SetText((byte*)text);
            }

            log.Debug($"{outdated.Count} labels of windows were put in again.");
        }
        catch (Exception exception)
        {
            log.Error(exception, "The labels of windows that are already built stay as they are.");
        }
    }

    /// <summary>The labels that show a former text of their row, with its present one.</summary>
    /// <param name="textOf">The game's text for a row. It stays allocated as long as the row, as the label needs.</param>
    internal void FindOutdated(AtkUldManager* part, Func<uint, nint> textOf, List<(nint Label, nint Text)> outdated, int depth = 0)
    {
        if (part->LoadedState != AtkLoadState.Loaded || part->NodeList == null || depth > DeepestPart)
        {
            return;
        }

        var (first, second) = RowsOfPart(part);
        for (var i = 0; i < part->NodeListCount; i++)
        {
            var node = part->NodeList[i];
            if (node == null)
            {
                continue;
            }

            // The types from 1000 on are parts with a layout of their own, such as buttons and tabs.
            if ((ushort)node->Type >= 1000)
            {
                var component = ((AtkComponentNode*)node)->Component;
                if (component != null)
                {
                    FindOutdated(&component->UldManager, textOf, outdated, depth + 1);
                }
            }
            else if (node->Type == NodeType.Text)
            {
                // A label keeps the number of the row it was made from, also when the game gives it another text later.
                // The title of a window and the text of a button have no number: the part they belong to has it.
                var label = (AtkTextNode*)node;
                if (label->TextId != 0)
                {
                    AddIfOutdated(label, label->TextId, textOf, outdated);
                }
                else if (!AddIfOutdated(label, first, textOf, outdated))
                {
                    AddIfOutdated(label, second, textOf, outdated);
                }
            }
        }
    }

    private bool AddIfOutdated(AtkTextNode* label, uint row, Func<uint, nint> textOf, List<(nint Label, nint Text)> outdated)
    {
        var shown = label->OriginalTextPointer.Value;
        if (row == 0 || !_texts.TryGetValue(row, out var texts) || textOf(row) is not (not 0 and var text) || text == (nint)shown
            || !Among(texts, shown))
        {
            return false;
        }

        outdated.Add(((nint)label, text));
        return true;
    }

    /// <summary>The rows a part gives to its labels: title and subtitle of a window, or the text of a button. 0 for none.</summary>
    private static (uint First, uint Second) RowsOfPart(AtkUldManager* part)
    {
        var info = (AtkUldComponentInfo*)part->Objects;
        var data = part->ComponentData;
        if (part->BaseType != AtkUldManagerBaseType.Component || !SafeMemory.Readable((nint)info, sizeof(AtkUldComponentInfo))
            || !SafeMemory.Readable((nint)data, sizeof(AtkUldComponentDataWindow)))
        {
            return default;
        }

        return info->ComponentType switch
        {
            ComponentType.Window => (((AtkUldComponentDataWindow*)data)->TitleTextId, ((AtkUldComponentDataWindow*)data)->SubtitleTextId),
            ComponentType.Button => (((AtkUldComponentDataButton*)data)->TextId, 0),
            ComponentType.RadioButton => (((AtkUldComponentDataRadioButton*)data)->TextId, 0),
            ComponentType.CheckBox => (((AtkUldComponentDataCheckBox*)data)->TextId, 0),
            ComponentType.HoldButton => (((AtkUldComponentDataHoldButton*)data)->TextId, 0),
            ComponentType.Tab => (((AtkUldComponentDataTab*)data)->TextId, 0),
            _ => default,
        };
    }

    private static bool Among(List<byte[]> texts, byte* shown)
        => SafeMemory.TextLength(shown) is { } length && texts.Exists(text => text.AsSpan().SequenceEqual(new ReadOnlySpan<byte>(shown, length)));
}
