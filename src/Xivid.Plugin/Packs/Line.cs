// Copyright (C) 2026 klerikdust. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Xivid.Packs;

/// <summary>The types of text that can be switched on and off. The settings save them by number, so new ones go last.</summary>
public enum TextKind : byte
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

public enum LineStatus : byte
{
    Todo,
    Draft,
    Reviewed,
}

/// <summary>The switches that decide for each line whether it is shown. Packs that are off are not read at all.</summary>
internal readonly record struct Switches(uint KindsOff, LineStatus Least)
{
    public static readonly Switches AllOn = new(0, LineStatus.Draft);

    public bool IsOn(Line line) => IsOn(line.Kind, line.Status);

    public bool IsOn(TextKind kind, LineStatus status) => status >= Least && (KindsOff >> (int)kind & 1) == 0;
}

/// <summary>The bytes of many lines behind each other, since an array for each would take more memory than the text.</summary>
internal sealed class TextPool
{
    private List<byte>? _written = [];

    /// <summary>Empty until <see cref="Finish"/>.</summary>
    public byte[] Bytes { get; private set; } = [];

    /// <returns>Where the text starts.</returns>
    public int Add(ReadOnlySpan<byte> text)
    {
        var start = _written!.Count;
        _written.AddRange(text);
        return start;
    }

    public void Finish() => (Bytes, _written) = ([.. _written!], null);
}

/// <summary>One line of the game's text and what xivid shows instead. There are hundreds of thousands, so they are kept small.</summary>
/// <param name="pool">Holds the original, followed by the replacement.</param>
internal sealed class Line(TextPool pool, int start, int originalLength, int replacementLength)
{
    /// <summary>What the line belongs to, for the window: a quest, or the pack for a list such as the skills.</summary>
    public required string Source { get; init; }

    /// <summary>Who says the line, or the skill, trait or effect it describes, for the window. Empty for the other types.</summary>
    public required string Label { get; init; }

    /// <summary>The game's sheet, in lower case.</summary>
    public required string Sheet { get; init; }

    public required uint Row { get; init; }

    /// <summary>Where the row keeps the text: the offset of its column in the game's files.</summary>
    public required ushort Offset { get; init; }

    public required TextKind Kind { get; init; }

    public required LineStatus Status { get; init; }

    /// <summary>The bytes the game holds, in the language it runs in. The line is only shown where they are exactly these.</summary>
    public ReadOnlySpan<byte> Original => pool.Bytes.AsSpan(start, originalLength);

    /// <summary>What xivid shows instead: the Indonesian, or the English name of a skill.</summary>
    public ReadOnlySpan<byte> Replacement => pool.Bytes.AsSpan(start + originalLength, replacementLength);

    /// <summary>How many loaded copies of this line show the replacement now. Written by the engine.</summary>
    public int InUse;

    /// <summary>The game loaded this line with another text than expected, so it was left alone.</summary>
    public bool Differs;
}

/// <summary>The lines of one of the game's sheets. Never changes once built.</summary>
internal sealed class SheetLines
{
    private readonly uint[] _rows;
    private readonly Line[] _lines;

    public SheetLines(List<Line> lines)
    {
        _lines = [.. lines];
        _rows = Array.ConvertAll(_lines, line => line.Row);
        Array.Sort(_rows, _lines);
    }

    /// <summary>The lines of a row: none, one, or one for each of its texts.</summary>
    public ReadOnlySpan<Line> Row(uint row)
    {
        var first = Array.BinarySearch(_rows, row);
        if (first < 0)
        {
            return [];
        }

        var end = first + 1;
        while (first > 0 && _rows[first - 1] == row)
        {
            first--;
        }

        while (end < _rows.Length && _rows[end] == row)
        {
            end++;
        }

        return _lines.AsSpan(first, end - first);
    }

    public bool AnyOn(Switches switches) => Array.Exists(_lines, switches.IsOn);
}

/// <summary>
/// All lines by sheet and row, and which of them are switched on. Building it takes a while and is done beside the
/// game. Other switches for the same lines cost nothing.
/// </summary>
internal sealed class LineIndex
{
    public static readonly LineIndex Empty = new([]);

    private readonly Dictionary<string, SheetLines> _sheets;
    private readonly Dictionary<(TextKind Kind, LineStatus Status), int> _counts;

    public LineIndex(IEnumerable<Line> lines)
    {
        // Lines of one sheet mostly follow each other.
        Dictionary<string, List<Line>> sheets = new(StringComparer.Ordinal);
        _counts = [];
        var name = "";
        List<Line> sheet = [];
        foreach (var line in lines)
        {
            if (!ReferenceEquals(line.Sheet, name) && line.Sheet != name)
            {
                name = line.Sheet;
                if (!sheets.TryGetValue(name, out sheet!))
                {
                    sheets[name] = sheet = [];
                }
            }

            sheet.Add(line);
            CollectionsMarshal.GetValueRefOrAddDefault(_counts, (line.Kind, line.Status), out _)++;
        }

        _sheets = sheets.ToDictionary(pair => pair.Key, pair => new SheetLines(pair.Value), StringComparer.Ordinal);
        Switches = Switches.AllOn;
        Count = CountOn();
    }

    private LineIndex(LineIndex from, Switches switches)
    {
        (_sheets, _counts, Switches) = (from._sheets, from._counts, switches);
        Count = CountOn();
    }

    public Switches Switches { get; }

    /// <summary>How many lines are switched on.</summary>
    public int Count { get; }

    /// <summary>The same lines with other switches.</summary>
    public LineIndex With(Switches switches) => new(this, switches);

    /// <summary>All lines of a sheet, also those switched off, or null when it has none.</summary>
    /// <param name="name">In lower case.</param>
    public SheetLines? Sheet(string name) => _sheets.GetValueOrDefault(name);

    private int CountOn() => _counts.Where(count => Switches.IsOn(count.Key.Kind, count.Key.Status)).Sum(count => count.Value);
}
