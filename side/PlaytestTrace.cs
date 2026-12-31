using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text.Json;

namespace MasaoPlus
{
    internal static class PlaytestTrace
    {
        internal readonly record struct Entry(int Stage, PointF Point, string Kind);
        private const int MaxEntries = 50000;
        private static readonly List<Entry> entries = [];
        internal static IReadOnlyList<Entry> Entries => entries;

        internal static void Clear() => entries.Clear();

        internal static void Add(JsonElement message)
        {
            if (message.ValueKind != JsonValueKind.Object ||
                !message.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String ||
                type.GetString() != "side-playtest-trace" ||
                !message.TryGetProperty("kind", out var kindValue) || kindValue.ValueKind != JsonValueKind.String ||
                !message.TryGetProperty("stage", out var stageValue) || stageValue.ValueKind != JsonValueKind.Number || !stageValue.TryGetInt32(out int stage) ||
                !message.TryGetProperty("x", out var xValue) || xValue.ValueKind != JsonValueKind.Number || !xValue.TryGetSingle(out float x) ||
                !message.TryGetProperty("y", out var yValue) || yValue.ValueKind != JsonValueKind.Number || !yValue.TryGetSingle(out float y))
                return;
            string kind = kindValue.GetString();
            if (stage < 1 || stage > 4 || !float.IsFinite(x) || !float.IsFinite(y) ||
                Math.Abs(x) > 100000 || Math.Abs(y) > 100000 ||
                kind is not ("start" or "point" or "death" or "stuck"))
                return;
            if (entries.Count == MaxEntries) entries.RemoveRange(0, MaxEntries / 5);
            entries.Add(new Entry(stage, new PointF(x, y), kind));
        }
    }
}
