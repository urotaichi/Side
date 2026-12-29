using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace MasaoPlus.Controls
{
    public class DataGridViewNumericUpdownCell : DataGridViewTextBoxCell
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int? Min { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int? Max { get; set; }

        public override object Clone()
        {
            DataGridViewNumericUpdownCell cell = (DataGridViewNumericUpdownCell)base.Clone();
            cell.Min = Min;
            cell.Max = Max;
            return cell;
        }

        public override void InitializeEditingControl(int rowIndex, object initialFormattedValue, DataGridViewCellStyle dataGridViewCellStyle)
        {
            base.InitializeEditingControl(rowIndex, initialFormattedValue, dataGridViewCellStyle);
            if (DataGridView.EditingControl is DataGridViewNumericUpdownEditingControl dataGridViewNumericUpdownEditingControl)
            {
                DataGridViewNumericUpdownColumn column = OwningColumn as DataGridViewNumericUpdownColumn;
                int min = Min ?? column?.Min ?? -9999999;
                int max = Max ?? column?.Max ?? 9999999;
                int value = (Value != dataGridViewNumericUpdownEditingControl) ? int.Parse(Value.ToString()) : 0;
                // 入力欄は使い回されるため、前のセルの範囲を広げてから値を設定し、その後で絞り込む
                // （先に絞り込むと、前のセルの値が丸められてこのセルに書き込まれる）
                dataGridViewNumericUpdownEditingControl.Minimum = decimal.MinValue;
                dataGridViewNumericUpdownEditingControl.Maximum = decimal.MaxValue;
                dataGridViewNumericUpdownEditingControl.Value = Math.Clamp(value, min, max);
                dataGridViewNumericUpdownEditingControl.Minimum = min;
                dataGridViewNumericUpdownEditingControl.Maximum = max;
            }
        }

        public override Type EditType
        {
            get
            {
                return typeof(DataGridViewNumericUpdownEditingControl);
            }
        }

        public override Type ValueType
        {
            get
            {
                return typeof(object);
            }
        }

        public override object DefaultNewRowValue
        {
            get
            {
                return 0;
            }
        }
    }
}
