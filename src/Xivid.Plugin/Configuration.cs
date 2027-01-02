// Copyright (C) 2026 klerikdust. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>The switches as they are now, for the engine.</summary>
    internal Switches Switches()
        => new(KindsOff.Aggregate(0u, (off, kind) => off | 1u << (int)kind), ReviewedOnly ? LineStatus.Reviewed : LineStatus.Draft);
}
