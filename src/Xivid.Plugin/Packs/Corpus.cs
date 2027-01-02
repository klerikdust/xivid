// Copyright (C) 2026 klerikdust. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Lumina.Data;
using Lumina.Data.Structs.Excel;
using Lumina.Excel;
using Lumina.Text;
using Lumina.Text.Parse;
using Lumina.Text.ReadOnly;

namespace Xivid.Packs;

/// <summary>A folder of text files that is switched on and off as one.</summary>
internal sealed record Pack(string Id, string Expansion, string Group, string Name)
{
    /// <summary>Empty while the pack is off: its files are not opened then.</summary>
    [JsonIgnore]
    public IReadOnlyList<Line> Lines { get; init; } = [];

    /// <summary>How many of the lines are reviewed.</summary>
    [JsonIgnore]
    public int Reviewed { get; init; }
}

/// <summary>Reads the text files and matches each line with the English in the player's own game files.</summary>
internal static partial class Corpus
{
    /// <summary>Put before a draft when drafts are marked. The game's own texts use it, so its fonts have it.</summary>
    public const string DraftMark = "※ ";

    /// <summary>The key of a quest's title. The game gives keys only to the lines inside a quest.</summary>
    private const string TitleKey = "TITLE";

    private static readonly SheetName QuestList = new("Quest");

    /// <summary>
    /// How to read the game's lists, by the name of the file that translates them. A list that is not named here holds
    /// texts of the interface, and its first text is the one meant. The keys are row numbers. A key such as "120.1"
    /// is another text of that row, counted from 0.
    /// </summary>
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
        ["BaseParam"] = Interface("BaseParam", 1),
        ["CompanyAction"] = Interface("CompanyAction", 1),
        ["ConfigKey"] = Interface("ConfigKey", 1),
        ["ContentRoulette"] = Interface("ContentRoulette", 3),
        ["ContentRoulette.Names"] = Interface("ContentRoulette"),
        ["ContentRoulette.ShortNames"] = Interface("ContentRoulette", 1),
        ["ContentRoulette.Types"] = Interface("ContentRoulette", 4),
        ["ContentsNote"] = Interface("ContentsNote", 1),
        ["FCRights"] = Interface("FCRights", 1),
        ["FCRights.Names"] = Interface("FCRights"),
        ["ItemSpecialBonus.Sets"] = Interface("ItemSpecialBonus", 1),
        ["MultipleHelpString"] = Interface("MultipleHelpString", 1),
        ["MultipleHelpString.Titles"] = Interface("MultipleHelpString"),
        ["WebGuidance"] = Interface("WebGuidance", 2),
        ["XBMScoreBonus"] = Interface("XBMScoreBonus", 1),
        ["LogMessage"] = Interface("LogMessage") with { Kind = TextKind.Notification },
        ["AirshipExplorationLog"] = Interface("AirshipExplorationLog") with { Kind = TextKind.Notification },
        ["SubmarineExplorationLog"] = Interface("SubmarineExplorationLog") with { Kind = TextKind.Notification },
        ["FishingSpot"] = Interface("FishingSpot") with { Kind = TextKind.Notification },
        ["TextCommand"] = Interface("TextCommand", 2),
        ["CustomTalk"] = Interface("CustomTalk", 31),
        ["ChocoboRaceAbility"] = Interface("ChocoboRaceAbility", 1),
        ["ChocoboRaceItem"] = Interface("ChocoboRaceItem", 1),
        ["TripleTriadRule"] = Interface("TripleTriadRule", 1),
        ["GoldSaucerArcadeMachine"] = Interface("GoldSaucerArcadeMachine", 1),
        ["CompleteJournal"] = Interface("CompleteJournal") with { Kind = TextKind.QuestTitle },
        ["DefaultTalk"] = new("DefaultTalk", 0, TextKind.Conversation, null),
        ["GoldSaucerTalk"] = new("GoldSaucerTalk", 0, TextKind.Conversation, null),
        ["HalloweenNpcSelect"] = new("HalloweenNpcSelect", 0, TextKind.Conversation, null),
        ["Warp"] = new("Warp", 0, TextKind.Conversation, null),
        ["AnimaWeapon5SpiritTalkParam"] = new("AnimaWeapon5SpiritTalkParam", 0, TextKind.Conversation, null),
        ["AnimaWeaponFUITalkParam"] = new("AnimaWeaponFUITalkParam", 0, TextKind.Conversation, null),
        ["HWDAnnounce"] = new("HWDAnnounce", 0, TextKind.Conversation, null),
        ["HWDInfoBoardArticleTransient"] = new("HWDInfoBoardArticleTransient", 0, TextKind.Conversation, null),
        ["NpcYell"] = new("NpcYell", 0, TextKind.Shout, null),
        ["Balloon"] = new("Balloon", 0, TextKind.Shout, null),
        ["InstanceContentTextData"] = new("InstanceContentTextData", 0, TextKind.DutyText, null),
        ["PublicContentTextData"] = new("PublicContentTextData", 0, TextKind.DutyText, null),
        ["ContentTalk"] = new("ContentTalk", 0, TextKind.DutyText, null),
        ["GimmickBill"] = new("GimmickBill", 0, TextKind.DutyText, null),
        ["GimmickYesNo"] = new("GimmickYesNo", 0, TextKind.DutyText, null),
        ["GuildOrder"] = new("GuildOrder", 0, TextKind.DutyText, null),
        ["PartyContentTextData"] = new("PartyContentTextData", 0, TextKind.DutyText, null),
        ["DpsChallenge"] = Interface("DpsChallenge", 1),
        ["DynamicEvent"] = new("DynamicEvent", 1, TextKind.DutyText, "DynamicEvent"),
        ["DynamicEventSingleBattle"] = new("DynamicEventSingleBattle", 0, TextKind.DutyText, null),
        ["MYCWarResultNotebook"] = new("MYCWarResultNotebook", 2, TextKind.Achievement, "MYCWarResultNotebook") { NameText = 1 },
        ["SkyIsland2Mission"] = new("SkyIsland2Mission", 0, TextKind.DutyText, null),
        ["SkyIsland2MissionDetail"] = new("SkyIsland2MissionDetail", 0, TextKind.DutyText, null),
        ["Fate"] = new("Fate", 1, TextKind.Fate, "Fate"),
        ["FateEvent"] = new("FateEvent", 0, TextKind.Fate, null),
        ["Leve"] = new("Leve", 1, TextKind.Levequest, "Leve"),
        ["LeveClient"] = new("LeveClient", 0, TextKind.Levequest, null),
        ["GuildleveAssignmentTalk"] = new("GuildleveAssignmentTalk", 0, TextKind.Levequest, null),
        ["CraftLeveTalk"] = new("CraftLeveTalk", 0, TextKind.Levequest, null),
        ["LeveString"] = new("LeveString", 0, TextKind.Levequest, null),
        ["Item"] = new("Item", 2, TextKind.ItemDescription, "Item") { NameText = 3 },
        ["EventItemHelp"] = new("EventItemHelp", 0, TextKind.ItemDescription, "EventItem") { NameText = 2 },
        ["FishParameter"] = new("FishParameter", 0, TextKind.ItemDescription, null),
        ["SpearfishingItem"] = new("SpearfishingItem", 0, TextKind.ItemDescription, null),
        ["CompanionTransient"] = new("CompanionTransient", 0, TextKind.ItemDescription, "Companion"),
        ["MountTransient"] = new("MountTransient", 0, TextKind.ItemDescription, "Mount"),
        ["OrnamentTransient"] = new("OrnamentTransient", 0, TextKind.ItemDescription, "Ornament"),
        ["Glasses"] = new("Glasses", 2, TextKind.ItemDescription, "Glasses") { NameText = 3 },
        ["Orchestrion"] = new("Orchestrion", 1, TextKind.ItemDescription, "Orchestrion"),
        ["TripleTriadCard"] = new("TripleTriadCard", 2, TextKind.ItemDescription, "TripleTriadCard"),
        ["DeepDungeonItem"] = new("DeepDungeonItem", 3, TextKind.ItemDescription, "DeepDungeonItem") { NameText = 2 },
        ["DeepDungeonMagicStone"] = new("DeepDungeonMagicStone", 3, TextKind.ItemDescription, "DeepDungeonMagicStone") { NameText = 2 },
        ["DeepDungeonEquipment"] = new("DeepDungeonEquipment", 3, TextKind.ItemDescription, "DeepDungeonEquipment") { NameText = 2 },
        ["DeepDungeonDemiclone"] = new("DeepDungeonDemiclone", 3, TextKind.ItemDescription, "DeepDungeonDemiclone") { NameText = 2 },
        ["Achievement"] = new("Achievement", 1, TextKind.Achievement, "Achievement"),
        ["Adventure"] = new("Adventure", 1, TextKind.Achievement, "Adventure"),
    };

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    /// <summary>Length of the "src" of an entry: the start of the SHA-256 of the English.</summary>
    private const int FingerprintLength = 16;

    /// <summary>How many files are read at the same time. The game needs the rest of the processor.</summary>
    private static readonly ParallelOptions AtOnce = new() { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 4) };

    private static readonly MacroStringParseOptions Strict = new(UtfEnumeratorFlags.Default, MacroStringParseExceptionMode.Throw);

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

    /// <param name="Language">The language the game runs in. The text files follow the English in every language.</param>
    /// <param name="Sheets">The names of the game's lists, such as "custom/000/RegFstAdvGuild_00005", by their last part. Where two share it, the second has its folder before it.</param>
    private sealed record GameFiles(ExcelModule Excel, Language Language, IReadOnlyDictionary<string, string> Sheets)
    {
        /// <summary>The bytes of each code met so far, such as "&lt;br&gt;".</summary>
        public ConcurrentDictionary<string, byte[]> Codes { get; } = new();
    }

    private readonly record struct GameText(SheetName Sheet, uint Row, ushort Offset, ReadOnlySeString English)
    {
        public TextKind Kind { get; init; }

        public string Label { get; init; } = "";
    }

    /// <summary>The name of a list in the game files, and the same in lower case for the engine.</summary>
    private sealed record SheetName(string InFiles)
    {
        public string Lower { get; } = InFiles.ToLowerInvariant();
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
    public static (List<Pack> Packs, List<string> Problems) Read(string folder, ExcelModule excel, Language language, IReadOnlySet<string> packsOff, bool markDrafts)
    {
        List<Pack> packs = [];
        List<string> problems = [];
        List<(int Pack, FileInfo File)> files = [];
        foreach (var file in Directory.EnumerateFiles(folder, "pack.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            try
            {
                var pack = JsonSerializer.Deserialize<Pack>(File.ReadAllText(file), Json) ?? throw new InvalidDataException("The file is empty.");
                if (!packsOff.Contains(pack.Id))
                {
                    files.AddRange(new DirectoryInfo(Path.GetDirectoryName(file)!).EnumerateFiles("*.jsonl")
                        .OrderBy(lines => lines.FullName, StringComparer.Ordinal).Select(lines => (packs.Count, lines)));
                }

                packs.Add(pack);
            }
            catch (Exception exception)
            {
                problems.Add($"{Path.GetRelativePath(folder, file)}: {exception.Message}");
            }
        }

        // The largest files first, one by one, so that no processor is left with a large one at the end.
        var game = new GameFiles(excel, language, SheetsByLastPart(excel));
        var read = new (List<Line> Lines, List<string> Problems)[files.Count];
        var order = Enumerable.Range(0, files.Count).OrderByDescending(i => files[i].File.Length).ToArray();
        Parallel.ForEach(
            Partitioner.Create(order, EnumerablePartitionerOptions.NoBuffering),
            AtOnce,
            i => read[i] = ReadFile(packs[files[i].Pack], files[i].File.FullName, game, markDrafts));

        problems.AddRange(read.SelectMany(file => file.Problems));
        foreach (var own in Enumerable.Range(0, files.Count).GroupBy(i => files[i].Pack))
        {
            Line[] lines = [.. own.SelectMany(i => read[i].Lines)];
            packs[own.Key] = packs[own.Key] with { Lines = lines, Reviewed = lines.Count(line => line.Status == LineStatus.Reviewed) };
        }

        return (packs, problems);
    }

    private static Dictionary<string, string> SheetsByLastPart(ExcelModule excel)
    {
        Dictionary<string, string> sheets = [];
        foreach (var sheet in excel.SheetNames.OrderBy(sheet => sheet.Contains('/')))
        {
            var last = sheet[(sheet.LastIndexOf('/') + 1)..];
            if (!sheets.TryAdd(last, sheet))
            {
                // A conversation can have the name of a list: "leve/GuildleveAssignment" is in "leve.GuildleveAssignment.jsonl".
                sheets.TryAdd($"{sheet[..sheet.IndexOf('/')]}.{last}", sheet);
            }
        }

        return sheets;
    }

    private static (List<Line> Lines, List<string> Problems) ReadFile(Pack pack, string file, GameFiles game, bool markDrafts)
    {
        List<Line> lines = [];
        List<string> problems = [];
        var name = Path.GetFileNameWithoutExtension(file);
        Source source;
        byte[] content;
        try
        {
            source = Lists.TryGetValue(name, out var list) ? ListSource(game.Excel, name, list, pack)
                : !game.Sheets.TryGetValue(name, out var sheet) ? throw new InvalidDataException("The game has no list of this name.")
                : !sheet.Contains('/') ? ListSource(game.Excel, name, Interface(sheet), pack)
                : sheet.StartsWith("quest/", StringComparison.Ordinal) ? QuestSource(game.Excel, name, sheet, pack)
                : ScriptSource(game.Excel, name, sheet, pack);
            content = File.ReadAllBytes(file);
        }
        catch (Exception exception)
        {
            return ([], [$"{Path.GetFileName(file)}: {exception.Message}"]);
        }

        var texts = new TextPool();
        ReadOnlySpan<byte> rest = content;
        if (rest.StartsWith("\uFEFF"u8))
        {
            rest = rest[3..];
        }

        for (var number = 1; rest.Length > 0; number++)
        {
            var end = rest.IndexOf((byte)'\n');
            var entry = (end < 0 ? rest : rest[..end]).Trim(" \t\r"u8);
            rest = end < 0 ? [] : rest[(end + 1)..];
            if (entry.Length == 0)
            {
                continue;
            }

            try
            {
                lines.Add(Match(Entry.Read(entry), source, game, markDrafts, texts));
            }
            catch (Exception exception)
            {
                problems.Add($"{Path.GetFileName(file)}, line {number}: {exception.Message}");
            }
        }

        texts.Finish();
        return (lines, problems);
    }

    /// <summary>One line of a text file.</summary>
    /// <param name="Src">Fingerprint of the English this was translated from.</param>
    /// <param name="Text">In UTF-8, as both the files and the game have it.</param>
    private readonly record struct Entry(string Key, string Src, LineStatus Status, byte[] Text)
    {
        /// <summary>Written out, since there are hundreds of thousands of them and the serializer takes several times as long.</summary>
        public static Entry Read(ReadOnlySpan<byte> json)
        {
            string? key = null, src = null;
            LineStatus? status = null;
            byte[]? text = null;
            var reader = new Utf8JsonReader(json);
            reader.Read();
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new InvalidDataException("This is not an entry.");
            }

            while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
            {
                if (reader.ValueTextEquals("key"u8))
                {
                    reader.Read();
                    key = reader.GetString();
                }
                else if (reader.ValueTextEquals("src"u8))
                {
                    reader.Read();
                    src = reader.GetString();
                }
                else if (reader.ValueTextEquals("status"u8))
                {
                    reader.Read();
                    status = reader.ValueTextEquals("draft"u8) ? LineStatus.Draft
                        : reader.ValueTextEquals("reviewed"u8) ? LineStatus.Reviewed
                        : Enum.TryParse<LineStatus>(reader.GetString(), ignoreCase: true, out var known) && Enum.IsDefined(known) ? known
                        : throw new InvalidDataException($"The status \"{reader.GetString()}\" is not known.");
                }
                else if (reader.ValueTextEquals("text"u8))
                {
                    reader.Read();
                    var copy = new byte[reader.ValueSpan.Length];
                    var length = reader.CopyString(copy);
                    text = length == copy.Length ? copy : copy[..length];
                }
                else
                {
                    reader.Skip();
                }
            }

            // Also finds anything that follows the entry.
            while (reader.Read())
            {
            }

            return key is not null && src is not null && status is { } found && text is not null
                ? new Entry(key, src, found, text)
                : throw new InvalidDataException("An entry needs a key, src, status and text.");
        }
    }

    private static Line Match(Entry entry, Source source, GameFiles game, bool markDrafts, TextPool texts)
    {
        var found = source.Find(entry.Key) ?? throw new InvalidDataException($"The game has no text {entry.Key} in {source.Name}.");
        var english = found.English.Data.Span;
        if (!HasFingerprint(english, entry.Src))
        {
            throw new InvalidDataException($"The English of {entry.Key} is not the one that was translated. It needs another look.");
        }

        var mark = markDrafts && entry.Status == LineStatus.Draft;
        var text = mark ? Marked(entry.Text) : entry.Text;
        var replacement = text.AsSpan().ContainsAny("<\\"u8) ? Encode(text, found.English, entry.Key, game.Codes) : text;
        var original = game.Language == Language.English ? english
            : game.Excel.GetSheet<RawRow>(game.Language, found.Sheet.InFiles).GetRow(found.Row).ReadString(found.Offset).Data.Span;
        var start = texts.Add(original);
        texts.Add(replacement);
        return new Line(texts, start, original.Length, replacement.Length)
        {
            Source = source.Name,
            Label = found.Label,
            Sheet = found.Sheet.Lower,
            Row = found.Row,
            Offset = found.Offset,
            Kind = found.Kind,
            Status = entry.Status,
        };
    }

    /// <summary>A quest's title and lines, straight from the game files.</summary>
    private static Source QuestSource(ExcelModule excel, string quest, string sheet, Pack pack)
    {
        // The title of "ManSea001_00107" is in row 0x10000 + 107 of the sheet "Quest", as the first text, followed by
        // the quest's name. A few scripts, such as the arrival in the first city, have no title there.
        var texts = Script(excel, sheet);
        var name = $"{pack.Expansion} / {pack.Group} / {pack.Name} ({quest})";
        if (excel.GetSheet<RawRow>(Language.English, "Quest").TryGetRow(0x10000 + uint.Parse(quest[^5..], CultureInfo.InvariantCulture), out var row)
            && Text(row, QuestList, 1)?.English.ExtractText() == quest && Text(row, QuestList, 0) is { } title)
        {
            texts[TitleKey] = title;
            name = $"{title.English.ExtractText()} ({quest})";
        }

        return new Source(name, key =>
        {
            if (!texts.TryGetValue(key, out var text))
            {
                return null;
            }

            var (kind, speaker) = Describe(key);
            return text with { Kind = kind, Label = speaker };
        });
    }

    /// <summary>The lines of a cutscene, a duty or a conversation outside quests, straight from the game files.</summary>
    private static Source ScriptSource(ExcelModule excel, string name, string sheet, Pack pack)
    {
        var kind = sheet[..sheet.IndexOf('/')] switch
        {
            "cut_scene" or "opening" => TextKind.Cutscene,
            "content" or "dungeon" or "guild_order" or "raid" => TextKind.DutyText,
            "leve" => TextKind.Levequest,
            _ => TextKind.Conversation,
        };
        var texts = Script(excel, sheet);
        return new Source($"{pack.Expansion} / {pack.Group} / {pack.Name} ({name})", key =>
        {
            if (!texts.TryGetValue(key, out var text))
            {
                return null;
            }

            // The menus and system messages of these files are named freely, so only what looks like a speaker is one.
            var speaker = KeyPattern().Match(key).Groups[1].Value;
            var isSpeaker = speaker.Length > 0 && !speaker.Contains('_') && !SystemPattern().IsMatch(speaker) && !ChoicePattern().IsMatch(speaker);
            return text with { Kind = kind, Label = isSpeaker ? speaker[0] + speaker[1..].ToLowerInvariant() : "" };
        });
    }

    /// <summary>The texts of a list whose rows are pairs of key and text, by key.</summary>
    private static Dictionary<string, GameText> Script(ExcelModule excel, string sheet)
    {
        Dictionary<string, GameText> texts = [];
        var name = new SheetName(sheet);
        foreach (var row in excel.GetSheet<RawRow>(Language.English, sheet))
        {
            if (Text(row, name, 0) is { } key && Text(row, name, 1) is { } text)
            {
                texts[Encoding.UTF8.GetString(key.English.Data.Span)] = text;
            }
        }

        return texts;
    }

    /// <summary>The texts of one of the <see cref="Lists"/>, straight from the game files.</summary>
    private static Source ListSource(ExcelModule excel, string name, GameList from, Pack pack)
    {
        var sheetName = new SheetName(from.Sheet);
        var namesName = new SheetName(from.Names ?? "");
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

            return Row(from.Names, id) is { } row ? Text(row, namesName, from.NameText)?.English.ExtractText() ?? "" : "";
        }

        return new Source($"{pack.Expansion} / {pack.Group} / {pack.Name} ({name})", key =>
        {
            var parts = key.Split('.');
            var text = from.Text;
            return parts.Length <= 2 && uint.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var id)
                && (parts.Length == 1 || int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out text))
                && Row(from.Sheet, id) is { } row && Text(row, sheetName, text) is { } found
                    ? found with { Kind = from.Kind, Label = Name(id) }
                    : null;
        });
    }

    /// <summary>One of the texts of a row, counted from 0, or null when it has fewer.</summary>
    private static GameText? Text(RawRow row, SheetName sheet, int index)
    {
        var columns = row.Columns;
        for (var i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            if (column.Type == ExcelColumnDataType.String && index-- == 0)
            {
                return new GameText(sheet, row.RowId, column.Offset, row.ReadString((nuint)column.Offset));
            }
        }

        return null;
    }

    private static bool HasFingerprint(ReadOnlySpan<byte> english, string expected)
    {
        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        Span<char> text = stackalloc char[FingerprintLength];
        SHA256.HashData(english, hash);
        return Convert.TryToHexStringLower(hash[..(FingerprintLength / 2)], text, out _) && text.SequenceEqual(expected);
    }

    /// <summary>A speaker label such as "(-???-)" has to stay first.</summary>
    private static byte[] Marked(ReadOnlySpan<byte> text)
    {
        var after = text.StartsWith("(-"u8) ? text.IndexOf("-)"u8) + 2 : 0;
        return [.. text[..after], .. Encoding.UTF8.GetBytes(DraftMark), .. text[after..]];
    }

    /// <summary>
    /// The bytes the game needs for a text with codes, such as "&lt;br&gt;". Only the codes go through the library, and each
    /// of them once: that takes a hundred times as long as the rest, and most texts use the same few hundred.
    /// </summary>
    private static byte[] Encode(ReadOnlySpan<byte> text, ReadOnlySeString english, string key, ConcurrentDictionary<string, byte[]> encoded)
    {
        List<string>? known = null;
        var result = new ArrayBufferWriter<byte>(text.Length + 16);
        while (text.Length > 0)
        {
            var next = text.IndexOfAny((byte)'<', (byte)'\\');
            result.Write(next < 0 ? text : text[..next]);
            if (next < 0)
            {
                break;
            }

            // "\<" is a bracket of the text itself.
            text = text[next..];
            var escaped = text[0] == '\\';
            var end = !escaped ? EndOfCode(text) : text.Length > 1 && text[1] < 0x80 ? 2 : 1;
            var code = Encoding.UTF8.GetString(text[..end]);
            if (!encoded.TryGetValue(code, out var bytes))
            {
                bytes = encoded[code] = ReadOnlySeString.FromMacroString(code.AsSpan(), Strict).Data.ToArray();
            }

            // The game runs these codes, so a slip in a text file must not reach it.
            if (!escaped && english.Data.Span.IndexOf(bytes) < 0)
            {
                known ??= Codes(english.ToMacroString());
                if (Codes(code).Find(part => !known.Contains(part)) is { } stray)
                {
                    throw new InvalidDataException($"{key} uses \"{stray}\", which its English does not have.");
                }
            }

            result.Write(bytes);
            text = text[end..];
        }

        return result.WrittenSpan.ToArray();
    }

    /// <summary>
    /// Where the code at the start of a text ends. It can hold texts with codes of their own, and comparisons such as
    /// "[gnum72>=84]". An end that is found too early leaves half a code, which the library does not take.
    /// </summary>
    private static int EndOfCode(ReadOnlySpan<byte> text)
    {
        var (depth, inBrackets) = (0, false);
        for (var i = 0; i < text.Length; i++)
        {
            switch (text[i])
            {
                case (byte)'\\':
                    i++;
                    break;
                case (byte)'[':
                    inBrackets = true;
                    break;
                case (byte)']':
                    inBrackets = false;
                    break;
                case (byte)'<' when !inBrackets:
                    depth++;
                    break;
                case (byte)'>' when !inBrackets && --depth == 0:
                    return i + 1;
            }
        }

        return text.Length;
    }

    private static List<string> Codes(string text)
    {
        List<string> codes = [];
        foreach (var match in CodePattern().EnumerateMatches(text))
        {
            codes.Add(text.Substring(match.Index, match.Length));
        }

        return codes;
    }

    /// <summary>A text for the window: with real line breaks, and without colour codes, which would bury the text of a skill.</summary>
    public static string Readable(ReadOnlySpan<byte> text)
        => ColourPattern().Replace(new ReadOnlySeString(text).ToMacroString(), "").Replace("<br>", "\n", StringComparison.Ordinal);

    /// <summary>The English of a line, for the window. It comes from the game files each time.</summary>
    public static string EnglishOf(Line line, ExcelModule excel)
        => Readable(excel.GetSheet<RawRow>(Language.English, line.Sheet).GetRow(line.Row).ReadString(line.Offset).Data.Span);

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
            var name when SystemPattern().IsMatch(name) => (TextKind.System, ""),
            var name when ChoicePattern().IsMatch(name) => (TextKind.Choice, ""),
            { Length: > 0 } speaker => (TextKind.Dialogue, speaker[0] + speaker[1..].ToLowerInvariant()),
            _ => throw new InvalidDataException($"{key} is not a key this version knows."),
        };
    }

    // The game writes a few keys in another way: "TEXT_ClsAcn101_00457_...", "TEXT_SUBSEA117_00414AHTBYRM_...".
    // Lines during a fight are "QIB_001_OBORO_BATTLETALK_DEAD", its objectives "QIB_001_TODO" or "QIB_TODO001".
    [GeneratedRegex(@"^TEXT_[A-Za-z0-9]+_\d{5}_?(?:QIB_)?(?:SCENE\d+_)?(?:\d+_)?(.+?)(?:_BATTLETALK.*)?(?:(?<=TODO)\d+)?(?:_\d+)*$")]
    private static partial Regex KeyPattern();

    // Messages of the game itself, with the game's own spelling mistakes, and the question of a yes-or-no window.
    [GeneratedRegex("^(?:SYS|SYSTEM|SYSTEMS|SYSYTEM|SYSTE|SISTEM|SYSMES|POPMESSAGE|(?:POP|ACCESS|RECTERROR)_MESSAGE|CHOCOBO_PROMPT_.+|.+_YESNO_TITLE)$")]
    private static partial Regex SystemPattern();

    // "Q1" and "A2", also after a name, and the two answers of a yes-or-no window.
    [GeneratedRegex(@"^(?:.+_)?[QA]\d+$|_YESNO_(?:YES|NO)$")]
    private static partial Regex ChoicePattern();

    // The codes, and the values they take from the game, such as "if" and "gnum72" in "<if([gnum72>=84],180,150)>".
    // "\<sigh>" is plain text: only an unescaped bracket starts a code.
    [GeneratedRegex(@"(?<=(?<!\\)<)(?:-->|[a-z0-9]+)|\b[gl](?:num|str)\d+\b")]
    private static partial Regex CodePattern();

    [GeneratedRegex(@"<(?:edge)?colortype\(\w+\)>")]
    private static partial Regex ColourPattern();
}
