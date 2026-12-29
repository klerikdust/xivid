// Copyright (C) 2026 nabil. SPDX-License-Identifier: AGPL-3.0-only

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Lumina.Data;
using Lumina.Data.Structs.Excel;
using Lumina.Excel;

namespace Xivid.Packs;

/// <summary>The English names of skills, for a game that runs in another language. They come from the player's own game files.</summary>
internal static class EnglishNames
{
    /// <summary>
    /// Where the game looks up the name in "/ac", "/pvpac", "/micon" and the like. It compares that name with the rows it
    /// has in memory, so with the English names in these lists, macros with English names work in every language.
    /// </summary>
    private static readonly string[] Lists = ["GeneralAction", "Action", "CraftAction", "BuddyAction", "PetAction", "ActionComboRoute"];

    /// <returns>Only names that change, so none at all for an English game.</returns>
    public static List<Line> Read(ExcelModule excel, Language language)
    {
        List<Line> lines = [];
        if (language == Language.English)
        {
            return lines;
        }

        // Skills without a job belong to enemies. The game's own commands skip them too.
        var playerSkills = excel.GetSheet<Lumina.Excel.Sheets.Action>(Language.English)
            .Where(skill => skill.ClassJobCategory.RowId != 0).Select(skill => skill.RowId).ToHashSet();
        foreach (var list in Lists)
        {
            var english = excel.GetSheet<RawRow>(Language.English, list);
            var offset = english.Columns.First(column => column.Type == ExcelColumnDataType.String).Offset;
            foreach (var row in excel.GetSheet<RawRow>(language, list))
            {
                if ((list == "Action" && !playerSkills.Contains(row.RowId)) || !english.TryGetRow(row.RowId, out var englishRow))
                {
                    continue;
                }

                var original = row.ReadString(offset);
                var name = englishRow.ReadString(offset);
                if (name.IsEmpty || original.Data.Span.SequenceEqual(name.Data.Span))
                {
                    continue;
                }

                var text = name.ExtractText();
                lines.Add(new Line
                {
                    Source = list,
                    Key = row.RowId.ToString(CultureInfo.InvariantCulture),
                    Kind = TextKind.SkillName,
                    Label = "",
                    Status = LineStatus.Reviewed,
                    Sheet = list.ToLowerInvariant(),
                    Row = row.RowId,
                    Offset = offset,
                    Original = original.Data.ToArray(),
                    Replacement = name.Data.ToArray(),
                    EnglishText = text,
                    IndonesianText = text,
                });
            }
        }

        return lines;
    }
}
