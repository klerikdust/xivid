// Copyright (C) 2026 nabil. SPDX-License-Identifier: AGPL-3.0-only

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

/// <summary>The switches, the state of the plugin, and every line with its English beside it.</summary>
internal sealed class MainWindow : Window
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
    ];

    private readonly Translation _translation;
    private readonly Configuration _configuration;
    private string _source = "";

    public MainWindow(Translation translation, Configuration configuration)
        : base("xivid")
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
        foreach (var pack in _translation.Packs)
        {
            var share = pack.Lines.Count == 0 ? "off" : $"{pack.Lines.Count(line => line.Status == LineStatus.Reviewed)} of {pack.Lines.Count} lines reviewed";
            Switch(
                $"{pack.Expansion} / {pack.Group} / {pack.Name} ({share})###{pack.Id}",
                !_configuration.PacksOff.Contains(pack.Id),
                on => Set(_configuration.PacksOff, pack.Id, on),
                reread: true);
        }
    }

    private void DrawKinds()
    {
        Header("Types of text");
        for (var i = 0; i < Kinds.Length; i++)
        {
            if (i % 3 != 0)
            {
                ImGui.SameLine(i % 3 * 200 * ImGui.GetIO().FontGlobalScale);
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
        var sources = _translation.Packs.SelectMany(pack => pack.Lines).GroupBy(line => line.Source).ToList();
        if (sources.Count == 0)
        {
            return;
        }

        Header("Lines");
        var chosen = sources.Find(source => source.Key == _source) ?? sources[0];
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

        using var table = ImRaii.Table("lines", 5, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY | ImGuiTableFlags.Resizable, new Vector2(-1, -1));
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
        foreach (var line in chosen)
        {
            Cell(line.Label.Length > 0 ? line.Label : Array.Find(Kinds, kind => kind.Kind == line.Kind).Label);
            Cell(line.EnglishText);
            Cell(line.IndonesianText);
            Cell(line.Status.ToString());
            Cell(line.InUse > 0 ? "Shown" : line.Differs ? "Text differs" : "Not loaded");
        }
    }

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
