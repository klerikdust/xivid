// Copyright (C) 2026 klerikdust. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Glasswork;
using Glasswork.Backend;

namespace Xivid.Windows;

/// <summary>
/// What a player needs: one switch for the whole plugin, and a note on text that changes late. All other switches are in
/// <see cref="DetailWindow"/>. Drawn with Glasswork, so it only draws inside a Glasswork frame.
/// </summary>
internal sealed class MainWindow : Window
{
    private const string Title = "Terjemahan Indonesia";
    private const string About = "Tampilkan teks game dalam Bahasa Indonesia";
    private const string Disclaimer = "Sebagian teks mungkin belum sepenuhnya berubah sampai game di-restart.";

    private const ImGuiWindowFlags Style = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove
        | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

    // Lengths before the player's UI scale.
    private const float HeaderHeight = 52;
    private const float Edge = 20;
    private const float Gap = 14;
    private const float RowPadding = 8;
    private const int MostTextLines = 6;

    private readonly Translation _translation;
    private readonly Configuration _configuration;
    private float _height = 160;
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

    /// <summary>Everything fits beside the switch up to text of 18 pixels. Larger text gets a wider window.</summary>
    private static float Width => 400 * MathF.Max(1, Look.Type.Size(TextRole.Body) * Look.Type.TextScale / 18);

    public override void PreDraw()
    {
        Size = new Vector2(Width, _height);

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
        ImGui.SetCursorScreenPos(origin + new Vector2(0, Px(HeaderHeight)));
        DrawSwitch();
        DrawNote(Disclaimer, Look.SecondaryLabel);

        // Without this the switch would be on while the game stays in its own language, with no reason given.
        if (_translation.Failure is { } failure)
        {
            DrawNote($"Game memakai teks aslinya. {failure}", Look.Label);
        }

        _height = ((ImGui.GetCursorScreenPos().Y - origin.Y) / Frame.Scale) + Edge - RowPadding;
    }

    /// <summary>The name and the button to close. The rest of the bar moves the window.</summary>
    private void DrawHeader(Vector2 origin)
    {
        var middle = origin.Y + Px(HeaderHeight / 2);
        var button = Px(Look.ControlHeight);
        var close = origin.X + Px(Width - Edge + 8) - button;

        ImGui.SetCursorScreenPos(origin);
        ImGui.InvisibleButton("##move", new Vector2(close - origin.X, Px(HeaderHeight)));
        if (ImGui.IsItemActive() && ImGui.GetIO().MouseDelta != Vector2.Zero)
        {
            ImGui.SetWindowPos(origin + ImGui.GetIO().MouseDelta, ImGuiCond.Always);
        }

        Text("xivid", TextRole.Headline, Look.Label, new Vector2(origin.X + Px(Edge), middle - (LineHeight(TextRole.Headline) / 2)), Px(120));

        ImGui.SetCursorScreenPos(new Vector2(close, middle - (ItemHeight(button) / 2)));
        if (Gw.IconButton(FontAwesomeIcon.Times.ToIconString(), ButtonStyle.Plain, ButtonSize.Regular, "Tutup", Look.SecondaryLabel))
        {
            IsOpen = false;
        }
    }

    /// <summary>The switch for everything. All of its line can be clicked.</summary>
    private void DrawSwitch()
    {
        var start = ImGui.GetCursorScreenPos();
        var (titleHeight, aboutHeight) = (LineHeight(TextRole.Body), LineHeight(TextRole.Footnote));
        var size = new Vector2(Px(Width), titleHeight + aboutHeight + Px(RowPadding * 2));
        var track = start.X + size.X - Px(Edge + Look.SwitchSize.X);

        // The switch lies beside the button of the line, and both do the same.
        var clicked = ImGui.InvisibleButton("##row", new Vector2(track - start.X, size.Y));
        if (ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) && ImGui.IsMouseHoveringRect(start, start + size))
        {
            var wash = new Rect(start, start + size).Inset(new Vector2(Px(8), Px(1)));
            Paint.Fill(ImGui.GetWindowDrawList(), wash, Corners.All(Px(Look.RadiusMedium)), Look.CornerStyle, Look.SecondaryFill);
        }

        var left = start.X + Px(Edge);
        var room = track - Px(Gap) - left;
        var top = start.Y + Px(RowPadding);
        Text(Title, TextRole.Body, Look.Label, new Vector2(left, top), room);
        Text(About, TextRole.Footnote, Look.SecondaryLabel, new Vector2(left, top + titleHeight), room);

        ImGui.SetCursorScreenPos(new Vector2(track, start.Y + ((size.Y - ItemHeight(Px(Look.SwitchSize.Y))) / 2)));
        var on = _configuration.Enabled;
        clicked |= Gw.Toggle(ref on, "##everything");
        if (clicked)
        {
            _configuration.Enabled = !_configuration.Enabled;
            _translation.SwitchesChanged(reread: false);
        }

        ImGui.SetCursorScreenPos(start + new Vector2(0, size.Y));
    }

    /// <summary>A small text over the whole width, on as many lines as it needs.</summary>
    private static void DrawNote(string text, Color ink)
    {
        var start = ImGui.GetCursorScreenPos();
        var at = start + new Vector2(Px(Edge), Px(RowPadding));
        var box = Rect.FromSize(at, new Vector2(Px(Width - (Edge * 2)), LineHeight(TextRole.Footnote) * MostTextLines));
        var height = TextPaint.MeasureWrapped(text, TextRole.Footnote, Look, Frame.Scale, box.Width, MostTextLines).Y;
        TextPaint.DrawWrapped(ImGui.GetWindowDrawList(), box, text, TextRole.Footnote, ink, Look, Frame.Scale, MostTextLines);
        ImGui.Dummy(new Vector2(1, height + Px(RowPadding * 2)));
    }

    private static void Text(string text, TextRole role, Color ink, Vector2 at, float room)
        => TextPaint.DrawInBox(ImGui.GetWindowDrawList(), Rect.FromSize(at, new Vector2(room, LineHeight(role))), text, role, ink, Look, Frame.Scale);

    private static float LineHeight(TextRole role) => TextPaint.LineHeight(role, Look, Frame.Scale);

    private static float Px(float length) => length * Frame.Scale;

    /// <summary>Glasswork gives a control at least the height that is easy to hit, with the drawing in the middle.</summary>
    private static float ItemHeight(float drawn) => MathF.Max(drawn, Px(Look.MinHit));

    private sealed class Both(IDisposable first, IDisposable second) : IDisposable
    {
        public void Dispose()
        {
            second.Dispose();
            first.Dispose();
        }
    }
}
