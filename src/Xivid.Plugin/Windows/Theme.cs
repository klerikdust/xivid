// Copyright (C) 2026 klerikdust. SPDX-License-Identifier: AGPL-3.0-only

using System;
using Glasswork;

namespace Xivid.Windows;

/// <summary>
/// How the window looks: Glasswork's flat Minimal in pure greys, without frames. It is the look of dududeshu, by the same
/// author, so that both plugins feel like one family. Only a switch that is on has a colour.
/// </summary>
internal static class Theme
{
    public static Look Create()
    {
        var look = Look.Minimal();
        look.Name = "xivid";

        look.Background = Grey(0x11);
        look.SecondaryBackground = Grey(0x19);
        look.TertiaryBackground = Grey(0x22);
        look.Fill = Grey(0xFF, 0.10f);
        look.SecondaryFill = Grey(0xFF, 0.05f);
        look.Separator = Grey(0xFF, 0.06f);

        look.Label = Grey(0xED);
        look.SecondaryLabel = Grey(0xA0);
        look.TertiaryLabel = Grey(0x75);

        look.Accent = Grey(0x6E);

        // OnAccent is the knob of a switch, so it has to be readable on both of the colours below it.
        look.OnAccent = Grey(0xFF);
        look.ToggleOn = Color.FromHex(0x34A853);
        look.ToggleOff = Grey(0x2E);
        look.FocusRing = Grey(0x8C);
        look.Success = Grey(0xE0);
        look.Warning = Grey(0x9A);

        look.PanelBorder = Grey(0x00, 0f);
        look.PanelBorderWidth = 0f;
        look.RadiusSmall = 6f;
        look.RadiusMedium = 8f;
        look.RadiusLarge = 12f;
        look.ControlRadius = 8f;
        return look;
    }

    /// <summary>Glasswork has text sizes of its own. This brings them to the size the player chose in Dalamud.</summary>
    public static void FitText(Look look, float bodyPixels)
    {
        var scale = bodyPixels / look.Type.Size(TextRole.Body);
        if (MathF.Abs(look.Type.TextScale - scale) > 0.001f)
        {
            look.Type.TextScale = scale;
        }
    }

    private static Color Grey(uint level, float alpha = 1f) => Color.FromHex((level << 16) | (level << 8) | level, alpha);
}
