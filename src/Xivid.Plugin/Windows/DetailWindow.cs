// Copyright (C) 2026 klerikdust. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Xivid.Packs;

namespace Xivid.Windows;

/// <summary>
/// For testing and reviewing the text, opened with "/xivid detail": a switch for every pack and type of text, and every
/// line with its English beside it. Players have the few switches of <see cref="MainWindow"/>.
/// </summary>
internal sealed class DetailWindow : Window
{
    private static readonly (TextKind Kind, string Label)[] Kinds =
    [
        (TextKind.Dialogue, "Dialogue"),
        (TextKind.Choice, "Choices"),
        (TextKind.Journal, "Journal"),
        (TextKind.Objective, "Objectives"),
        (TextKind.System, "System messages"),
        (TextKind.QuestTitle, "Quest titles"),
        (TextKind.SkillDescription, "Skill descriptions"),
        (TextKind.SkillLabel, "Skill types, range, cast and recast"),
        (TextKind.ActionsWindow, "Actions & Traits window, commands"),
        (TextKind.TraitDescription, "Trait descriptions"),
        (TextKind.StatusDescription, "Buffs and debuffs"),
        (TextKind.Spellbook, "Blue magic spellbook"),
        (TextKind.Interface, "Other windows and menus"),
        (TextKind.Notification, "Notifications and errors"),
        (TextKind.DutyDescription, "Duty descriptions"),
        (TextKind.DutyText, "Texts inside duties"),
        (TextKind.Cutscene, "Cutscenes"),
        (TextKind.Conversation, "NPC talk outside quests"),
        (TextKind.Shout, "Shouts and speech balloons"),
        (TextKind.Fate, "FATEs"),
        (TextKind.Levequest, "Levequests"),
        (TextKind.ItemDescription, "Item descriptions"),
        (TextKind.Achievement, "Achievements and collections"),
    ];

    private const int KindColumns = 3;

    /// <summary>The table draws every row it is given, on every frame, and a pack can have more than a thousand.</summary>
    private const int MostRows = 200;

    private static readonly string[] Expansions = ["A Realm Reborn", "Heavensward", "Stormblood", "Shadowbringers", "Endwalker", "Dawntrail"];

    private readonly Translation _translation;
    private readonly Configuration _configuration;
    private object? _sources;
    private string _source = "";
    private string _search = "";
    private (IGrouping<string, Line>? Source, List<Row> Rows) _chosen = (null, []);
    private (object? Rows, string Search, List<Row> Lines) _found = (null, "", []);

    private sealed record Row(Line Line, string English, string Indonesian);

    public DetailWindow(Translation translation, Configuration configuration)
        : base("xivid detail")
    {
        _translation = translation;
        _configuration = configuration;
        Size = new Vector2(860, 640);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(560, 360), MaximumSize = new Vector2(float.MaxValue) };
    }

    public override void Draw()
    {
        Switch("Show Indonesian text", _configuration.Enabled, on => _configuration.Enabled = on);
        if (_translation.Failure is { } failure)
        {
            Wrapped(failure, ImGuiColors.DalamudRed);
        }
        else
        {
            Wrapped(_translation.Status, ImGuiColors.DalamudGrey);
        }

        DrawPacks();
        DrawKinds();
        DrawReview();
        DrawProblems();
        DrawLines();
    }

    private void DrawPacks()
    {
        Header("Text packs");
        foreach (var expansion in _translation.Packs.GroupBy(pack => pack.Expansion).OrderBy(packs => Array.IndexOf(Expansions, packs.Key)))
        {
            using var outer = Fold(expansion.Key, expansion);
            if (!outer)
            {
                continue;
            }

            foreach (var group in expansion.GroupBy(pack => pack.Group))
            {
                using var inner = Fold(group.Key, group);
                if (!inner)
                {
                    continue;
                }

                foreach (var pack in group)
                {
                    var share = pack.Lines.Count == 0 ? "off" : $"{pack.Reviewed} of {pack.Lines.Count} lines reviewed";
                    Switch(
                        $"{pack.Name} ({share})###{pack.Id}",
                        !_configuration.PacksOff.Contains(pack.Id),
                        on => Set(_configuration.PacksOff, pack.Id, on),
                        reread: true);
                }
            }
        }
    }

    /// <summary>A fold over some packs. While it is open, it starts with two buttons for all of them.</summary>
    private ImRaii.TreeNodeDisposable Fold(string name, IEnumerable<Pack> packs)
    {
        var fold = ImRaii.TreeNode($"{name} ({packs.Count(pack => !_configuration.PacksOff.Contains(pack.Id))} of {packs.Count()} on)###{name}");
        if (!fold)
        {
            return fold;
        }

        foreach (var (label, on) in new[] { ("All on", true), ("All off", false) })
        {
            if (ImGui.SmallButton(label))
            {
                foreach (var pack in packs)
                {
                    Set(_configuration.PacksOff, pack.Id, on);
                }

                _translation.SwitchesChanged(reread: true);
            }

            ImGui.SameLine();
        }

        ImGui.NewLine();
        return fold;
    }

    private void DrawKinds()
    {
        Header("Types of text");
        var style = ImGui.GetStyle();
        var left = 0f;
        for (var i = 0; i < Kinds.Length; i++)
        {
            // Each column starts after the longest label of the one before it.
            var column = i % KindColumns;
            if (column == 0)
            {
                left = style.WindowPadding.X;
            }
            else
            {
                left += ImGui.GetFrameHeight() + style.ItemInnerSpacing.X + (style.ItemSpacing.X * 2)
                    + Kinds.Where((_, at) => at % KindColumns == column - 1).Max(kind => ImGui.CalcTextSize(kind.Label).X);
                ImGui.SameLine(left);
            }

            var (kind, label) = Kinds[i];
            Switch(label, !_configuration.KindsOff.Contains(kind), on => Set(_configuration.KindsOff, kind, on));
        }

        // An English game has these names already.
        if (_translation.SkillNames is { Count: > 0 } names)
        {
            Switch(
                $"English skill names ({names.Count(name => name.InUse > 0):N0} of {names.Count:N0} in use)###{TextKind.SkillName}",
                !_configuration.KindsOff.Contains(TextKind.SkillName),
                on => Set(_configuration.KindsOff, TextKind.SkillName, on));
            Wrapped("Macros find a skill by the name the game shows, so they need the English name while this is on.", ImGuiColors.DalamudGrey);
        }
    }

    private void DrawReview()
    {
        Header("Review");
        Switch("Reviewed lines only", _configuration.ReviewedOnly, on => _configuration.ReviewedOnly = on);
        Switch($"Mark drafts on screen with {Corpus.DraftMark}", _configuration.MarkDrafts, on => _configuration.MarkDrafts = on, reread: true);
        if (ImGui.Button("Reload text files"))
        {
            _translation.Reload();
        }

        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextDisabled("Text already on screen changes when the game draws it again.");
    }

    private void DrawProblems()
    {
        if (_translation.Problems is not { Count: > 0 } problems)
        {
            return;
        }

        Header($"Problems in the text files: {problems.Count}. These lines are not translated.");
        foreach (var problem in problems.Take(10))
        {
            Wrapped(problem, ImGuiColors.DalamudOrange);
        }
    }

    private void DrawLines()
    {
        var sources = _translation.Sources;
        if (sources.Count == 0)
        {
            return;
        }

        Header("Lines");
        var chosen = _chosen.Source;
        if (chosen is null || chosen.Key != _source || !ReferenceEquals(_sources, sources))
        {
            // The lines hold no text that can be shown, so it is made once for those chosen.
            chosen = sources.FirstOrDefault(source => source.Key == _source) ?? sources[0];
            (_sources, _source) = (sources, chosen.Key);
            _chosen = (chosen, [.. chosen.Select(line => new Row(line, _translation.English(line), Corpus.Readable(line.Replacement)))]);
        }

        ImGui.SetNextItemWidth(-1);
        using (var combo = ImRaii.Combo("##source", chosen.Key))
        {
            if (combo)
            {
                foreach (var source in sources)
                {
                    if (ImGui.Selectable(source.Key, source == chosen))
                    {
                        _source = source.Key;
                    }
                }
            }
        }

        ImGui.SetNextItemWidth(-1);
        ImGui.InputTextWithHint("##search", "Search these lines by name, English or Indonesian", ref _search, 100);

        // Searching again in every frame would leave a megabyte of garbage each time.
        if (_found.Rows != _chosen.Rows || _found.Search != _search)
        {
            _found = (_chosen.Rows, _search, _chosen.Rows.FindAll(Matches));
        }

        var lines = _found.Lines;
        if (lines.Count > MostRows)
        {
            ImGui.TextDisabled($"The first {MostRows} of {lines.Count:N0} lines. Search to see the others.");
        }

        // Open folds can take the whole window. It scrolls then, instead of leaving no room for the lines.
        var height = Math.Max(ImGui.GetContentRegionAvail().Y, 200 * ImGui.GetIO().FontGlobalScale);
        using var table = ImRaii.Table("lines", 5, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY | ImGuiTableFlags.Resizable, new Vector2(-1, height));
        if (!table)
        {
            return;
        }

        ImGui.TableSetupScrollFreeze(0, 1);
        ImGui.TableSetupColumn("Type", ImGuiTableColumnFlags.WidthStretch, 0.8f);
        ImGui.TableSetupColumn("English", ImGuiTableColumnFlags.WidthStretch, 3);
        ImGui.TableSetupColumn("Indonesian", ImGuiTableColumnFlags.WidthStretch, 3);
        ImGui.TableSetupColumn("Status", ImGuiTableColumnFlags.WidthStretch, 0.6f);
        ImGui.TableSetupColumn("In game", ImGuiTableColumnFlags.WidthStretch, 0.7f);
        ImGui.TableHeadersRow();
        foreach (var (line, english, indonesian) in lines.Take(MostRows))
        {
            Cell(line.Label.Length > 0 ? line.Label : Array.Find(Kinds, kind => kind.Kind == line.Kind).Label);
            Cell(english);
            Cell(indonesian);
            Cell(line.Status.ToString());
            Cell(line.InUse > 0 ? "Shown" : line.Differs ? "Text differs" : "Not loaded");
        }
    }

    private bool Matches(Row row)
        => new[] { row.Line.Label, row.English, row.Indonesian }.Any(text => text.Contains(_search, StringComparison.OrdinalIgnoreCase));

    private static void Header(string text)
    {
        ImGui.Spacing();
        ImGui.Separator();
        Wrapped(text, ImGuiColors.DalamudViolet);
    }

    private void Switch(string label, bool on, Action<bool> set, bool reread = false)
    {
        if (ImGui.Checkbox(label, ref on))
        {
            set(on);
            _translation.SwitchesChanged(reread);
        }
    }

    private static void Set<T>(HashSet<T> off, T item, bool on)
    {
        if (on)
        {
            off.Remove(item);
        }
        else
        {
            off.Add(item);
        }
    }

    private static void Cell(string text)
    {
        ImGui.TableNextColumn();
        Wrapped(text);
    }

    private static void Wrapped(string text, Vector4? color = null)
    {
        using var _ = ImRaii.PushColor(ImGuiCol.Text, color ?? default, color is not null);
        using var wrap = ImRaii.TextWrapPos(0);
        ImGui.TextUnformatted(text);
    }
}
