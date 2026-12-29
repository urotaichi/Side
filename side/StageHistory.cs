using System.Collections.Generic;

namespace MasaoPlus
{
    // Undo履歴。現在位置の状態を1つだけ持ち、各手順は変更セルの差分で保存する。
    internal sealed class StageHistory(int limit)
    {
        // 行数などが変わり差分にできない手順だけ、前後の状態を丸ごと持つ。
        private readonly record struct Step((int X, int Y, string Old, string New)[] Changes, LayerObject Before, LayerObject After);

        private readonly List<Step> steps = [];
        private LayerObject state;
        private bool use3rdMapData;
        private int bytesize;

        public int Position { get; private set; }

        // 初期状態を含む、移動可能な状態の数
        public int Count => state == null ? 0 : steps.Count + 1;

        public void Clear()
        {
            steps.Clear();
            state = null;
            Position = 0;
        }

        // 変更がなければ何も追加せず、やり直し用の履歴も残す。
        public bool Add(LayerObject current, bool use3rdMapData, int bytesize)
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
            Step step;
            if (current.TryGetChangedCells(state, changes))
            {
                if (changes.Count == 0) return false;
                step = new(changes.ToArray(), null, null);
            }
            else
            {
                step = new(null, state, (LayerObject)current.Clone());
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
            return Restore(step.Changes, step.Before, true);
        }

        public LayerObject Redo()
        {
            if (Position >= steps.Count) return null;
            Step step = steps[Position++];
            return Restore(step.Changes, step.After, false);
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
