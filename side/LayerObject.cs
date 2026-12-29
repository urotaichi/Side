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
