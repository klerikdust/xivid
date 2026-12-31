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

    /// <summary>How many texts of a row any list or quest needs, counted from the first.</summary>
    private const int MostTexts = 5;

    /// <summary>The key of a quest's title. The game gives keys only to the lines inside a quest.</summary>
    private const string TitleKey = "TITLE";

    /// <summary>The game's lists that a file can translate, by the file's name. The keys are row numbers.</summary>
    private static readonly Dictionary<string, GameList> Lists = new()
    {
        ["ActionTransient"] = new("ActionTransient", 0, TextKind.SkillDescription, "Action"),
        ["ActionComboRouteTransient"] = new("ActionComboRouteTransient", 0, TextKind.SkillDescription, "ActionComboRoute"),
        ["CraftAction"] = new("CraftAction", 1, TextKind.SkillDescription, "CraftAction"),
        ["PetAction"] = new("PetAction", 1, TextKind.SkillDescription, "PetAction"),
        ["BuddyAction"] = new("BuddyAction", 1, TextKind.SkillDescription, "BuddyAction"),
        ["XBMPet.First"] = new("XBMPet", 1, TextKind.SkillDescription, "Pet") { NamesBy = "XBMPet" },
        ["XBMPet.Second"] = new("XBMPet", 2, TextKind.SkillDescription, "Pet") { NamesBy = "XBMPet" },
        ["TraitTransient"] = new("TraitTransient", 0, TextKind.TraitDescription, "Trait"),
        ["Status"] = new("Status", 1, TextKind.StatusDescription, "Status"),
        ["AozActionTransient"] = new("AozActionTransient", 1, TextKind.Spellbook, "Action") { NamesBy = "AozAction" },
        ["AozActionTransient.Details"] = new("AozActionTransient", 0, TextKind.Spellbook, "Action") { NamesBy = "AozAction" },
        ["Addon.SkillTooltip"] = new("Addon", 0, TextKind.SkillLabel, "Addon"),
        ["ActionCategory"] = new("ActionCategory", 0, TextKind.SkillLabel, "ActionCategory"),
        ["GeneralAction"] = new("GeneralAction", 1, TextKind.SkillDescription, "GeneralAction"),
        ["BgcArmyActionTransient"] = new("BgcArmyActionTransient", 0, TextKind.SkillDescription, "BgcArmyAction"),
        ["ContentFinderConditionTransient"] = new("ContentFinderConditionTransient", 0, TextKind.DutyDescription, "ContentFinderCondition") { NameText = 1 },
        ["Addon.ActionsWindow"] = new("Addon", 0, TextKind.ActionsWindow, "Addon"),
        ["ClassJobActionUICategory"] = new("ClassJobActionUICategory", 0, TextKind.ActionsWindow, "ClassJobActionUICategory"),
        ["ClassJobActionUICategory.Details"] = new("ClassJobActionUICategory", 1, TextKind.ActionsWindow, "ClassJobActionUICategory"),
        ["MainCommandCategory"] = new("MainCommandCategory", 0, TextKind.ActionsWindow, "MainCommandCategory"),
        ["MainCommand"] = new("MainCommand", 1, TextKind.ActionsWindow, "MainCommand"),
        ["ExtraCommand"] = new("ExtraCommand", 1, TextKind.ActionsWindow, "ExtraCommand"),
        ["MainCommand.Names"] = new("MainCommand", 0, TextKind.ActionsWindow, "MainCommand"),
        ["ExtraCommand.Names"] = new("ExtraCommand", 0, TextKind.ActionsWindow, "ExtraCommand"),
        ["BgcArmyAction"] = new("BgcArmyAction", 0, TextKind.ActionsWindow, "BgcArmyAction"),
        ["Perform"] = new("Perform", 1, TextKind.ActionsWindow, "Perform") { NameText = 1 },
        ["Addon"] = Interface("Addon"),
        ["AchievementCategory"] = Interface("AchievementCategory"),
        ["AchievementKind"] = Interface("AchievementKind"),
        ["AddonTransient"] = Interface("AddonTransient"),
        ["BannerObtainHintType"] = Interface("BannerObtainHintType"),
        ["BaseParam"] = Interface("BaseParam", 1),
        ["CharaCardDesignCategory"] = Interface("CharaCardDesignCategory"),
        ["CharaCardPlayStyle"] = Interface("CharaCardPlayStyle"),
        ["ChatBubbleType"] = Interface("ChatBubbleType"),
        ["CircleActivity"] = Interface("CircleActivity"),
        ["ClassJobCategory"] = Interface("ClassJobCategory"),
        ["ColorFilter"] = Interface("ColorFilter"),
        ["CompanionMove"] = Interface("CompanionMove"),
        ["CompanyAction"] = Interface("CompanyAction", 1),
        ["ConfigKey"] = Interface("ConfigKey", 1),
        ["ContentRoulette"] = Interface("ContentRoulette", 3),
        ["ContentRoulette.Names"] = Interface("ContentRoulette"),
        ["ContentRoulette.ShortNames"] = Interface("ContentRoulette", 1),
        ["ContentRoulette.Types"] = Interface("ContentRoulette", 4),
        ["ContentsNote"] = Interface("ContentsNote", 1),
        ["ContentsNoteCategory"] = Interface("ContentsNoteCategory"),
        ["ContentType"] = Interface("ContentType"),
        ["ContentUICategory"] = Interface("ContentUICategory"),
        ["DisposalShopFilterType"] = Interface("DisposalShopFilterType"),
        ["EmoteCategory"] = Interface("EmoteCategory"),
        ["FCActivity"] = Interface("FCActivity"),
        ["FCActivityCategory"] = Interface("FCActivityCategory"),
        ["FCAuthority"] = Interface("FCAuthority"),
        ["FCAuthorityCategory"] = Interface("FCAuthorityCategory"),
        ["FCProfile"] = Interface("FCProfile"),
        ["FCReputation"] = Interface("FCReputation"),
        ["FCRights"] = Interface("FCRights", 1),
        ["FCRights.Names"] = Interface("FCRights"),
        ["FieldMarker"] = Interface("FieldMarker"),
        ["FurnitureCatalogCategory"] = Interface("FurnitureCatalogCategory"),
        ["GCShopItemCategory"] = Interface("GCShopItemCategory"),
        ["GroupPoseStampCategory"] = Interface("GroupPoseStampCategory"),
        ["GuidePageString"] = Interface("GuidePageString"),
        ["GuideTitle"] = Interface("GuideTitle"),
        ["HousingAppeal"] = Interface("HousingAppeal"),
        ["HousingMateAuthority"] = Interface("HousingMateAuthority"),
        ["HousingPlacement"] = Interface("HousingPlacement"),
        ["HousingUnplacement"] = Interface("HousingUnplacement"),
        ["HowToCategory"] = Interface("HowToCategory"),
        ["Hud"] = Interface("Hud"),
        ["ItemSearchCategory"] = Interface("ItemSearchCategory"),
        ["ItemSpecialBonus"] = Interface("ItemSpecialBonus"),
        ["ItemSpecialBonus.Sets"] = Interface("ItemSpecialBonus", 1),
        ["ItemUICategory"] = Interface("ItemUICategory"),
        ["JournalSection"] = Interface("JournalSection"),
        ["LogFilter"] = Interface("LogFilter"),
        ["Marker"] = Interface("Marker"),
        ["MateAuthorityCategory"] = Interface("MateAuthorityCategory"),
        ["MinionSkillType"] = Interface("MinionSkillType"),
        ["MultipleHelp"] = Interface("MultipleHelp"),
        ["MultipleHelpString"] = Interface("MultipleHelpString", 1),
        ["MultipleHelpString.Titles"] = Interface("MultipleHelpString"),
        ["NotebookDivisionCategory"] = Interface("NotebookDivisionCategory"),
        ["OrchestrionCategory"] = Interface("OrchestrionCategory"),
        ["PerformTransient"] = Interface("PerformTransient"),
        ["QuestRedoChapterUITab"] = Interface("QuestRedoChapterUITab"),
        ["TofuEditParam"] = Interface("TofuEditParam"),
        ["TofuObjectCategory"] = Interface("TofuObjectCategory"),
        ["TofuPreset"] = Interface("TofuPreset"),
        ["TofuPresetCategory"] = Interface("TofuPresetCategory"),
        ["WebGuidance"] = Interface("WebGuidance", 2),
        ["XBMActionEffectType"] = Interface("XBMActionEffectType"),
        ["XBMActionTarget"] = Interface("XBMActionTarget"),
        ["XBMElement"] = Interface("XBMElement"),
        ["XBMItemType"] = Interface("XBMItemType"),
        ["XBMScoreBonus"] = Interface("XBMScoreBonus", 1),
        ["LogMessage"] = Interface("LogMessage") with { Kind = TextKind.Notification },
    };

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private static readonly MacroStringParseOptions Strict = new(UtfEnumeratorFlags.Default, MacroStringParseExceptionMode.Throw);

    /// <param name="Src">Fingerprint of the English this was translated from.</param>
    private sealed record Entry(string Key, string Src, LineStatus Status, string Text);

    /// <param name="Text">Which of a row's texts is translated.</param>
    /// <param name="Names">The list with the name of what the text describes, in the row with the same number. Null for texts that describe nothing.</param>
    private sealed record GameList(string Sheet, int Text, TextKind Kind, string? Names)
    {
        /// <summary>The list whose first column gives the row in "Names", where that is not the same number.</summary>
        public string? NamesBy { get; init; }

        /// <summary>Which text of the row in "Names" is the name.</summary>
        public int NameText { get; init; }
    }

    private static GameList Interface(string sheet, int text = 0) => new(sheet, text, TextKind.Interface, null);

    private sealed record GameText(string Sheet, uint Row, int Offset, ReadOnlySeString English)
    {
        public TextKind Kind { get; init; }

        public string Label { get; init; } = "";
    }

    /// <summary>The part of the game that one text file translates.</summary>
    /// <param name="Name">For the window.</param>
    /// <param name="Find">The game's text for a key, or null where it has none.</param>
    private sealed record Source(string Name, Func<string, GameText?> Find);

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

    /// <summary>A line with a problem is left out, so the game keeps its own text. The others are not affected.</summary>
    /// <param name="language">The language the game runs in. The text files follow the English in every language.</param>
    public static (List<Pack> Packs, List<string> Problems) Read(string folder, ExcelModule excel, Language language, IReadOnlySet<string> packsOff, bool markDrafts)
    {
        List<Pack> packs = [];
        List<string> problems = [];
        foreach (var file in Directory.EnumerateFiles(folder, "pack.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            try
            {
                var pack = JsonSerializer.Deserialize<Pack>(File.ReadAllText(file), Json) ?? throw new InvalidDataException("The file is empty.");
                packs.Add(packsOff.Contains(pack.Id) ? pack : pack with { Lines = ReadLines(pack, Path.GetDirectoryName(file)!, excel, language, markDrafts, problems) });
            }
            catch (Exception exception)
            {
                problems.Add($"{Path.GetRelativePath(folder, file)}: {exception.Message}");
            }
        }

        return (packs, problems);
    }

    private static List<Line> ReadLines(Pack pack, string folder, ExcelModule excel, Language language, bool markDrafts, List<string> problems)
    {
        List<Line> lines = [];
        foreach (var file in Directory.EnumerateFiles(folder, "*.jsonl").Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileNameWithoutExtension(file);
            Source source;
            string[] entries;
            try
            {
                source = Lists.ContainsKey(name) ? ListSource(excel, name, pack) : QuestSource(excel, name);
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
                    lines.Add(Match(JsonSerializer.Deserialize<Entry>(entries[i], Json)!, source, excel, language, markDrafts));
                }
                catch (Exception exception)
                {
                    problems.Add($"{Path.GetFileName(file)}, line {i + 1}: {exception.Message}");
                }
            }
        }

        return lines;
    }

    private static Line Match(Entry entry, Source source, ExcelModule excel, Language language, bool markDrafts)
    {
        var found = source.Find(entry.Key) ?? throw new InvalidDataException($"The game has no text {entry.Key} in {source.Name}.");
        if (Fingerprint(found.English.Data.Span) != entry.Src)
        {
            throw new InvalidDataException($"The English of {entry.Key} is not the one that was translated. It needs another look.");
        }

        // The game runs these codes, so a slip in a text file must not reach it.
        var englishText = found.English.ToMacroString();
        if (Codes(entry.Text).Except(Codes(englishText)).FirstOrDefault() is { } code)
        {
            throw new InvalidDataException($"{entry.Key} uses \"{code}\", which its English does not have.");
        }

        var text = entry.Text;
        if (markDrafts && entry.Status == LineStatus.Draft)
        {
            // A speaker label such as "(-???-)" has to stay first.
            var start = text.StartsWith("(-", StringComparison.Ordinal) ? text.IndexOf("-)", StringComparison.Ordinal) + 2 : 0;
            text = text.Insert(start, DraftMark);
        }

        return new Line
        {
            Source = source.Name,
            Key = entry.Key,
            Kind = found.Kind,
            Label = found.Label,
            Status = entry.Status,
            Sheet = found.Sheet.ToLowerInvariant(),
            Row = found.Row,
            Offset = found.Offset,
            Original = excel.GetSheet<RawRow>(language, found.Sheet).GetRow(found.Row).ReadString((nuint)found.Offset).Data.ToArray(),
            Replacement = ReadOnlySeString.FromMacroString(text.AsSpan(), Strict).Data.ToArray(),
            EnglishText = Readable(englishText),
            IndonesianText = Readable(entry.Text),
        };
    }

    /// <summary>A quest's title and lines, straight from the game files.</summary>
    private static Source QuestSource(ExcelModule excel, string quest)
    {
        // The lines of "ManSea001_00107" are in the sheet "quest/001/ManSea001_00107", as pairs of key and text.
        // Its title is in row 0x10000 + 107 of the sheet "Quest", as the first text, followed by the quest's name.
        Dictionary<string, GameText> texts = [];
        var sheet = $"quest/{quest[^5..^2]}/{quest}";
        foreach (var row in excel.GetSheet<RawRow>(Language.English, sheet))
        {
            var line = FirstTexts(row, sheet);
            texts[line[0].English.ExtractText()] = line[1];
        }

        var title = FirstTexts(excel.GetSheet<RawRow>(Language.English, "Quest").GetRow(0x10000 + uint.Parse(quest[^5..], CultureInfo.InvariantCulture)), "Quest");
        texts[TitleKey] = title[1].English.ExtractText() == quest ? title[0] : throw new InvalidDataException("The quest's title was not found.");
        return new Source($"{title[0].English.ExtractText()} ({quest})", key =>
        {
            if (!texts.TryGetValue(key, out var text))
            {
                return null;
            }

            var (kind, speaker) = Describe(key);
            return text with { Kind = kind, Label = speaker };
        });
    }

    /// <summary>The texts of one of the <see cref="Lists"/>, straight from the game files.</summary>
    private static Source ListSource(ExcelModule excel, string list, Pack pack)
    {
        var from = Lists[list];
        RawRow? Row(string sheet, uint id) => excel.GetSheet<RawRow>(Language.English, sheet).TryGetRow(id, out var row) ? row : null;
        string Name(uint id)
        {
            if (from.Names is null)
            {
                return "";
            }

            if (from.NamesBy is not null)
            {
                id = Row(from.NamesBy, id) is { } link ? Convert.ToUInt32(link.ReadColumn(0), CultureInfo.InvariantCulture) : 0;
            }

            return Row(from.Names, id) is { } row ? FirstTexts(row, from.Names)[from.NameText].English.ExtractText() : "";
        }

        return new Source($"{pack.Expansion} / {pack.Group} / {pack.Name} ({list})", key =>
            uint.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && Row(from.Sheet, id) is { } row
                ? FirstTexts(row, from.Sheet)[from.Text] with { Kind = from.Kind, Label = Name(id) }
                : null);
    }

    /// <summary>The first <see cref="MostTexts"/> texts of a row.</summary>
    private static GameText[] FirstTexts(RawRow row, string sheet)
        => [.. row.Columns.Where(column => column.Type == ExcelColumnDataType.String).Take(MostTexts)
            .Select(column => new GameText(sheet, row.RowId, column.Offset, row.ReadString((nuint)column.Offset)))];

    internal static string Fingerprint(ReadOnlySpan<byte> english) => Convert.ToHexStringLower(SHA256.HashData(english))[..16];

    private static IEnumerable<string> Codes(string text) => CodePattern().Matches(text).Select(match => match.Value);

    /// <summary>For the window: real line breaks, and no colour codes, which would bury the text of a skill.</summary>
    private static string Readable(string text) => ColourPattern().Replace(text, "").Replace("<br>", "\n", StringComparison.Ordinal);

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

    // The codes, and the values they take from the game, such as "if" and "gnum72" in "<if([gnum72>=84],180,150)>".
    // "\<sigh>" is plain text: only an unescaped bracket starts a code.
    [GeneratedRegex(@"(?<=(?<!\\)<)(?:-->|[a-z0-9]+)|\b[gl](?:num|str)\d+\b")]
    private static partial Regex CodePattern();

    [GeneratedRegex(@"<(?:edge)?colortype\(\w+\)>")]
    private static partial Regex ColourPattern();
}
