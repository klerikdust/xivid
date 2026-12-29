// Copyright (C) 2026 nabil. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using Dalamud.Configuration;
using Xivid.Packs;

namespace Xivid;

/// <summary>The switches. What is off is stored, so new packs and types of text start switched on.</summary>
[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    public bool Enabled { get; set; } = true;

    public HashSet<string> PacksOff { get; set; } = [];

    public HashSet<TextKind> KindsOff { get; set; } = [];

    public bool ReviewedOnly { get; set; }

    public bool MarkDrafts { get; set; }

    public bool IsOn(Line line)
        => !KindsOff.Contains(line.Kind) && line.Status >= (ReviewedOnly ? LineStatus.Reviewed : LineStatus.Draft);
}
