// Copyright (C) 2026 klerikdust. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Glasswork;
using Glasswork.Backend;
using Xivid.Packs;

namespace Xivid.Windows;

/// <summary>
/// What a player needs: everything on or off in the title bar, one switch per part of the game, and the state of the plugin.
/// It folds down to the title bar. Drawn with Glasswork, so it only draws inside a Glasswork frame.
/// </summary>
internal sealed class MainWindow : Window
{
    /// <summary>A part of the game and the types of text in it.</summary>
    internal sealed record Part(FontAwesomeIcon Icon, string Title, string About, TextKind[] Kinds, string? Help = null);

    internal static readonly Part[] Parts =
    [
        new(FontAwesomeIcon.Scroll, "Quest & cerita", "Dialog, jurnal, objective, dan cutscene",
            [TextKind.Dialogue, TextKind.Choice, TextKind.Journal, TextKind.Objective, TextKind.System, TextKind.QuestTitle, TextKind.Cutscene]),
        new(FontAwesomeIcon.Comments, "NPC & dunia", "Obrolan NPC, FATE, dan levequest",
            [TextKind.Conversation, TextKind.Shout, TextKind.Fate, TextKind.Levequest]),
        new(FontAwesomeIcon.Bolt, "Skill & efek", "Deskripsi skill, pasif, buff, dan debuff",
            [TextKind.SkillDescription, TextKind.SkillLabel, TextKind.TraitDescription, TextKind.StatusDescription, TextKind.Spellbook]),
        new(FontAwesomeIcon.Dungeon, "Duty", "Deskripsi, objective, dan dialog di dalamnya",
            [TextKind.DutyDescription, TextKind.DutyText]),
        new(FontAwesomeIcon.BoxOpen, "Item & koleksi", "Deskripsi item, achievement, dan koleksi",
            [TextKind.ItemDescription, TextKind.Achievement]),
        new(FontAwesomeIcon.WindowMaximize, "Menu & notifikasi", "Window, tombol, pesan, dan error",
            [TextKind.Interface, TextKind.ActionsWindow, TextKind.Notification]),
    ];

    /// <summary>Only for a client that is not in English. An English one has these names already.</summary>
    internal static readonly Part SkillNames = new(FontAwesomeIcon.Language, "Nama skill Inggris", "Supaya macro berbahasa Inggris jalan",
        [TextKind.SkillName], "Macro mencari skill dari nama yang tampil di game. Selama ini aktif, macro harus memakai nama Inggrisnya.");

    /// <summary>How much of the quest text of each expansion is translated. Measured with a scan of the game's files, and the same as in the README.</summary>
    internal static readonly (string Expansion, string Share)[] Coverage =
    [
        ("A Realm Reborn", "98,8%"),
        ("Heavensward", "99,3%"),
        ("Stormblood", "99,3%"),
        ("Shadowbringers", "99,2%"),
        ("Endwalker", "99,4%"),
        ("Dawntrail", "99,3%"),
        ("Evercold", Soon),
    ];

    private const string Soon = "(soon)";
    private const string CoverageAbout = "Teks quest. Seluruh teks game: sekitar 94%";

    private const ImGuiWindowFlags Style = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove
        | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

    // Lengths before the player's UI scale.
    private const float HeaderHeight = 52;
    private const float Edge = 20;
    private const float Gap = 14;
    private const float Tile = 32;
    private const float RowPadding = 8;
    private const float FoldSeconds = 0.22f;

    private static readonly NumberFormatInfo Numbers = new() { NumberGroupSeparator = "." };

    private readonly Translation _translation;
    private readonly Configuration _configuration;
    private float _height = 480;
    private bool _folded;
    private float _fold;
    private IDisposable? _chrome;

    public MainWindow(Translation translation, Configuration configuration)
        : base("xivid###XividMain", Style)
    {
        _translation = translation;
        _configuration = configuration;
        SizeCondition = ImGuiCond.Always;
        AllowPinning = false;
        AllowClickthrough = false;
    }

    private static Look Look => Frame.Look;

    /// <summary>Everything fits beside a switch up to text of 18 pixels. Larger text gets a wider window.</summary>
    private static float Width => 400 * MathF.Max(1, Look.Type.Size(TextRole.Body) * Look.Type.TextScale / 18);

    public override void PreDraw()
    {
        _fold = Look.ReduceMotion
            ? (_folded ? 1 : 0)
            : Math.Clamp(_fold + ((_folded ? 1 : -1) * Frame.DeltaSeconds / FoldSeconds), 0, 1);
        Size = new Vector2(Width, float.Lerp(_height, HeaderHeight, Folded()));

        var style = ImRaii.PushStyle(ImGuiStyleVar.WindowRounding, Px(Look.RadiusLarge))
            .Push(ImGuiStyleVar.WindowBorderSize, 0)
            .Push(ImGuiStyleVar.WindowPadding, Vector2.Zero)
            .Push(ImGuiStyleVar.WindowMinSize, Vector2.One)
            .Push(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
        var colour = ImRaii.PushColor(ImGuiCol.WindowBg, Look.Background.ToVector4());
        _chrome = new Both(style, colour);
    }

    public override void PostDraw()
    {
        _chrome?.Dispose();
        _chrome = null;
    }

    public override void Draw()
    {
        var origin = ImGui.GetWindowPos();
        DrawHeader(origin);
        if (_fold >= 1)
        {
            return;
        }

        using var fade = ImRaii.PushStyle(ImGuiStyleVar.Alpha, MathF.Max(0.001f, ImGui.GetStyle().Alpha * (1 - Folded())));
        ImGui.SetCursorScreenPos(origin + new Vector2(0, Px(HeaderHeight)));
        using (ImRaii.Disabled(!_configuration.Enabled))
        {
            foreach (var part in Parts)
            {
                DrawPart(part);
            }

            if (_translation.SkillNames.Count > 0)
            {
                DrawPart(SkillNames);
            }

            DrawOffElsewhere();
        }

        DrawCoverage();
        DrawState();
        _height = (ImGui.GetCursorScreenPos().Y - origin.Y) / Frame.Scale;
    }

    /// <summary>The name, the switch for everything, and the buttons to fold and close. The rest of the bar moves the window.</summary>
    private void DrawHeader(Vector2 origin)
    {
        var middle = origin.Y + Px(HeaderHeight / 2);
        var button = Px(Look.ControlHeight);
        var right = origin.X + Px(Width - Edge + 8);
        var fold = right - (button * 2);
        var toggle = fold - Px(8 + Look.SwitchSize.X);

        ImGui.SetCursorScreenPos(origin);
        ImGui.InvisibleButton("##move", new Vector2(toggle - origin.X - Px(Gap), Px(HeaderHeight)));
        if (ImGui.IsItemActive() && ImGui.GetIO().MouseDelta != Vector2.Zero)
        {
            ImGui.SetWindowPos(origin + ImGui.GetIO().MouseDelta, ImGuiCond.Always);
        }

        if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
        {
            _folded = !_folded;
        }

        Text("xivid", TextRole.Headline, Look.Label, new Vector2(origin.X + Px(Edge), middle - (LineHeight(TextRole.Headline) / 2)), Px(120));

        ImGui.SetCursorScreenPos(new Vector2(toggle, middle - (ItemHeight(Px(Look.SwitchSize.Y)) / 2)));
        var on = _configuration.Enabled;
        if (Gw.Toggle(ref on, "##everything"))
        {
            _configuration.Enabled = on;
            _translation.SwitchesChanged(reread: false);
        }

        Gw.Tooltip(on ? "Kembalikan semua teks ke bahasa game" : "Tampilkan teks Indonesia");

        var top = middle - (ItemHeight(button) / 2);
        ImGui.SetCursorScreenPos(new Vector2(fold, top));
        if (Gw.IconButton((_folded ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronUp).ToIconString(), ButtonStyle.Plain, ButtonSize.Regular, _folded ? "Buka" : "Lipat", Look.SecondaryLabel))
        {
            _folded = !_folded;
        }

        ImGui.SetCursorScreenPos(new Vector2(right - button, top));
        if (Gw.IconButton(FontAwesomeIcon.Times.ToIconString(), ButtonStyle.Plain, ButtonSize.Regular, "Tutup", Look.SecondaryLabel))
        {
            IsOpen = false;
        }
    }

    private void DrawPart(Part part)
    {
        // The detail window can switch off some types of a part. Then the switch is off here, and one click completes the part.
        var off = part.Kinds.Count(_configuration.KindsOff.Contains);
        var about = off == 0 || off == part.Kinds.Length ? part.About : $"Sebagian aktif: {part.Kinds.Length - off} dari {part.Kinds.Length} jenis teks";
        if (!Row(part.Icon, part.Title, about, off == 0, part.Help))
        {
            return;
        }

        if (off == 0)
        {
            _configuration.KindsOff.UnionWith(part.Kinds);
        }
        else
        {
            _configuration.KindsOff.ExceptWith(part.Kinds);
        }

        _translation.SwitchesChanged(reread: false);
    }

    /// <summary>Text can also be missing because of a switch that only the detail window has. That must not stay a riddle.</summary>
    private void DrawOffElsewhere()
    {
        var packs = _configuration.PacksOff.Count == 0 ? 0 : _translation.Packs.Count(pack => _configuration.PacksOff.Contains(pack.Id));
        if (packs == 0 && !_configuration.ReviewedOnly)
        {
            return;
        }

        var about = packs == 0 ? "Hanya yang sudah direview. Klik untuk menampilkan semua" : $"{packs} pack dari /xivid detail. Klik untuk menyalakan";
        if (Row(FontAwesomeIcon.Filter, "Sebagian teks dimatikan", about, null))
        {
            _configuration.PacksOff.Clear();
            _configuration.ReviewedOnly = false;
            _translation.SwitchesChanged(reread: true);
        }
    }

    /// <summary>One short line per expansion, under the titles of the switches.</summary>
    private static void DrawCoverage()
    {
        var start = ImGui.GetCursorScreenPos();
        var left = start.X + Px(Edge + Tile + Gap);
        var right = start.X + Px(Width - Edge);
        var y = start.Y + Px(RowPadding);
        var list = ImGui.GetWindowDrawList();
        TextPaint.Icon(list, new Vector2(start.X + Px(Edge + (Tile / 2)), y + (LineHeight(TextRole.Body) / 2)), FontAwesomeIcon.ChartBar.ToIconString(), Px(14), Faded(Look.SecondaryLabel), Look);

        Text("Progres terjemahan", TextRole.Body, Look.Label, new Vector2(left, y), right - left);
        y += LineHeight(TextRole.Body);
        Text(CoverageAbout, TextRole.Footnote, Look.SecondaryLabel, new Vector2(left, y), right - left);
        y += LineHeight(TextRole.Footnote) + Px(6);

        foreach (var (expansion, share) in Coverage)
        {
            var width = TextPaint.MeasureWrapped(share, TextRole.Footnote, Look, Frame.Scale, right - left, 1).X + Px(1);
            Text(expansion, TextRole.Footnote, Look.SecondaryLabel, new Vector2(left, y), right - width - Px(Gap) - left);
            Text(share, TextRole.Footnote, share == Soon ? Look.TertiaryLabel : Look.Label, new Vector2(right - width, y), width);
            y += LineHeight(TextRole.Footnote) + Px(3);
        }

        ImGui.SetCursorScreenPos(new Vector2(start.X, y));
    }

    private void DrawState()
    {
        var (ink, text) = State();
        var start = ImGui.GetCursorScreenPos() + new Vector2(Px(Edge), Px(10));
        var line = LineHeight(TextRole.Footnote);
        var left = start.X + Px(Tile + Gap);
        var box = new Rect(new Vector2(left, start.Y), new Vector2(ImGui.GetWindowPos().X + Px(Width - Edge), start.Y + (line * 6)));
        var height = TextPaint.MeasureWrapped(text, TextRole.Footnote, Look, Frame.Scale, box.Width, 6).Y;
        var list = ImGui.GetWindowDrawList();
        Paint.Circle(list, new Vector2(start.X + Px(Tile / 2), start.Y + (line / 2)), Px(3), Faded(ink));
        TextPaint.DrawWrapped(list, box, text, TextRole.Footnote, Faded(Look.SecondaryLabel), Look, Frame.Scale, 6);
        ImGui.Dummy(new Vector2(1, height + Px(10 + Edge)));
    }

    private (Color Ink, string Text) State()
    {
        if (_translation.Failure is { } failure)
        {
            return (Look.Warning, $"Game memakai teks aslinya. {failure}");
        }

        if (!_configuration.Enabled)
        {
            return (Look.ToggleOff, "Mati. Game memakai teks aslinya.");
        }

        if (_translation.Reading)
        {
            return (Look.TertiaryLabel, "Membaca teks...");
        }

        var on = _translation.LinesOn;
        var text = on == 0 ? "Semua bagian dimatikan." : $"{on.ToString("N0", Numbers)} teks aktif";
        return (on == 0 ? Look.ToggleOff : Look.Success, _translation.Problems.Count == 0 ? text : $"{text}, {_translation.Problems.Count.ToString("N0", Numbers)} bermasalah (lihat /xivid detail)");
    }

    /// <summary>One line of the window. All of it can be clicked.</summary>
    /// <param name="on">The state of its switch, or null for a row without one.</param>
    private bool Row(FontAwesomeIcon icon, string title, string about, bool? on, string? help = null)
    {
        var start = ImGui.GetCursorScreenPos();
        var (titleHeight, aboutHeight) = (LineHeight(TextRole.Body), LineHeight(TextRole.Footnote));
        var size = new Vector2(Px(Width), MathF.Max(Px(Tile), titleHeight + aboutHeight) + Px(RowPadding * 2));
        var middle = start.Y + (size.Y / 2);
        var track = on is null ? 0 : Px(Look.SwitchSize.X);
        var right = start.X + size.X - Px(Edge);

        // The switch lies on the button of the row, and both do the same.
        using var id = ImRaii.PushId(title);
        var clicked = ImGui.InvisibleButton("##row", new Vector2(right - track - start.X, size.Y));
        var list = ImGui.GetWindowDrawList();
        if (_configuration.Enabled && ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) && ImGui.IsMouseHoveringRect(start, start + size))
        {
            var wash = new Rect(start, start + size).Inset(new Vector2(Px(8), Px(1)));
            Paint.Fill(list, wash, Corners.All(Px(Look.RadiusMedium)), Look.CornerStyle, Look.SecondaryFill);
        }

        if (help is not null)
        {
            Gw.Tooltip(help);
        }

        var tile = Rect.FromSize(new Vector2(start.X + Px(Edge), middle - Px(Tile / 2)), new Vector2(Px(Tile)));
        Paint.Fill(list, tile, Corners.All(Px(Look.RadiusMedium)), Look.CornerStyle, Faded(Look.TertiaryBackground));
        TextPaint.Icon(list, tile.Center, icon.ToIconString(), Px(14), Faded(on == false ? Look.TertiaryLabel : Look.Label), Look);

        var left = tile.Max.X + Px(Gap);
        var room = right - track - Px(Gap) - left;
        var top = middle - ((titleHeight + aboutHeight) / 2);
        Text(title, TextRole.Body, Look.Label, new Vector2(left, top), room);
        Text(about, TextRole.Footnote, Look.SecondaryLabel, new Vector2(left, top + titleHeight), room);

        if (on is { } now)
        {
            ImGui.SetCursorScreenPos(new Vector2(right - track, middle - (ItemHeight(Px(Look.SwitchSize.Y)) / 2)));
            clicked |= Gw.Toggle(ref now, "##switch");
        }

        ImGui.SetCursorScreenPos(start + new Vector2(0, size.Y));
        return clicked;
    }

    private static void Text(string text, TextRole role, Color ink, Vector2 at, float room)
        => TextPaint.DrawInBox(ImGui.GetWindowDrawList(), Rect.FromSize(at, new Vector2(room, LineHeight(role))), text, role, Faded(ink), Look, Frame.Scale);

    /// <summary>Glasswork's controls follow ImGui's alpha, which is lower while folding and for what is disabled. Its texts and shapes do not.</summary>
    private static Color Faded(Color colour) => colour.WithAlpha(colour.ToVector4().W * ImGui.GetStyle().Alpha);

    private static float LineHeight(TextRole role) => TextPaint.LineHeight(role, Look, Frame.Scale);

    private static float Px(float length) => length * Frame.Scale;

    /// <summary>Glasswork gives a control at least the height that is easy to hit, with the drawing in the middle.</summary>
    private static float ItemHeight(float drawn) => MathF.Max(drawn, Px(Look.MinHit));

    /// <summary>From 0, open, to 1, only the title bar, slower at both ends.</summary>
    private float Folded() => _fold * _fold * (3 - (2 * _fold));

    private sealed class Both(IDisposable first, IDisposable second) : IDisposable
    {
        public void Dispose()
        {
            second.Dispose();
            first.Dispose();
        }
    }
}
