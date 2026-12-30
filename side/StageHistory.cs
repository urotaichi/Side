using System.Collections.Generic;

namespace MasaoPlus
{
    // Undo履歴。現在位置の状態を1つだけ持ち、各手順は変更セルの差分で保存する。
    internal sealed class StageHistory(int limit)
    {
        // 行数などが変わり差分にできない手順だけ、前後の状態を丸ごと持つ。
        private readonly record struct OtherLayer(LayerObject Target, LayerObject Before, LayerObject After);
        private readonly record struct Step((int X, int Y, string Old, string New)[] Changes, LayerObject Before, LayerObject After, OtherLayer[] OtherLayers);

        private readonly List<Step> steps = [];
        private LayerObject state;
        private bool use3rdMapData;
        private int bytesize;

        public int Position { get; private set; }
        public bool RestoredOtherLayers { get; private set; }

        // 初期状態を含む、移動可能な状態の数
        public int Count => state == null ? 0 : steps.Count + 1;

        public void Clear()
        {
            steps.Clear();
            state = null;
            Position = 0;
            RestoredOtherLayers = false;
        }

        // 変更がなければ何も追加せず、やり直し用の履歴も残す。
        public bool Add(LayerObject current, bool use3rdMapData, int bytesize)
            => AddWithLayers(current, use3rdMapData, bytesize, [], []);

        public bool AddWithLayers(LayerObject current, bool use3rdMapData, int bytesize, LayerObject[] targets, LayerObject[] before)
        {
            if (state == null)
            {
                this.use3rdMapData = use3rdMapData;
                this.bytesize = bytesize;
                current.Configure(use3rdMapData, bytesize);
                state = (LayerObject)current.Clone();
                return true;
            }

            current.Configure(this.use3rdMapData, this.bytesize);
            List<(int X, int Y, string Old, string New)> changes = [];
            List<OtherLayer> otherLayers = [];
            for (int i = 0; i < targets.Length; i++)
            {
                List<(int X, int Y, string Old, string New)> otherChanges = [];
                if (!targets[i].TryGetChangedCells(before[i], otherChanges) || otherChanges.Count != 0)
                    otherLayers.Add(new(targets[i], before[i], (LayerObject)targets[i].Clone()));
            }
            Step step;
            if (current.TryGetChangedCells(state, changes))
            {
                if (changes.Count == 0 && otherLayers.Count == 0) return false;
                step = new(changes.ToArray(), null, null, otherLayers.ToArray());
            }
            else
            {
                step = new(null, state, (LayerObject)current.Clone(), otherLayers.ToArray());
            }

            steps.RemoveRange(Position, steps.Count - Position);
            steps.Add(step);
            if (steps.Count > limit) steps.RemoveAt(0);
            Position = steps.Count;
            state = (LayerObject)current.Clone();
            return true;
        }

        public LayerObject Undo()
        {
            if (Position <= 0) return null;
            Step step = steps[--Position];
            RestoreOtherLayers(step.OtherLayers, true);
            return Restore(step.Changes, step.Before, true);
        }

        public LayerObject Redo()
        {
            if (Position >= steps.Count) return null;
            Step step = steps[Position++];
            RestoreOtherLayers(step.OtherLayers, false);
            return Restore(step.Changes, step.After, false);
        }

        private void RestoreOtherLayers(OtherLayer[] layers, bool undo)
        {
            RestoredOtherLayers = layers.Length != 0;
            foreach (OtherLayer layer in layers)
                layer.Target.RestoreFrom(undo ? layer.Before : layer.After);
        }

        private LayerObject Restore((int X, int Y, string Old, string New)[] changes, LayerObject snapshot, bool undo)
        {
            if (changes == null)
            {
                state = (LayerObject)snapshot.Clone();
            }
            else
            {
                // 差分は行順に並んでいるので、行ごとにまとめて書き戻す。
                for (int i = 0; i < changes.Length;)
                {
                    int y = changes[i].Y;
                    string[] row = state.GetCells(y, use3rdMapData, bytesize);
                    for (; i < changes.Length && changes[i].Y == y; i++)
                    {
                        row[changes[i].X] = undo ? changes[i].Old : changes[i].New;
                    }
                    state.SetCells(y, row, use3rdMapData, bytesize);
                }
            }
            return (LayerObject)state.Clone();
        }
    }
}
