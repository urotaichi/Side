using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace MasaoPlus
{
    [Serializable]
    public class LayerObject : ICloneable, IEnumerable<string>
    {
        private string[][] cells = [];
        private bool commaSeparated;
        private int chipWidth = 1;

        [XmlIgnore]
        public string Source;

        [XmlIgnore]
        public string[] Strings
        {
            get => Enumerable.Range(0, Length).Select(i => this[i]).ToArray();
            set => cells = value.Select(ParseRow).ToArray();
        }

        public int Length => cells.Length;

        public string this[int index]
        {
            get => cells[index] == null ? null : string.Join(commaSeparated ? "," : "", cells[index]);
            set => cells[index] = ParseRow(value);
        }

        public void Configure(bool use3rdMapData, int bytesize)
        {
            int width = use3rdMapData ? 1 : Math.Max(1, bytesize);
            if (commaSeparated == use3rdMapData && chipWidth == width) return;

            string[] rows = Strings;
            commaSeparated = use3rdMapData;
            chipWidth = width;
            Strings = rows;
        }

        public string GetCell(int y, int x, bool use3rdMapData, int bytesize)
        {
            Configure(use3rdMapData, bytesize);
            string value = cells[y][x];
            if (!commaSeparated && value.Length != chipWidth)
                throw new ArgumentOutOfRangeException(nameof(x), "Incomplete chip data.");
            return value;
        }

        public void SetCell(int y, int x, string value, bool use3rdMapData, int bytesize)
        {
            Configure(use3rdMapData, bytesize);
            // Snapshots share rows, so edits replace the row instead of mutating it.
            string[] row = (string[])cells[y].Clone();
            row[x] = value;
            cells[y] = row;
        }

        public string[] GetCells(int y, bool use3rdMapData, int bytesize)
        {
            Configure(use3rdMapData, bytesize);
            return (string[])cells[y].Clone();
        }

        public void SetCells(int y, string[] value, bool use3rdMapData, int bytesize)
        {
            Configure(use3rdMapData, bytesize);
            cells[y] = (string[])value.Clone();
        }

        internal bool Fill(string value, bool use3rdMapData, int bytesize)
        {
            Configure(use3rdMapData, bytesize);
            bool changed = false;
            for (int y = 0; y < cells.Length; y++)
            {
                string[] row = cells[y];
                if (row.All(cell => cell == value)) continue;
                string[] replacement = new string[row.Length];
                Array.Fill(replacement, value);
                cells[y] = replacement;
                changed = true;
            }
            return changed;
        }

        internal void RestoreFrom(LayerObject snapshot)
        {
            cells = (string[][])snapshot.cells.Clone();
            commaSeparated = snapshot.commaSeparated;
            chipWidth = snapshot.chipWidth;
            Source = snapshot.Source;
        }

        public void Resize(int length)
        {
            Array.Resize(ref cells, length);
        }

        private string[] ParseRow(string row)
        {
            if (row == null) return null;
            if (commaSeparated) return row.Split(',');

            var result = new string[(row.Length + chipWidth - 1) / chipWidth];
            for (int i = 0; i < result.Length; i++)
            {
                int start = i * chipWidth;
                result[i] = row.Substring(start, Math.Min(chipWidth, row.Length - start));
            }
            return result;
        }

        // 編集時は行ごと置き換わるため、同じ行の参照は比較を省略できる。
        internal bool TryGetChangedCells(LayerObject previous, List<(int X, int Y, string Old, string New)> changes)
        {
            if (previous.commaSeparated != commaSeparated || previous.chipWidth != chipWidth || previous.Length != Length)
                return false;

            for (int y = 0; y < cells.Length; y++)
            {
                string[] row = cells[y], oldRow = previous.cells[y];
                if (ReferenceEquals(row, oldRow)) continue;
                if (row == null || oldRow == null || row.Length != oldRow.Length) return false;
                for (int x = 0; x < row.Length; x++)
                {
                    if (row[x] != oldRow[x]) changes.Add((x, y, oldRow[x], row[x]));
                }
            }
            return true;
        }

        public object Clone()
        {
            return new LayerObject
            {
                cells = (string[][])cells.Clone(),
                commaSeparated = commaSeparated,
                chipWidth = chipWidth,
                Source = Source
            };
        }

        public IEnumerator<string> GetEnumerator()
        {
            for (int i = 0; i < Length; i++) yield return this[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public void Add(string item)
        {
            Array.Resize(ref cells, cells.Length + 1);
            cells[^1] = ParseRow(item);
        }
    }
}
