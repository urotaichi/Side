using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using MasaoPlus.Properties;

namespace MasaoPlus
{
    public class TextEditor : UserControl
    {
        public TextEditor()
        {
            InitializeComponent();
        }

        private void TextEditor_Load(object sender, EventArgs e)
        {
            StageTextEditor.LanguageOption = RichTextBoxLanguageOptions.UIFonts;
        }

        public void InitEditor()
        {
            StageTextEditor.SelectionStart = 0;
            TextLineNo.Refresh();
            TextRuler.Refresh();
        }

        public void AddBuffer()
        {
            if (Buffering)
            {
                if (TextBuffer.Count != ci + 1)
                {
                    TextBuffer.RemoveRange(ci + 1, TextBuffer.Count - (ci + 1));
                    CursorBuffer.RemoveRange(ci + 1, CursorBuffer.Count - (ci + 1));
                }
                TextBuffer.Add((string)StageTextEditor.Text.Clone());
                CursorBuffer.Add((StageTextEditor.SelectionStart == -1) ? 0 : StageTextEditor.SelectionStart);
                ci = TextBuffer.Count - 1;
                if (ci != 0)
                {
                    Global.state.EditFlag = true;
                }
            }
            SetUndoRedo();
        }

        public void Undo()
        {
            if (ci <= 0)
            {
                return;
            }
            ci--;
            RestoreTextState();
        }

        public void Redo()
        {
            if (ci >= TextBuffer.Count - 1)
            {
                return;
            }
            ci++;
            RestoreTextState();
        }

        private void RestoreTextState()
        {
            Global.state.EditFlag = true;
            Buffering = false;
            StageTextEditor.Text = (string)TextBuffer[ci].Clone();
            StageTextEditor.SelectionStart = CursorBuffer[ci];
            Buffering = true;
            SetUndoRedo();
        }

        private void SetUndoRedo()
        {
            if (ci == 0)
            {
                TextUndo.Enabled = false;
                Global.MainWnd.TMUndo.Enabled = false;
            }
            else
            {
                TextUndo.Enabled = true;
                Global.MainWnd.TMUndo.Enabled = true;
            }
            if (ci == TextBuffer.Count - 1)
            {
                TextRedo.Enabled = false;
                Global.MainWnd.TMRedo.Enabled = false;
                return;
            }
            TextRedo.Enabled = true;
            Global.MainWnd.TMRedo.Enabled = true;
        }

        public void BufferClear()
        {
            TextBuffer.Clear();
            CursorBuffer.Clear();
            ci = TextBuffer.Count - 1;
            SetUndoRedo();
        }

        private void TextBoxOwnerPanel_Resize(object sender, EventArgs e)
        {
            StageTextEditor.Width = TextBoxOwnerPanel.Width - 2;
            StageTextEditor.Height = TextBoxOwnerPanel.Height - 2;
        }

        private void StageTextEditor_KeyDown(object sender, KeyEventArgs e)
        {
            TextLineNo.Refresh();
            TextRuler.Refresh();
            LineInfoUpdate();
            if (!e.Control)
            {
                if (e.Modifiers == Keys.None)
                {
                    switch (e.KeyCode)
                    {
                        case Keys.F7:
                            Global.MainWnd.EditPatternChip_Click(this, new EventArgs());
                            return;
                        case Keys.F8:
                            Global.MainWnd.EditBackground_Click(this, new EventArgs());
                            break;
                        default:
                            return;
                    }
                }
                return;
            }
            Keys keyCode = e.KeyCode;
            switch (keyCode)
            {
                case Keys.Y:
                    Redo();
                    return;
                case Keys.Z:
                    Undo();
                    return;
                default:
                    switch (keyCode)
                    {
                        case Keys.F10:
                            Global.MainWnd.ProjectConfig_Click(this, new EventArgs());
                            return;
                        case Keys.F11:
                            Global.MainWnd.MSysConfig_Click(this, new EventArgs());
                            return;
                        default:
                            return;
                    }
            }
        }

        private void StageTextEditor_KeyUp(object sender, KeyEventArgs e)
        {
        }

        private void StageTextEditor_MouseDown(object sender, MouseEventArgs e)
        {
        }

        private void StageTextEditor_VScroll(object sender, EventArgs e)
        {
            TextLineNo.Refresh();
            TextRuler.Refresh();
            LineInfoUpdate();
        }

        private void LineInfoUpdate()
        {
            if (StageTextEditor.Text == "")
            {
                TextPositionInfo.Text = "";
                LineInfo.Text = "";
                TextStatus.Text = CoreText.Get("Core095");
                return;
            }
            int num = StageTextEditor.GetFirstCharIndexOfCurrentLine();
            int lineFromCharIndex = StageTextEditor.GetLineFromCharIndex(num);
            num = StageTextEditor.SelectionStart - num;

            if (Global.state.Use3rdMapDataCurrently)
            {
                string stagetext = StageTextEditor.Lines[lineFromCharIndex];
                string[] stagetextarray = stagetext.Split(',');
                string[] stagetextarray2 = new string(stagetext.ToCharArray(0, num)).Split([","], StringSplitOptions.RemoveEmptyEntries);
                TextPositionInfo.Text = CoreText.Format("Core096", lineFromCharIndex, stagetextarray2.Length);
                int length = stagetextarray.Length;
                LineInfo.Text = CoreText.Format("Core097", StageTextEditor.Lines.Length, length);
                if (length == Global.state.GetCByteWidth)
                {
                    SetTextStatus(CoreText.Get("Core052"));
                    return;
                }
                if (length > Global.state.GetCByteWidth)
                {
                    int num2 = length - Global.state.GetCByteWidth;
                    SetTextStatus(CoreText.Format("Core098", num2));
                    return;
                }
                int num3 = Global.state.GetCByteWidth - length;
                SetTextStatus(CoreText.Format("Core099", num3));
            }
            else
            {
                TextPositionInfo.Text = CoreText.Format("Core100", lineFromCharIndex, num);
                int length = StageTextEditor.Lines[lineFromCharIndex].Length;
                LineInfo.Text = CoreText.Format("Core101", StageTextEditor.Lines.Length, length);
                if (length == Global.state.GetCByteWidth)
                {
                    SetTextStatus(CoreText.Get("Core052"));
                    return;
                }
                if (length > Global.state.GetCByteWidth)
                {
                    int num2 = length - Global.state.GetCByteWidth;
                    SetTextStatus(CoreText.Format("Core102", num2));
                    return;
                }
                int num3 = Global.state.GetCByteWidth - length;
                SetTextStatus(CoreText.Format("Core103", num3));
            }
        }

        private void SetTextStatus(string status)
        {
            (int Line, int Position, string Element)? invalidElement = FindInvalidMapElement();
            TextStatus.Text = invalidElement.HasValue
                ? CoreText.Format("Core165", invalidElement.Value.Line + 1, invalidElement.Value.Position + 1, invalidElement.Value.Element)
                : status;
        }

        private (int Line, int Position, string Element)? FindInvalidMapElement()
        {
            string[] lines = StageTextEditor.Lines;
            for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                if (Global.state.Use3rdMapDataCurrently)
                {
                    string[] elements = lines[lineIndex].Split(',');
                    for (int position = 0; position < elements.Length; position++)
                    {
                        if (!IsKnownMapElement(elements[position]))
                        {
                            return (lineIndex, position, elements[position]);
                        }
                    }
                }
                else
                {
                    for (int position = 0; position < lines[lineIndex].Length; position++)
                    {
                        string element = lines[lineIndex][position].ToString();
                        if (!IsKnownMapElement(element))
                        {
                            return (lineIndex, position, element);
                        }
                    }
                }
            }
            return null;
        }

        private bool IsKnownMapElement(string element)
        {
            if (Global.state.MapEditMode)
            {
                return Global.MainWnd.MainDesigner.DrawWorldRef.ContainsKey(element);
            }
            if (Global.state.EditingForeground)
            {
                return Global.state.Use3rdMapDataCurrently
                    ? Global.MainWnd.MainDesigner.DrawItemCodeRef.ContainsKey(element)
                    : Global.MainWnd.MainDesigner.DrawItemRef.ContainsKey(element);
            }
            return Global.state.Use3rdMapDataCurrently
                ? Global.MainWnd.MainDesigner.DrawLayerCodeRef.ContainsKey(element)
                : Global.MainWnd.MainDesigner.DrawLayerRef.ContainsKey(element);
        }

        private void TextLineNo_Paint(object sender, PaintEventArgs e)
        {
            int num = Native.USER32.SendMessage(StageTextEditor.Handle, 206U, 0, 0);
            int lastVisibleRowIndex = GetLastVisibleRowIndex();
            int num2 = num;
            while (num2 <= lastVisibleRowIndex && num2 < StageTextEditor.Lines.Length)
            {
                int num3 = StageTextEditor.GetFirstCharIndexFromLine(num2);
                num3 = StageTextEditor.GetPositionFromCharIndex(num3).Y;
                int height = (int)e.Graphics.MeasureString(num2.ToString(), StageTextEditor.Font).Height;
                Color textColor;
                int length;
                if (Global.state.Use3rdMapDataCurrently)
                {
                    length = StageTextEditor.Lines[num2].Split(',').Length;
                }
                else
                {
                    length = StageTextEditor.Lines[num2].Length;
                }

                if (num2 == StageTextEditor.GetLineFromCharIndex(StageTextEditor.GetFirstCharIndexOfCurrentLine()))
                {
                    e.Graphics.FillRectangle(Brushes.RoyalBlue, new Rectangle(new Point(0, num3), new Size(TextLineNo.Width, height)));
                    textColor = SystemColors.Window;
                }
                else if (length == Global.state.GetCByteWidth && num2 < GUIDesigner.CurrentStageSize.y)
                {
                    textColor = SystemColors.WindowText;
                }
                else
                {
                    e.Graphics.FillRectangle(Brushes.Red, new Rectangle(new Point(0, num3), new Size(TextLineNo.Width, height)));
                    textColor = SystemColors.Window;
                }

                int num4 = (int)e.Graphics.MeasureString(num2.ToString(), StageTextEditor.Font).Width;
                DrawText(e.Graphics, num2.ToString(), StageTextEditor.Font, new Point(TextLineNo.Width - num4 - Global.definition.LineNoPaddingRight, num3 + Global.definition.LineNoPaddingTop), textColor);
                num2++;
            }
        }

        private static void DrawText(Graphics g, string s, Font f, Point p, Color c)
        {
            if (Global.config.localSystem.TextEditorGDIMode)
            {
                TextRenderer.DrawText(g, s, f, p, c);
                return;
            }
            using Brush brush = new SolidBrush(c);
            g.DrawString(s, f, brush, p);
        }

        public bool CanConvertTextSource()
        {
            if (StageTextEditor.Lines.Length != Global.state.GetCSSize.y)
            {
                return false;
            }
            foreach (string text in StageTextEditor.Lines)
            {
                if (Global.state.Use3rdMapDataCurrently)
                {
                    if (text.Split(',').Length != Global.state.GetCByteWidth)
                    {
                        return false;
                    }
                }
                else if (text.Length != Global.state.GetCByteWidth)
                {
                    return false;
                }
            }
            return FindInvalidMapElement() == null;
        }

        private int GetLastVisibleRowIndex()
        {
            Point pt = new(0, StageTextEditor.Height);
            int charIndexFromPosition = StageTextEditor.GetCharIndexFromPosition(pt);
            return StageTextEditor.GetLineFromCharIndex(charIndexFromPosition);
        }

        private void TextRuler_Paint(object sender, PaintEventArgs e)
        {
            int lineFromCharIndex = StageTextEditor.GetLineFromCharIndex(StageTextEditor.GetFirstCharIndexOfCurrentLine());
            int rulerStep = Global.definition.RulerStep;
            int num;
            if (StageTextEditor.GetFirstCharIndexFromLine(lineFromCharIndex + 1) == -1)
            {
                num = StageTextEditor.TextLength - StageTextEditor.GetFirstCharIndexFromLine(lineFromCharIndex) - 1;
            }
            else
            {
                num = StageTextEditor.GetFirstCharIndexFromLine(lineFromCharIndex + 1) - StageTextEditor.GetFirstCharIndexFromLine(lineFromCharIndex) - 1;
            }
            int firstCharIndexFromLine = StageTextEditor.GetFirstCharIndexFromLine(lineFromCharIndex);
            Point positionFromCharIndex = StageTextEditor.GetPositionFromCharIndex(StageTextEditor.SelectionStart);
            Point positionFromCharIndex2 = StageTextEditor.GetPositionFromCharIndex(StageTextEditor.SelectionStart + 1);
            e.Graphics.FillRectangle(Brushes.RoyalBlue, new Rectangle(new Point(positionFromCharIndex.X, 0), new Size((positionFromCharIndex2.X - positionFromCharIndex.X < 0) ? 5 : (positionFromCharIndex2.X - positionFromCharIndex.X), TextRuler.Height)));
            bool flag = false;
            for (int i = 0; i <= num; i += rulerStep)
            {
                if (Global.definition.RulerPutDot)
                {
                    flag = i % (rulerStep * 2) != 0;
                }
                positionFromCharIndex = StageTextEditor.GetPositionFromCharIndex(firstCharIndexFromLine + i);
                if (positionFromCharIndex.X >= (flag ? 1 : ((int)e.Graphics.MeasureString(i.ToString(), StageTextEditor.Font).Width * -1)))
                {
                    if (positionFromCharIndex.X > TextRuler.Width)
                    {
                        return;
                    }
                    if (flag)
                    {
                        e.Graphics.DrawLine(Pens.Black, new Point(positionFromCharIndex.X, TextRuler.Height / 2), new Point(positionFromCharIndex.X, TextRuler.Height));
                    }
                    else
                    {
                        e.Graphics.DrawLine(Pens.Black, new Point(positionFromCharIndex.X, 0), new Point(positionFromCharIndex.X, TextRuler.Height));
                        int num2 = (int)e.Graphics.MeasureString(i.ToString(), StageTextEditor.Font).Height;
                        DrawText(e.Graphics, i.ToString(), StageTextEditor.Font, new Point(positionFromCharIndex.X, TextRuler.Height - num2), SystemColors.WindowText);
                    }
                }
            }
        }

        private void StageTextEditor_TextChanged(object sender, EventArgs e)
        {
            LineInfoUpdate();
            if (CanConvertTextSource())
            {
                EnableTranslate.Enabled = true;
                EnableTranslate.Text = CoreText.Get("Core104");
                TextTestRun.Enabled = true;
                Global.MainWnd.TMTestRun.Enabled = true;
            }
            else
            {
                EnableTranslate.Enabled = false;
                EnableTranslate.Text = CoreText.Get("Core105");
                TextTestRun.Enabled = false;
                Global.MainWnd.TMTestRun.Enabled = false;
            }
            AddBuffer();
        }

        private void TextUndo_Click(object sender, EventArgs e)
        {
            Undo();
        }

        private void TextRedo_Click(object sender, EventArgs e)
        {
            Redo();
        }

        private void TextCut_Click(object sender, EventArgs e)
        {
            StageTextEditor.Cut();
        }

        private void TextCopy_Click(object sender, EventArgs e)
        {
            StageTextEditor.Copy();
        }

        private void TextPaste_Click(object sender, EventArgs e)
        {
            StageTextEditor.Paste();
        }

        private void TextTestRun_Click(object sender, EventArgs e)
        {
            Global.MainWnd.Testrun();
        }

        private void TextProjConfig_Click(object sender, EventArgs e)
        {
            Global.MainWnd.ProjectConfig_Click(sender, e);
        }

        private void StageTextEditor_SelectionChanged(object sender, EventArgs e)
        {
            TextLineNo.Refresh();
            TextRuler.Refresh();
            LineInfoUpdate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            TextEditorTable = new TableLayoutPanel();
            TextRuler = new PictureBox();
            TextLineNo = new PictureBox();
            TextBoxOwnerPanel = new Panel();
            StageTextEditor = new RichTextBox();
            TextEditorStatus = new StatusStrip();
            TextPositionInfo = new ToolStripStatusLabel();
            TextStatus = new ToolStripStatusLabel();
            LineInfo = new ToolStripStatusLabel();
            EnableTranslate = new ToolStripStatusLabel();
            TextEditorTool = new ToolStrip();
            StageLayer = new ToolStripDropDownButton();
            PatternChipLayer = new ToolStripMenuItem();
            BackgroundLayer = new ToolStripMenuItem();
            LayerSelector = new ToolStripMenuItem();
            LayerCount =
            [
                new ToolStripMenuItem()
            ];
            toolStripSeparator1 = new ToolStripSeparator();
            TextUndo = new ToolStripButton();
            TextRedo = new ToolStripButton();
            toolStripSeparator5 = new ToolStripSeparator();
            TextCut = new ToolStripButton();
            TextCopy = new ToolStripButton();
            TextPaste = new ToolStripButton();
            toolStripSeparator9 = new ToolStripSeparator();
            TextProjConfig = new ToolStripButton();
            TextTestRun = new ToolStripButton();
            TextEditorTable.SuspendLayout();
            ((ISupportInitialize)TextRuler).BeginInit();
            ((ISupportInitialize)TextLineNo).BeginInit();
            TextBoxOwnerPanel.SuspendLayout();
            TextEditorStatus.SuspendLayout();
            TextEditorTool.SuspendLayout();
            SuspendLayout();
            TextEditorTable.BackColor = SystemColors.Control;
            TextEditorTable.ColumnCount = 2;
            TextEditorTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40f));
            TextEditorTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            TextEditorTable.Controls.Add(TextRuler, 1, 0);
            TextEditorTable.Controls.Add(TextLineNo, 0, 1);
            TextEditorTable.Controls.Add(TextBoxOwnerPanel, 1, 1);
            TextEditorTable.Dock = DockStyle.Fill;
            TextEditorTable.Location = new Point(0, LogicalToDeviceUnits(25));
            TextEditorTable.Name = "TextEditorTable";
            TextEditorTable.RowCount = 2;
            TextEditorTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 23f));
            TextEditorTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            TextEditorTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
            TextEditorTable.Size = LogicalToDeviceUnits(new Size(553, 215));
            TextEditorTable.TabIndex = 5;
            TextRuler.BackColor = SystemColors.Window;
            TextRuler.BorderStyle = BorderStyle.FixedSingle;
            TextRuler.Dock = DockStyle.Fill;
            TextRuler.Location = new Point(LogicalToDeviceUnits(41), LogicalToDeviceUnits(1));
            TextRuler.Margin = new Padding(1);
            TextRuler.Name = "TextRuler";
            TextRuler.Size = LogicalToDeviceUnits(new Size(511, 21));
            TextRuler.TabIndex = 2;
            TextRuler.TabStop = false;
            TextRuler.Paint += TextRuler_Paint;
            TextLineNo.BackColor = SystemColors.Window;
            TextLineNo.BorderStyle = BorderStyle.FixedSingle;
            TextLineNo.Dock = DockStyle.Fill;
            TextLineNo.Location = new Point(LogicalToDeviceUnits(1), LogicalToDeviceUnits(24));
            TextLineNo.Margin = new Padding(1);
            TextLineNo.Name = "TextLineNo";
            TextLineNo.Padding = new Padding(0, 0, 3, 0);
            TextLineNo.Size = LogicalToDeviceUnits(new Size(38, 190));
            TextLineNo.TabIndex = 3;
            TextLineNo.TabStop = false;
            TextLineNo.Paint += TextLineNo_Paint;
            TextBoxOwnerPanel.BackColor = Color.Gray;
            TextBoxOwnerPanel.Controls.Add(StageTextEditor);
            TextBoxOwnerPanel.Dock = DockStyle.Fill;
            TextBoxOwnerPanel.Location = new Point(LogicalToDeviceUnits(40), LogicalToDeviceUnits(23));
            TextBoxOwnerPanel.Margin = new Padding(0);
            TextBoxOwnerPanel.Name = "TextBoxOwnerPanel";
            TextBoxOwnerPanel.Padding = new Padding(1);
            TextBoxOwnerPanel.Size = LogicalToDeviceUnits(new Size(513, 192));
            TextBoxOwnerPanel.TabIndex = 1;
            StageTextEditor.BorderStyle = BorderStyle.None;
            StageTextEditor.DetectUrls = false;
            StageTextEditor.Dock = DockStyle.Fill;
            StageTextEditor.Font = new Font("ＭＳ ゴシック", 8.25f, FontStyle.Regular, GraphicsUnit.Point, 128);
            StageTextEditor.Location = new Point(LogicalToDeviceUnits(1), LogicalToDeviceUnits(1));
            StageTextEditor.Margin = new Padding(1);
            StageTextEditor.Name = "StageTextEditor";
            StageTextEditor.Size = LogicalToDeviceUnits(new Size(511, 190));
            StageTextEditor.TabIndex = 0;
            StageTextEditor.Text = "";
            StageTextEditor.WordWrap = false;
            StageTextEditor.KeyDown += StageTextEditor_KeyDown;
            StageTextEditor.VScroll += StageTextEditor_VScroll;
            StageTextEditor.MouseUp += StageTextEditor_MouseDown;
            StageTextEditor.HScroll += StageTextEditor_VScroll;
            StageTextEditor.SelectionChanged += StageTextEditor_SelectionChanged;
            StageTextEditor.MouseMove += StageTextEditor_MouseDown;
            StageTextEditor.MouseDown += StageTextEditor_MouseDown;
            StageTextEditor.KeyUp += StageTextEditor_KeyUp;
            StageTextEditor.TextChanged += StageTextEditor_TextChanged;
            TextEditorStatus.Items.AddRange(
            [
                TextPositionInfo,
                TextStatus,
                LineInfo,
                EnableTranslate
            ]);
            TextEditorStatus.Location = new Point(0, LogicalToDeviceUnits(240));
            TextEditorStatus.Name = "TextEditorStatus";
            TextEditorStatus.Size = LogicalToDeviceUnits(new Size(553, 27));
            TextEditorStatus.SizingGrip = false;
            TextEditorStatus.TabIndex = 6;
            TextEditorStatus.Text = "statusStrip1";
            TextPositionInfo.BorderSides = ToolStripStatusLabelBorderSides.Right;
            TextPositionInfo.Name = "TextPositionInfo";
            TextPositionInfo.Size = LogicalToDeviceUnits(new Size(42, 22));
            TextPositionInfo.Text = "None";
            TextPositionInfo.TextAlign = ContentAlignment.MiddleLeft;
            TextStatus.Name = "TextStatus";
            TextStatus.Size = LogicalToDeviceUnits(new Size(226, 22));
            TextStatus.Spring = true;
            TextStatus.Text = "Ready.";
            TextStatus.TextAlign = ContentAlignment.MiddleLeft;
            LineInfo.BorderSides = ToolStripStatusLabelBorderSides.Left | ToolStripStatusLabelBorderSides.Right;
            LineInfo.Name = "LineInfo";
            LineInfo.Size = LogicalToDeviceUnits(new Size(66, 22));
            LineInfo.Text = CoreText.Get("Core106");
            EnableTranslate.Enabled = false;
            EnableTranslate.Name = "EnableTranslate";
            EnableTranslate.Size = LogicalToDeviceUnits(new Size(204, 22));
            EnableTranslate.Text = CoreText.Get("Core105");
            TextEditorTool.Items.AddRange(
            [
                StageLayer,
                toolStripSeparator1,
                TextUndo,
                TextRedo,
                toolStripSeparator5,
                TextCut,
                TextCopy,
                TextPaste,
                toolStripSeparator9,
                TextProjConfig,
                TextTestRun
            ]);
            TextEditorTool.Location = new Point(0, 0);
            TextEditorTool.Name = "TextEditorTool";
            TextEditorTool.Size = LogicalToDeviceUnits(new Size(553, 25));
            TextEditorTool.TabIndex = 7;
            TextEditorTool.Text = "toolStrip1";
            StageLayer.DisplayStyle = ToolStripItemDisplayStyle.Image;
            StageLayer.DropDownItems.AddRange(
            [
                PatternChipLayer,
                BackgroundLayer,
                LayerSelector
            ]);
            StageLayer.Image = new IconImageView(DeviceDpi, Resources.layers).View();
            StageLayer.ImageTransparentColor = Color.Magenta;
            StageLayer.Name = "StageLayer";
            StageLayer.Size = LogicalToDeviceUnits(new Size(29, 22));
            StageLayer.Text = CoreText.Get("Core107");
            PatternChipLayer.Checked = true;
            PatternChipLayer.CheckState = CheckState.Checked;
            PatternChipLayer.Name = "PatternChipLayer";
            PatternChipLayer.ShortcutKeyDisplayString = "F7";
            PatternChipLayer.Size = LogicalToDeviceUnits(new Size(247, 22));
            PatternChipLayer.Text = CoreText.Get("Core108");
            BackgroundLayer.Name = "BackgroundLayer";
            BackgroundLayer.ShortcutKeyDisplayString = "F8";
            BackgroundLayer.Size = LogicalToDeviceUnits(new Size(247, 22));
            BackgroundLayer.Text = CoreText.Get("Core109");
            LayerSelector.DisplayStyle = ToolStripItemDisplayStyle.Text;
            LayerSelector.DropDownItems.AddRange(
            [
                LayerCount[0],
            ]);
            LayerSelector.Name = "LayerSelector";
            LayerSelector.Size = LogicalToDeviceUnits(new Size(275, 22));
            LayerSelector.Text = CoreText.Get("Core110");
            LayerSelector.Visible = false;
            LayerCount[0].Name = "LayerCount1";
            LayerCount[0].Size = LogicalToDeviceUnits(new Size(180, 22));
            LayerCount[0].Text = CoreText.Get("Core111");
            LayerCount[0].Click += (sender, e) =>
            {
                Global.MainWnd.LayerCount_Click(0);
            };
            toolStripSeparator1.Name = "toolStripSeparator1";
            toolStripSeparator1.Size = LogicalToDeviceUnits(new Size(6, 25));
            TextUndo.DisplayStyle = ToolStripItemDisplayStyle.Image;
            TextUndo.Image = new IconImageView(DeviceDpi, Resources.undo).View();
            TextUndo.ImageTransparentColor = Color.Magenta;
            TextUndo.Name = "TextUndo";
            TextUndo.Size = LogicalToDeviceUnits(new Size(23, 22));
            TextUndo.Text = CoreText.Get("Core112");
            TextUndo.Click += TextUndo_Click;
            TextRedo.DisplayStyle = ToolStripItemDisplayStyle.Image;
            TextRedo.Image = new IconImageView(DeviceDpi, Resources.redo).View();
            TextRedo.ImageTransparentColor = Color.Magenta;
            TextRedo.Name = "TextRedo";
            TextRedo.Size = LogicalToDeviceUnits(new Size(23, 22));
            TextRedo.Text = CoreText.Get("Core113");
            TextRedo.Click += TextRedo_Click;
            toolStripSeparator5.Name = "toolStripSeparator5";
            toolStripSeparator5.Size = new Size(6, 25);
            TextCut.DisplayStyle = ToolStripItemDisplayStyle.Image;
            TextCut.Image = new IconImageView(DeviceDpi, Resources.cut).View();
            TextCut.ImageTransparentColor = Color.Magenta;
            TextCut.Name = "TextCut";
            TextCut.Size = LogicalToDeviceUnits(new Size(23, 22));
            TextCut.Text = CoreText.Get("Core114");
            TextCut.Click += TextCut_Click;
            TextCopy.DisplayStyle = ToolStripItemDisplayStyle.Image;
            TextCopy.Image = new IconImageView(DeviceDpi, Resources.copy).View();
            TextCopy.ImageTransparentColor = Color.Magenta;
            TextCopy.Name = "TextCopy";
            TextCopy.Size = LogicalToDeviceUnits(new Size(23, 22));
            TextCopy.Text = CoreText.Get("Core115");
            TextCopy.Click += TextCopy_Click;
            TextPaste.DisplayStyle = ToolStripItemDisplayStyle.Image;
            TextPaste.Image = new IconImageView(DeviceDpi, Resources.paste).View();
            TextPaste.ImageTransparentColor = Color.Magenta;
            TextPaste.Name = "TextPaste";
            TextPaste.Size = LogicalToDeviceUnits(new Size(23, 22));
            TextPaste.Text = CoreText.Get("Core116");
            TextPaste.Click += TextPaste_Click;
            toolStripSeparator9.Name = "toolStripSeparator9";
            toolStripSeparator9.Size = LogicalToDeviceUnits(new Size(6, 25));
            TextProjConfig.DisplayStyle = ToolStripItemDisplayStyle.Image;
            TextProjConfig.Image = new IconImageView(DeviceDpi, Resources.map_edit).View();
            TextProjConfig.ImageTransparentColor = Color.Magenta;
            TextProjConfig.Name = "TextProjConfig";
            TextProjConfig.Size = LogicalToDeviceUnits(new Size(23, 22));
            TextProjConfig.Text = CoreText.Get("Core117");
            TextProjConfig.Click += TextProjConfig_Click;
            TextTestRun.DisplayStyle = ToolStripItemDisplayStyle.Image;
            TextTestRun.Image = new IconImageView(DeviceDpi, Resources.testrunstage).View();
            TextTestRun.ImageTransparentColor = Color.Magenta;
            TextTestRun.Name = "TextTestRun";
            TextTestRun.Size = LogicalToDeviceUnits(new Size(23, 22));
            TextTestRun.Text = CoreText.Get("Core118");
            TextTestRun.Click += TextTestRun_Click;
            // AutoScaleDimensions = new SizeF(6f, 12f);
            // AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(TextEditorTable);
            Controls.Add(TextEditorTool);
            Controls.Add(TextEditorStatus);
            Name = "TextEditor";
            Size = LogicalToDeviceUnits(new Size(553, 267));
            Load += TextEditor_Load;
            TextEditorTable.ResumeLayout(false);
            ((ISupportInitialize)TextRuler).EndInit();
            ((ISupportInitialize)TextLineNo).EndInit();
            TextBoxOwnerPanel.ResumeLayout(false);
            TextEditorStatus.ResumeLayout(false);
            TextEditorStatus.PerformLayout();
            TextEditorTool.ResumeLayout(false);
            TextEditorTool.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        private readonly List<string> TextBuffer = [];

        private readonly List<int> CursorBuffer = [];

        private int ci = -1;

        private bool Buffering = true;

        private readonly IContainer components;

        private TableLayoutPanel TextEditorTable;

        private PictureBox TextRuler;

        private PictureBox TextLineNo;

        private Panel TextBoxOwnerPanel;

        private StatusStrip TextEditorStatus;

        private ToolStripStatusLabel TextPositionInfo;

        private ToolStripStatusLabel TextStatus;

        private ToolStripStatusLabel LineInfo;

        private ToolStripStatusLabel EnableTranslate;

        private ToolStrip TextEditorTool;

        private ToolStripButton TextUndo;

        private ToolStripButton TextRedo;

        private ToolStripSeparator toolStripSeparator5;

        private ToolStripButton TextCut;

        private ToolStripButton TextCopy;

        private ToolStripButton TextPaste;

        private ToolStripSeparator toolStripSeparator9;

        private ToolStripButton TextProjConfig;

        private ToolStripButton TextTestRun;

        public RichTextBox StageTextEditor;

        private ToolStripSeparator toolStripSeparator1;

        public ToolStripDropDownButton StageLayer;

        public ToolStripMenuItem PatternChipLayer;

        public ToolStripMenuItem BackgroundLayer;

        public ToolStripMenuItem LayerSelector;

        public List<ToolStripMenuItem> LayerCount;
    }
}
