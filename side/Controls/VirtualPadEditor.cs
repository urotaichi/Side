using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace MasaoPlus.Controls
{
    internal sealed class VirtualPadEditor : UserControl
    {
        private sealed class PadCanvas : Panel
        {
            public PadCanvas()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
                SetStyle(ControlStyles.Selectable, true);
                TabStop = true;
            }

            protected override bool IsInputKey(Keys keyData) =>
                keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);
        }

        private sealed record KeyOption(int Code, string Name)
        {
            public override string ToString() => Name;
        }

        private readonly Panel canvas = new PadCanvas { Dock = DockStyle.Fill, BackColor = SystemColors.ControlDark };
        private readonly FlowLayoutPanel properties = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        private readonly CheckBox enabled = new() { AutoSize = true };
        private readonly Button resetButton = new() { AutoSize = true };
        private readonly ComboBox buttons = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
        private readonly Button addButton = new() { AutoSize = true };
        private readonly Button removeButton = new() { AutoSize = true };
        private readonly TextBox label = new() { Width = 150 };
        private readonly ComboBox key = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
        private KeyOption unknownKey;
        private readonly NumericUpDown x = Number(-5000, 5000);
        private readonly NumericUpDown y = Number(-5000, 5000);
        private readonly NumericUpDown width = Number(1, 5000);
        private readonly NumericUpDown height = Number(1, 5000);
        private readonly ComboBox vertices = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
        private readonly NumericUpDown vertexX = Number(-5000, 5000);
        private readonly NumericUpDown vertexY = Number(-5000, 5000);
        private readonly Button addVertex = new() { AutoSize = true };
        private readonly Button removeVertex = new() { AutoSize = true };
        private readonly ComboBox colors = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
        private readonly NumericUpDown alpha = Number(0, 255);
        private readonly NumericUpDown rate = new() { Minimum = 0.01M, Maximum = 10, DecimalPlaces = 2, Increment = 0.01M, Width = 150 };
        private readonly CheckBox avoidAd = new() { AutoSize = true };
        private readonly CheckBox previewActive = new() { AutoSize = true };
        private readonly Button colorButton = new() { Width = 150 };
        private VirtualPad pad;
        private Project boundProject;
        private VirtualPadButton selected;
        private bool updating;
        private Point dragStart;
        private Point[] dragPoints;
        private bool resizing;

        public Control PropertiesPanel => properties;
        public int PreferredPropertiesWidth => LogicalToDeviceUnits(280);
        public event EventHandler Changed;

        private static string T(string key) => Localization.Get("VirtualPad_" + key);
        private static NumericUpDown Number(int min, int max) => new() { Minimum = min, Maximum = max, Width = 150 };

        public VirtualPadEditor()
        {
            DoubleBuffered = true;
            Controls.Add(canvas);
            enabled.Text = T("Enabled");
            avoidAd.Text = T("AvoidAd");
            previewActive.Text = T("PreviewActive");
            colorButton.Text = T("ChooseColor");
            resetButton.Text = T("Reset");
            properties.Controls.Add(enabled);
            properties.Controls.Add(resetButton);
            AddField("Button", buttons);
            FlowLayoutPanel actions = new() { AutoSize = true, WrapContents = false };
            addButton.Text = addVertex.Text = T("Add");
            removeButton.Text = removeVertex.Text = T("Remove");
            actions.Controls.Add(addButton);
            actions.Controls.Add(removeButton);
            properties.Controls.Add(actions);
            AddField("Label", label);
            AddField("Key", key);
            AddField("X", x);
            AddField("Y", y);
            AddField("Width", width);
            AddField("Height", height);
            AddField("Vertex", vertices);
            FlowLayoutPanel vertexActions = new() { AutoSize = true, WrapContents = false };
            vertexActions.Controls.Add(addVertex);
            vertexActions.Controls.Add(removeVertex);
            properties.Controls.Add(vertexActions);
            AddField("X", vertexX);
            AddField("Y", vertexY);
            AddField("Color", colors);
            properties.Controls.Add(colorButton);
            AddField("Alpha", alpha);
            properties.Controls.Add(previewActive);
            AddField("Rate", rate);
            properties.Controls.Add(avoidAd);
            colors.Items.AddRange(new object[] { T("Background"), T("ButtonColor"), T("ActiveColor"), T("TextColor"), T("BorderColor") });
            colors.SelectedIndex = 0;
            int[] specialKeys = [0, 37, 38, 39, 40, 32, 13, 8, 9, 16, 17, 18, 19, 20, 27, 33, 34, 35, 36, 45, 46, 91, 92, 93, 106, 107, 109, 110, 111, 144, 145, 188, 190, 191];
            foreach (int code in specialKeys.Concat(Enumerable.Range(65, 26)).Concat(Enumerable.Range(48, 10))
                         .Concat(Enumerable.Range(96, 10)).Concat(Enumerable.Range(112, 24)))
                key.Items.Add(new KeyOption(code, KeyName(code)));
            key.DropDown += (_, _) => SizeKeyDropDown();
            foreach (ComboBox combo in new[] { buttons, key, vertices, colors })
            {
                combo.SelectedIndexChanged += (_, _) => { if (!updating) ResizeComboBox(combo); };
                combo.DropDown += (_, _) => SizeDropDown(combo);
                combo.FontChanged += (_, _) => ResizeComboBox(combo);
            }
            properties.ClientSizeChanged += (_, _) => ResizeComboBoxes();
            enabled.CheckedChanged += (_, _) =>
            {
                if (updating || Global.cpd.project == null) return;
                if (Global.cpd.project.VirtualPad == null)
                    Global.cpd.project.VirtualPad = VirtualPad.CreateDefault();
                Global.cpd.project.VirtualPad.Enabled = enabled.Checked;
                pad = Global.cpd.project.VirtualPad;
                selected ??= pad.Buttons.FirstOrDefault();
                RefreshControls();
                MarkChanged();
            };
            resetButton.Click += (_, _) =>
            {
                BindIfProjectChanged();
                if (pad == null) return;
                if (MessageBox.Show(resetButton, T("ResetConfirm"), T("Tab"), MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                    ResetPad();
            };
            addButton.Click += (_, _) =>
            {
                if (pad == null) return;
                selected = VirtualPad.Rectangle(T("NewButton"), 0, 10, 10, 80, 80);
                pad.Buttons.Add(selected);
                RefreshControls();
                MarkChanged();
            };
            removeButton.Click += (_, _) =>
            {
                if (pad == null || selected == null) return;
                pad.Buttons.Remove(selected);
                selected = pad.Buttons.FirstOrDefault();
                RefreshControls();
                MarkChanged();
            };
            buttons.SelectedIndexChanged += (_, _) =>
            {
                if (updating || pad == null) return;
                selected = buttons.SelectedIndex >= 0 ? pad.Buttons[buttons.SelectedIndex] : null;
                RefreshControls();
            };
            label.TextChanged += (_, _) => { if (!updating && selected != null) { selected.Label = label.Text; UpdateButtonName(); MarkChanged(); } };
            key.SelectedIndexChanged += (_, _) =>
            {
                if (updating || selected == null || key.SelectedItem is not KeyOption choice || selected.KeyCode == choice.Code) return;
                selected.KeyCode = choice.Code;
                UpdateButtonName();
                MarkChanged();
            };
            x.ValueChanged += (_, _) => ApplyBounds();
            y.ValueChanged += (_, _) => ApplyBounds();
            width.ValueChanged += (_, _) => ApplyBounds();
            height.ValueChanged += (_, _) => ApplyBounds();
            vertices.SelectedIndexChanged += (_, _) => RefreshVertex();
            vertexX.ValueChanged += (_, _) => ApplyVertex();
            vertexY.ValueChanged += (_, _) => ApplyVertex();
            addVertex.Click += (_, _) =>
            {
                if (selected == null || selected.Points.Count == 0) return;
                int index = Math.Max(0, vertices.SelectedIndex);
                var p = selected.Points[index];
                selected.Points.Insert(index + 1, new VirtualPadPoint(p.X, p.Y));
                RefreshControls(index + 1);
                MarkChanged();
            };
            removeVertex.Click += (_, _) =>
            {
                if (selected == null || selected.Points.Count <= 3 || vertices.SelectedIndex < 0) return;
                int index = vertices.SelectedIndex;
                selected.Points.RemoveAt(index);
                RefreshControls(Math.Min(index, selected.Points.Count - 1));
                MarkChanged();
            };
            colors.SelectedIndexChanged += (_, _) => RefreshColor();
            colorButton.Click += (_, _) =>
            {
                VirtualPadColor c = CurrentColor();
                if (c == null) return;
                using ColorDialog dialog = new() { Color = c.ToColor(), FullOpen = true };
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                c.R = dialog.Color.R; c.G = dialog.Color.G; c.B = dialog.Color.B;
                RefreshColor();
                MarkChanged();
            };
            alpha.ValueChanged += (_, _) =>
            {
                if (updating || CurrentColor() is not VirtualPadColor c) return;
                c.A = (byte)alpha.Value;
                MarkChanged();
            };
            rate.ValueChanged += (_, _) => { if (!updating && pad != null) { pad.Rate = (double)rate.Value; MarkChanged(); } };
            avoidAd.CheckedChanged += (_, _) => { if (!updating && pad != null) { pad.AvoidAD = avoidAd.Checked; MarkChanged(); } };
            previewActive.CheckedChanged += (_, _) => canvas.Invalidate();
            canvas.Paint += PaintCanvas;
            canvas.MouseDown += CanvasMouseDown;
            canvas.MouseMove += CanvasMouseMove;
            canvas.MouseUp += (_, _) => { dragPoints = null; canvas.Capture = false; };
            canvas.KeyDown += CanvasKeyDown;
            canvas.Resize += (_, _) => canvas.Invalidate();
        }

        private void AddField(string text, Control control)
        {
            properties.Controls.Add(new Label { Text = T(text), AutoSize = true, Margin = new Padding(3, 8, 3, 0) });
            properties.Controls.Add(control);
        }

        private int TextWidth(ComboBox combo, string text) =>
            TextRenderer.MeasureText(text, combo.Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width
            + SystemInformation.VerticalScrollBarWidth + LogicalToDeviceUnits(16);

        private void ResizeComboBox(ComboBox combo)
        {
            int available = properties.ClientSize.Width - properties.Padding.Horizontal - combo.Margin.Horizontal;
            if (available <= 0) return;
            int selectedWidth = combo.SelectedItem == null ? 0 : TextWidth(combo, combo.GetItemText(combo.SelectedItem));
            int desired = Math.Max(available, selectedWidth);
            if (combo == key) desired = Math.Max(desired, LogicalToDeviceUnits(240));
            if (combo.Width != desired) combo.Width = desired;
        }

        private void ResizeComboBoxes()
        {
            foreach (ComboBox combo in new[] { buttons, key, vertices, colors }) ResizeComboBox(combo);
        }

        private void SizeDropDown(ComboBox combo)
        {
            int width = combo.Width;
            foreach (object item in combo.Items)
                width = Math.Max(width, TextWidth(combo, combo.GetItemText(item)));
            combo.DropDownWidth = Math.Min(width, Screen.FromControl(combo).WorkingArea.Width);
        }

        private void SizeKeyDropDown()
        {
            key.DropDownHeight = key.ItemHeight * 10 + SystemInformation.BorderSize.Height * 2;
        }

        private void UpdateButtonName()
        {
            int index = buttons.SelectedIndex;
            if (index < 0) return;
            updating = true;
            buttons.Items[index] = ButtonName(selected);
            buttons.SelectedIndex = index;
            updating = false;
            ResizeComboBox(buttons);
        }

        private static string KeyName(int code)
        {
            if ((code >= 48 && code <= 57) || (code >= 65 && code <= 90))
                return ((char)code).ToString();
            if (code >= 96 && code <= 105)
                return string.Format(T("NumpadKey"), code - 96);
            if (code >= 112 && code <= 135)
                return $"F{code - 111}";
            return code switch
            {
                0 => T("UnassignedKey"),
                8 => "Backspace", 9 => "Tab", 13 => "Enter", 16 => "Shift",
                17 => "Ctrl", 18 => "Alt", 19 => "Pause", 20 => "Caps Lock",
                27 => "Esc", 32 => "Space", 33 => "Page Up", 34 => "Page Down",
                35 => "End", 36 => "Home", 37 => "←", 38 => "↑", 39 => "→", 40 => "↓",
                45 => "Insert", 46 => "Delete", 91 => "Windows (Left)", 92 => "Windows (Right)",
                93 => "Menu", 106 => "Num *", 107 => "Num +", 109 => "Num -",
                110 => "Num .", 111 => "Num /", 144 => "Num Lock", 145 => "Scroll Lock",
                188 => ",", 190 => ".", 191 => "/",
                _ => string.Format(T("UnknownKey"), code)
            };
        }

        private static string ButtonName(VirtualPadButton button) =>
            $"{button.Label} ({KeyName(button.KeyCode)})";

        private void SelectKey(int? code)
        {
            if (unknownKey != null)
            {
                key.Items.Remove(unknownKey);
                unknownKey = null;
            }
            if (code == null)
            {
                key.SelectedIndex = -1;
                return;
            }
            KeyOption option = key.Items.Cast<KeyOption>().FirstOrDefault(item => item.Code == code.Value);
            if (option == null)
            {
                unknownKey = new KeyOption(code.Value, KeyName(code.Value));
                key.Items.Add(unknownKey);
                option = unknownKey;
            }
            key.SelectedItem = option;
        }

        public void Bind()
        {
            boundProject = Global.cpd.project;
            pad = boundProject?.VirtualPad;
            selected = pad?.Buttons?.FirstOrDefault();
            RefreshControls();
        }

        public void BindIfProjectChanged()
        {
            if (boundProject != Global.cpd.project) Bind();
        }

        private void ResetPad()
        {
            VirtualPad defaults = VirtualPad.CreateDefault();
            defaults.Enabled = pad.Enabled;
            boundProject.VirtualPad = pad = defaults;
            selected = pad.Buttons.FirstOrDefault();
            dragPoints = null;
            canvas.Capture = false;
            RefreshControls(0);
            MarkChanged();
        }

        private static decimal Clamp(NumericUpDown control, decimal value) => Math.Clamp(value, control.Minimum, control.Maximum);

        private void RefreshControls(int vertexIndex = -1)
        {
            updating = true;
            enabled.Checked = pad?.Enabled == true;
            buttons.Items.Clear();
            if (pad != null)
            {
                foreach (var b in pad.Buttons) buttons.Items.Add(ButtonName(b));
                buttons.SelectedIndex = pad.Buttons.IndexOf(selected);
                rate.Value = Clamp(rate, (decimal)pad.Rate);
                avoidAd.Checked = pad.AvoidAD;
            }
            if (selected != null && selected.Points.Count > 0)
            {
                int left = selected.Points.Min(p => p.X), top = selected.Points.Min(p => p.Y);
                int right = selected.Points.Max(p => p.X), bottom = selected.Points.Max(p => p.Y);
                label.Text = selected.Label;
                x.Value = Clamp(x, left); y.Value = Clamp(y, top);
                width.Value = Clamp(width, Math.Max(1, right - left)); height.Value = Clamp(height, Math.Max(1, bottom - top));
            }
            SelectKey(selected?.KeyCode);
            int currentVertex = vertexIndex >= 0 ? vertexIndex : vertices.SelectedIndex;
            vertices.Items.Clear();
            if (selected != null)
                for (int i = 0; i < selected.Points.Count; i++) vertices.Items.Add((i + 1).ToString());
            vertices.SelectedIndex = vertices.Items.Count == 0 ? -1 : Math.Clamp(currentVertex, 0, vertices.Items.Count - 1);
            foreach (Control control in properties.Controls)
                if (control != enabled) control.Enabled = enabled.Checked;
            resetButton.Enabled = pad != null;
            buttons.Enabled = enabled.Checked && pad.Buttons.Count > 0;
            removeButton.Enabled = enabled.Checked && selected != null;
            addVertex.Enabled = enabled.Checked && selected != null && selected.Points.Count > 0;
            removeVertex.Enabled = enabled.Checked && selected != null && selected.Points.Count > 3;
            label.Enabled = key.Enabled = x.Enabled = y.Enabled = width.Enabled = height.Enabled = enabled.Checked && selected != null;
            vertices.Enabled = enabled.Checked && selected != null && selected.Points.Count > 0;
            vertexX.Enabled = vertexY.Enabled = vertices.Enabled;
            updating = false;
            RefreshVertex();
            RefreshColor();
            ResizeComboBoxes();
            canvas.Invalidate();
        }

        private void RefreshVertex()
        {
            if (updating || selected == null || vertices.SelectedIndex < 0) return;
            updating = true;
            var p = selected.Points[vertices.SelectedIndex];
            vertexX.Value = Clamp(vertexX, p.X);
            vertexY.Value = Clamp(vertexY, p.Y);
            updating = false;
        }

        private void ApplyVertex()
        {
            if (updating || selected == null || vertices.SelectedIndex < 0) return;
            var p = selected.Points[vertices.SelectedIndex];
            p.X = (int)vertexX.Value;
            p.Y = (int)vertexY.Value;
            RefreshGeometry();
            MarkChanged();
        }

        private void RefreshGeometry()
        {
            if (selected == null || selected.Points.Count == 0) return;
            Rectangle bounds = GetButtonBounds(selected);
            updating = true;
            x.Value = Clamp(x, bounds.Left);
            y.Value = Clamp(y, bounds.Top);
            width.Value = Clamp(width, Math.Max(1, bounds.Width));
            height.Value = Clamp(height, Math.Max(1, bounds.Height));
            updating = false;
            RefreshVertex();
        }

        private VirtualPadColor CurrentColor() => pad == null ? null : colors.SelectedIndex switch
        {
            0 => pad.Background, 1 => pad.ButtonColor, 2 => pad.ActiveColor, 3 => pad.TextColor, 4 => pad.BorderColor, _ => null
        };

        private void RefreshColor()
        {
            VirtualPadColor c = CurrentColor();
            if (c == null) return;
            updating = true;
            alpha.Value = c.A;
            colorButton.BackColor = Color.FromArgb(c.R, c.G, c.B);
            colorButton.ForeColor = c.R * 299 + c.G * 587 + c.B * 114 < 128000 ? Color.White : Color.Black;
            updating = false;
        }

        private void ApplyBounds()
        {
            if (updating || selected == null || selected.Points.Count == 0) return;
            int left = selected.Points.Min(p => p.X), top = selected.Points.Min(p => p.Y);
            int oldWidth = Math.Max(1, selected.Points.Max(p => p.X) - left);
            int oldHeight = Math.Max(1, selected.Points.Max(p => p.Y) - top);
            foreach (var p in selected.Points)
            {
                p.X = (int)x.Value + (int)Math.Round((p.X - left) * (double)width.Value / oldWidth);
                p.Y = (int)y.Value + (int)Math.Round((p.Y - top) * (double)height.Value / oldHeight);
            }
            RefreshVertex();
            MarkChanged();
        }

        private RectangleF CanvasBounds()
        {
            float scale = Math.Max(0.01f, Math.Min((canvas.ClientSize.Width - 20) / 500f, (canvas.ClientSize.Height - 20) / 200f));
            return new RectangleF((canvas.ClientSize.Width - 500 * scale) / 2, (canvas.ClientSize.Height - 200 * scale) / 2, 500 * scale, 200 * scale);
        }

        private Point ToPad(Point p)
        {
            RectangleF r = CanvasBounds();
            return new Point((int)Math.Round((p.X - r.X) * 500 / r.Width), (int)Math.Round((p.Y - r.Y) * 200 / r.Height));
        }

        private void PaintCanvas(object sender, PaintEventArgs e)
        {
            RectangleF r = CanvasBounds();
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var checker = new HatchBrush(HatchStyle.LargeCheckerBoard, Color.White, Color.LightGray)) e.Graphics.FillRectangle(checker, r);
            if (pad?.Enabled != true) return;
            var state = e.Graphics.Save();
            e.Graphics.SetClip(r);
            e.Graphics.TranslateTransform(r.X, r.Y);
            e.Graphics.ScaleTransform(r.Width / 500, r.Height / 200);
            using (var brush = new SolidBrush(pad.Background.ToColor())) e.Graphics.FillRectangle(brush, 0, 0, 500, 200);
            using var font = new Font(FontFamily.GenericMonospace, 24, GraphicsUnit.Pixel);
            foreach (var b in pad.Buttons)
            {
                if (b.Points.Count < 3) continue;
                Point[] points = b.Points.Select(p => new Point(p.X, p.Y)).ToArray();
                using (var brush = new SolidBrush(pad.ButtonColor.ToColor())) e.Graphics.FillPolygon(brush, points);
                if (b == selected && previewActive.Checked)
                    using (var brush = new SolidBrush(pad.ActiveColor.ToColor())) e.Graphics.FillPolygon(brush, points);
                using (var pen = new Pen(pad.BorderColor.ToColor(), 2)) e.Graphics.DrawPolygon(pen, points);
                Rectangle bounds = GetButtonBounds(b);
                using (var brush = new SolidBrush(pad.TextColor.ToColor()))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    e.Graphics.DrawString(b.Label, font, brush, bounds, format);
                if (b == selected)
                {
                    using var pen = new Pen(Color.DodgerBlue, 2) { DashStyle = DashStyle.Dash };
                    e.Graphics.DrawRectangle(pen, bounds);
                    e.Graphics.FillRectangle(Brushes.DodgerBlue, bounds.Right - 4, bounds.Bottom - 4, 8, 8);
                }
            }
            e.Graphics.Restore(state);
        }

        private static Rectangle GetButtonBounds(VirtualPadButton b)
        {
            int left = b.Points.Min(p => p.X), top = b.Points.Min(p => p.Y);
            return Rectangle.FromLTRB(left, top, b.Points.Max(p => p.X), b.Points.Max(p => p.Y));
        }

        private void CanvasMouseDown(object sender, MouseEventArgs e)
        {
            if (pad?.Enabled != true || e.Button != MouseButtons.Left) return;
            canvas.Focus();
            Point p = ToPad(e.Location);
            VirtualPadButton previous = selected;
            resizing = selected != null && selected.Points.Count > 0 &&
                Math.Abs(p.X - GetButtonBounds(selected).Right) <= 8 && Math.Abs(p.Y - GetButtonBounds(selected).Bottom) <= 8;
            if (!resizing)
            {
                selected = pad.Buttons.AsEnumerable().Reverse().FirstOrDefault(b =>
                {
                    if (b.Points.Count < 3) return false;
                    using GraphicsPath path = new();
                    path.AddPolygon(b.Points.Select(v => new Point(v.X, v.Y)).ToArray());
                    return path.IsVisible(p);
                });
            }
            if (selected != previous) RefreshControls();
            if (selected == null) return;
            dragStart = p;
            dragPoints = selected.Points.Select(v => new Point(v.X, v.Y)).ToArray();
            canvas.Capture = true;
        }

        private void CanvasMouseMove(object sender, MouseEventArgs e)
        {
            if (dragPoints == null || selected == null) return;
            Point p = ToPad(e.Location);
            int dx = p.X - dragStart.X, dy = p.Y - dragStart.Y;
            if (dx == 0 && dy == 0 && selected.Points.Select(v => new Point(v.X, v.Y)).SequenceEqual(dragPoints)) return;
            int left = dragPoints.Min(v => v.X), top = dragPoints.Min(v => v.Y);
            int w = Math.Max(1, dragPoints.Max(v => v.X) - left), h = Math.Max(1, dragPoints.Max(v => v.Y) - top);
            for (int i = 0; i < dragPoints.Length; i++)
            {
                selected.Points[i].X = resizing ? left + (int)Math.Round((dragPoints[i].X - left) * (double)Math.Max(1, w + dx) / w) : dragPoints[i].X + dx;
                selected.Points[i].Y = resizing ? top + (int)Math.Round((dragPoints[i].Y - top) * (double)Math.Max(1, h + dy) / h) : dragPoints[i].Y + dy;
            }
            RefreshGeometry();
            MarkChanged();
        }

        private void CanvasKeyDown(object sender, KeyEventArgs e)
        {
            if (pad?.Enabled != true || selected == null || selected.Points.Count == 0 || dragPoints != null) return;
            (int dx, int dy) = e.KeyData switch
            {
                Keys.Left => (-1, 0),
                Keys.Right => (1, 0),
                Keys.Up => (0, -1),
                Keys.Down => (0, 1),
                _ => (0, 0)
            };
            if (dx == 0 && dy == 0) return;
            e.Handled = true;
            e.SuppressKeyPress = true;
            if (selected.Points.Any(p =>
                (dx < 0 && p.X == int.MinValue) || (dx > 0 && p.X == int.MaxValue) ||
                (dy < 0 && p.Y == int.MinValue) || (dy > 0 && p.Y == int.MaxValue))) return;
            foreach (var p in selected.Points)
            {
                p.X += dx;
                p.Y += dy;
            }
            RefreshGeometry();
            MarkChanged();
        }

        private void MarkChanged()
        {
            canvas.Invalidate();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
