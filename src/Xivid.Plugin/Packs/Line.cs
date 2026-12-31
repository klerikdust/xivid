// Copyright (C) 2026 nabil. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Xivid.Packs;

/// <summary>The types of text that can be switched on and off. The settings save them by number, so new ones go last.</summary>
public enum TextKind
{
    Dialogue,
    Choice,
    Journal,
    Objective,
    System,
    QuestTitle,
    SkillDescription,

    /// <summary>The only type that is not Indonesian: see <see cref="EnglishNames"/>.</summary>
    SkillName,
    TraitDescription,

    /// <summary>What a buff or debuff does.</summary>
    StatusDescription,

    /// <summary>The blue mage's own list of spells.</summary>
    Spellbook,

    /// <summary>What a skill's tooltip shows around the description: its type, range, cast and recast.</summary>
    SkillLabel,

    /// <summary>The game's Actions &amp; Traits window: its tabs, headings and messages, and the commands listed there.</summary>
    ActionsWindow,

    /// <summary>The other windows: titles, tabs, buttons, settings, help and questions.</summary>
    Interface,

    /// <summary>What the game reports in the chat log and on the screen, errors included.</summary>
    Notification,

    /// <summary>What the Duty Finder tells about a dungeon, trial or raid.</summary>
    DutyDescription,

    /// <summary>The subtitles of cutscenes that have a file of their own. Older cutscenes are part of a quest's dialogue.</summary>
    Cutscene,

    /// <summary>What characters say outside quests, with the menus and answers of such a conversation.</summary>
    Conversation,

    /// <summary>What characters and enemies shout, and the balloons above the heads of people in the street.</summary>
    Shout,

    /// <summary>Objectives, messages and lines inside a duty, and what its guide outside says.</summary>
    DutyText,
    Fate,
    Levequest,
    ItemDescription,

    /// <summary>Achievements, the sightseeing log and other collections.</summary>
    Achievement,
}

public enum LineStatus
{
    Todo,
    Draft,
    Reviewed,
}

/// <summary>One line of the game's text and what xivid shows instead.</summary>
public sealed class Line
{
    /// <summary>What the line belongs to, for the window: a quest, or the pack for a list such as the skills.</summary>
    public required string Source { get; init; }

    /// <summary>The game's own name for the line, or its row number in a list.</summary>
    public required string Key { get; init; }

    public required TextKind Kind { get; init; }

    /// <summary>Who says the line, or the skill, trait or effect it describes, for the window. Empty for the other types.</summary>
    public required string Label { get; init; }

    public required LineStatus Status { get; init; }

    /// <summary>The game's sheet, in lower case.</summary>
    public required string Sheet { get; init; }

    public required uint Row { get; init; }

    /// <summary>Where the row keeps the text: the offset of its column in the game's files.</summary>
    public required int Offset { get; init; }

    /// <summary>The bytes the game holds, in the language it runs in. The line is only shown where they are exactly these.</summary>
    public required byte[] Original { get; init; }

    /// <summary>What xivid shows instead: the Indonesian, or the English name of a skill.</summary>
    public required byte[] Replacement { get; init; }

    /// <summary>For the window, always the English, whatever language the game runs in.</summary>
    public required string EnglishText { get; init; }

    public required string IndonesianText { get; init; }

    /// <summary>How many loaded copies of this line show the replacement now. Written by the engine.</summary>
    public int InUse;

    /// <summary>The game loaded this line with another text than expected, so it was left alone.</summary>
    public bool Differs;
}

/// <summary>The lines that are switched on, by sheet and row. Never changes once built.</summary>
internal sealed class LineIndex
{
    public static readonly LineIndex Empty = new([]);

    private readonly Dictionary<string, Dictionary<uint, Line[]>> _sheets = new(StringComparer.Ordinal);

    public LineIndex(IReadOnlyCollection<Line> lines)
    {
        Count = lines.Count;

        // This runs on the game's own thread at each click on a switch. Lines of one sheet mostly follow each other.
        var name = "";
        Dictionary<uint, Line[]> rows = [];
        foreach (var line in lines)
        {
            if (!ReferenceEquals(line.Sheet, name) && line.Sheet != name)
            {
                name = line.Sheet;
                if (!_sheets.TryGetValue(name, out rows!))
                {
                    _sheets[name] = rows = [];
                }
            }

            ref var row = ref CollectionsMarshal.GetValueRefOrAddDefault(rows, line.Row, out var known);
            row = known ? [.. row!, line] : [line];
        }
    }

    public int Count { get; }

    /// <param name="name">In lower case.</param>
    public IReadOnlyDictionary<uint, Line[]>? Sheet(string name) => _sheets.GetValueOrDefault(name);
}
