// Copyright (C) 2026 nabil. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Lumina.Data;
using Lumina.Data.Structs.Excel;
using Lumina.Excel;
using Lumina.Text;
using Lumina.Text.Parse;
using Lumina.Text.ReadOnly;

namespace Xivid.Packs;

/// <summary>A folder of text files that is switched on and off as one.</summary>
public sealed record Pack(string Id, string Expansion, string Group, string Name)
{
    /// <summary>Empty while the pack is off: its files are not opened then.</summary>
    [JsonIgnore]
    public IReadOnlyList<Line> Lines { get; init; } = [];
}

/// <summary>Reads the text files and matches each line with the English in the player's own game files.</summary>
internal static partial class Corpus
{
    /// <summary>Put before a draft when drafts are marked. The game's own texts use it, so its fonts have it.</summary>
    public const string DraftMark = "※ ";

    /// <summary>The key of a quest's title. The game gives keys only to the lines inside a quest.</summary>
    private const string TitleKey = "TITLE";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private static readonly MacroStringParseOptions Strict = new(UtfEnumeratorFlags.Default, MacroStringParseExceptionMode.Throw);

    /// <param name="Src">Fingerprint of the English this was translated from.</param>
    private sealed record Entry(string Key, string Src, LineStatus Status, string Text);

    private sealed record GameText(string Sheet, uint Row, int Offset, ReadOnlySeString English);

    /// <summary>The "corpus" folder beside the plugin, or in the repository it was built from.</summary>
    public static string? Find(string? folder)
    {
        for (; folder is not null; folder = Path.GetDirectoryName(folder))
        {
            var corpus = Path.Combine(folder, "corpus");
            if (Directory.Exists(corpus))
            {
                return corpus;
            }
        }

        return null;
    }

    /// <summary>A line with a problem is left out, so the game keeps its English. The others are not affected.</summary>
    public static (List<Pack> Packs, List<string> Problems) Read(string folder, ExcelModule excel, IReadOnlySet<string> packsOff, bool markDrafts)
    {
        List<Pack> packs = [];
        List<string> problems = [];
        foreach (var file in Directory.EnumerateFiles(folder, "pack.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            try
            {
                var pack = JsonSerializer.Deserialize<Pack>(File.ReadAllText(file), Json) ?? throw new InvalidDataException("The file is empty.");
                packs.Add(packsOff.Contains(pack.Id) ? pack : pack with { Lines = ReadLines(Path.GetDirectoryName(file)!, excel, markDrafts, problems) });
            }
            catch (Exception exception)
            {
                problems.Add($"{Path.GetRelativePath(folder, file)}: {exception.Message}");
            }
        }

        return (packs, problems);
    }

    private static List<Line> ReadLines(string folder, ExcelModule excel, bool markDrafts, List<string> problems)
    {
        List<Line> lines = [];
        foreach (var file in Directory.EnumerateFiles(folder, "*.jsonl").Order(StringComparer.Ordinal))
        {
            var quest = Path.GetFileNameWithoutExtension(file);
            Dictionary<string, GameText> game;
            string[] entries;
            try
            {
                game = GameTexts(excel, quest);
                entries = File.ReadAllLines(file);
            }
            catch (Exception exception)
            {
                problems.Add($"{Path.GetFileName(file)}: {exception.Message}");
                continue;
            }

            for (var i = 0; i < entries.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(entries[i]))
                {
                    continue;
                }

                try
                {
                    lines.Add(Match(JsonSerializer.Deserialize<Entry>(entries[i], Json)!, quest, game, markDrafts));
                }
                catch (Exception exception)
                {
                    problems.Add($"{Path.GetFileName(file)}, line {i + 1}: {exception.Message}");
                }
            }
        }

        return lines;
    }

    private static Line Match(Entry entry, string quest, Dictionary<string, GameText> game, bool markDrafts)
    {
        if (!game.TryGetValue(entry.Key, out var found))
        {
            throw new InvalidDataException($"The game has no line {entry.Key} in this quest.");
        }

        var english = found.English.Data.ToArray();
        if (Fingerprint(english) != entry.Src)
        {
            throw new InvalidDataException($"The English of {entry.Key} is not the one that was translated. It needs another look.");
        }

        // The game runs these codes, so a slip in a text file must not reach it.
        var englishText = found.English.ToMacroString();
        if (Codes(entry.Text).Except(Codes(englishText)).FirstOrDefault() is { } code)
        {
            throw new InvalidDataException($"{entry.Key} uses <{code}>, which its English does not have.");
        }

        var text = entry.Text;
        if (markDrafts && entry.Status == LineStatus.Draft)
        {
            // A speaker label such as "(-???-)" has to stay first.
            var start = text.StartsWith("(-", StringComparison.Ordinal) ? text.IndexOf("-)", StringComparison.Ordinal) + 2 : 0;
            text = text.Insert(start, DraftMark);
        }

        var (kind, speaker) = Describe(entry.Key);
        return new Line
        {
            Quest = $"{game[TitleKey].English.ExtractText()} ({quest})",
            Key = entry.Key,
            Kind = kind,
            Speaker = speaker,
            Status = entry.Status,
            Sheet = found.Sheet,
            Row = found.Row,
            Offset = found.Offset,
            English = english,
            Indonesian = ReadOnlySeString.FromMacroString(text.AsSpan(), Strict).Data.ToArray(),
            EnglishText = englishText,
            IndonesianText = entry.Text,
        };
    }

    /// <summary>Every line of the quest by its key, straight from the game files.</summary>
    private static Dictionary<string, GameText> GameTexts(ExcelModule excel, string quest)
    {
        // The lines of "ManSea001_00107" are in the sheet "quest/001/ManSea001_00107", as pairs of key and text.
        // Its title is in row 0x10000 + 107 of the sheet "Quest", as the first text, followed by the quest's name.
        Dictionary<string, GameText> texts = [];
        var sheet = $"quest/{quest[^5..^2]}/{quest}";
        foreach (var row in excel.GetSheet<RawRow>(Language.English, sheet))
        {
            var (key, text) = FirstTexts(row, sheet);
            texts[key.English.ExtractText()] = text;
        }

        var (title, name) = FirstTexts(excel.GetSheet<RawRow>(Language.English, "Quest").GetRow(0x10000 + uint.Parse(quest[^5..], CultureInfo.InvariantCulture)), "Quest");
        texts[TitleKey] = name.English.ExtractText() == quest ? title : throw new InvalidDataException("The quest's title was not found.");
        return texts;
    }

    private static (GameText First, GameText Second) FirstTexts(RawRow row, string sheet)
    {
        var offsets = row.Columns.Where(column => column.Type == ExcelColumnDataType.String).Select(column => column.Offset).Take(2).ToArray();
        GameText At(int offset) => new(sheet.ToLowerInvariant(), row.RowId, offset, row.ReadString((nuint)offset));
        return (At(offsets[0]), At(offsets[1]));
    }

    internal static string Fingerprint(ReadOnlySpan<byte> english) => Convert.ToHexStringLower(SHA256.HashData(english))[..16];

    private static IEnumerable<string> Codes(string text) => CodePattern().Matches(text).Select(match => match.Groups[1].Value);

    /// <summary>The type of text and the speaker, from a key such as "TEXT_MANSEA001_00107_BADERON_000_5".</summary>
    private static (TextKind Kind, string Speaker) Describe(string key)
    {
        if (key == TitleKey)
        {
            return (TextKind.QuestTitle, "");
        }

        return KeyPattern().Match(key).Groups[1].Value switch
        {
            "SEQ" => (TextKind.Journal, ""),
            "TODO" => (TextKind.Objective, ""),
            "SYSTEM" => (TextKind.System, ""),
            ['Q' or 'A', >= '0' and <= '9', ..] => (TextKind.Choice, ""),
            { Length: > 0 } speaker => (TextKind.Dialogue, speaker[0] + speaker[1..].ToLowerInvariant()),
            _ => throw new InvalidDataException($"{key} is not a key this version knows."),
        };
    }

    [GeneratedRegex(@"^TEXT_[A-Z0-9]+_\d+_(.+?)(?:_\d+)*$")]
    private static partial Regex KeyPattern();

    // "\<sigh>" is plain text: only an unescaped bracket starts a code.
    [GeneratedRegex(@"(?<!\\)<(-->|[a-z0-9]+)")]
    private static partial Regex CodePattern();
}
