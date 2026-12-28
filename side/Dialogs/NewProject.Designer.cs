namespace MasaoPlus.Dialogs
{
	public partial class NewProject : global::System.Windows.Forms.Form
	{
		protected override void Dispose(bool disposing)
		{
			if (disposing && this.components != null)
			{
				this.components.Dispose();
			}
			base.Dispose(disposing);
		}

		private void InitializeComponent()
		{
			this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
			this.components = new global::System.ComponentModel.Container();
			this.groupBox2 = new global::System.Windows.Forms.GroupBox();
			this.LayerPatternBrowse = new global::System.Windows.Forms.Button();
			this.LayerPattern = new global::System.Windows.Forms.TextBox();
			this.LPLabel = new global::System.Windows.Forms.Label();
			this.label1 = new global::System.Windows.Forms.Label();
			this.GameoverBrowse = new global::System.Windows.Forms.Button();
			this.GameoverImage = new global::System.Windows.Forms.TextBox();
			this.GOLabel = new global::System.Windows.Forms.Label();
			this.EndingImageBrowse = new global::System.Windows.Forms.Button();
			this.EndingImage = new global::System.Windows.Forms.TextBox();
			this.EILabel = new global::System.Windows.Forms.Label();
			this.TitleImageBrowse = new global::System.Windows.Forms.Button();
			this.TitleImage = new global::System.Windows.Forms.TextBox();
			this.TILabel = new global::System.Windows.Forms.Label();
			this.MapChipBrowse = new global::System.Windows.Forms.Button();
			this.MapChip = new global::System.Windows.Forms.TextBox();
			this.MCLabel = new global::System.Windows.Forms.Label();
			this.RuntimeSet = new global::System.Windows.Forms.ComboBox();
			this.RSLabel = new global::System.Windows.Forms.Label();
			this.ProjectName = new global::System.Windows.Forms.TextBox();
			this.PNLabel = new global::System.Windows.Forms.Label();
			this.RootDirBrowse = new global::System.Windows.Forms.Button();
			this.RootDir = new global::System.Windows.Forms.TextBox();
			this.RDLabel = new global::System.Windows.Forms.Label();
			this.Cancel = new global::System.Windows.Forms.Button();
			this.OK = new global::System.Windows.Forms.Button();
			this.HelpTip = new global::System.Windows.Forms.ToolTip(this.components);
			this.StageNum = new global::System.Windows.Forms.NumericUpDown();
			this.label2 = new global::System.Windows.Forms.Label();
			this.LayerUnsupNotice = new global::System.Windows.Forms.Label();
			this.Use3rdMapData = new global::System.Windows.Forms.CheckBox();
			this.groupBox2.SuspendLayout();
			((global::System.ComponentModel.ISupportInitialize)this.StageNum).BeginInit();
			base.SuspendLayout();
			this.groupBox2.Controls.Add(this.LayerUnsupNotice);
			this.groupBox2.Controls.Add(this.LayerPatternBrowse);
			this.groupBox2.Controls.Add(this.LayerPattern);
			this.groupBox2.Controls.Add(this.LPLabel);
			this.groupBox2.Controls.Add(this.label1);
			this.groupBox2.Controls.Add(this.GameoverBrowse);
			this.groupBox2.Controls.Add(this.GameoverImage);
			this.groupBox2.Controls.Add(this.GOLabel);
			this.groupBox2.Controls.Add(this.EndingImageBrowse);
			this.groupBox2.Controls.Add(this.EndingImage);
			this.groupBox2.Controls.Add(this.EILabel);
			this.groupBox2.Controls.Add(this.TitleImageBrowse);
			this.groupBox2.Controls.Add(this.TitleImage);
			this.groupBox2.Controls.Add(this.TILabel);
			this.groupBox2.Controls.Add(this.MapChipBrowse);
			this.groupBox2.Controls.Add(this.MapChip);
			this.groupBox2.Controls.Add(this.MCLabel);
			this.groupBox2.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(12), base.LogicalToDeviceUnits(112));
			this.groupBox2.Name = "groupBox2";
			this.groupBox2.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(515, 164));
			this.groupBox2.TabIndex = 7;
			this.groupBox2.TabStop = false;
			this.groupBox2.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_groupBox2_Text");
			this.LayerPatternBrowse.FlatStyle = global::System.Windows.Forms.FlatStyle.Popup;
			this.LayerPatternBrowse.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(490), base.LogicalToDeviceUnits(43));
			this.LayerPatternBrowse.Name = "LayerPatternBrowse";
			this.LayerPatternBrowse.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(19, 19));
			this.LayerPatternBrowse.TabIndex = 10;
			this.LayerPatternBrowse.Text = "...";
			this.LayerPatternBrowse.UseVisualStyleBackColor = true;
			this.LayerPatternBrowse.Click += new global::System.EventHandler(this.LayerPatternBrowse_Click);
			this.LayerPattern.BackColor = global::System.Drawing.SystemColors.Window;
			this.LayerPattern.BorderStyle = global::System.Windows.Forms.BorderStyle.FixedSingle;
			this.LayerPattern.ForeColor = global::System.Drawing.SystemColors.WindowText;
			this.LayerPattern.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(110), base.LogicalToDeviceUnits(43));
			this.LayerPattern.Name = "LayerPattern";
			this.LayerPattern.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(374, 19));
			this.LayerPattern.TabIndex = 9;
			this.HelpTip.SetToolTip(this.LayerPattern, DesignerText.Get("DesignerText_side_Dialogs_NewProject_LayerPattern_ToolTip"));
			this.LayerPattern.TextChanged += new global::System.EventHandler(this.ValidPathEmptiable);
			this.LPLabel.AutoSize = true;
			this.LPLabel.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(6), base.LogicalToDeviceUnits(45));
			this.LPLabel.Name = "LPLabel";
			this.LPLabel.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(92, 12));
			this.LPLabel.TabIndex = 8;
			this.LPLabel.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_LPLabel_Text");
			this.label1.AutoSize = true;
			this.label1.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(237), base.LogicalToDeviceUnits(143));
			this.label1.Margin = new global::System.Windows.Forms.Padding(3, 3, 3, 0);
			this.label1.Name = "label1";
			this.label1.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(272, 12));
			this.label1.TabIndex = 20;
			this.label1.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_label1_Text");
			this.GameoverBrowse.FlatStyle = global::System.Windows.Forms.FlatStyle.Popup;
			this.GameoverBrowse.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(490), base.LogicalToDeviceUnits(118));
			this.GameoverBrowse.Name = "GameoverBrowse";
			this.GameoverBrowse.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(19, 19));
			this.GameoverBrowse.TabIndex = 19;
			this.GameoverBrowse.Text = "...";
			this.GameoverBrowse.UseVisualStyleBackColor = true;
			this.GameoverBrowse.Click += new global::System.EventHandler(this.GameoverBrowse_Click);
			this.GameoverImage.BackColor = global::System.Drawing.SystemColors.Window;
			this.GameoverImage.BorderStyle = global::System.Windows.Forms.BorderStyle.FixedSingle;
			this.GameoverImage.ForeColor = global::System.Drawing.SystemColors.WindowText;
			this.GameoverImage.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(110), base.LogicalToDeviceUnits(118));
			this.GameoverImage.Name = "GameoverImage";
			this.GameoverImage.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(374, 19));
			this.GameoverImage.TabIndex = 18;
			this.HelpTip.SetToolTip(this.GameoverImage, DesignerText.Get("DesignerText_side_Dialogs_NewProject_GameoverImage_ToolTip"));
			this.GameoverImage.TextChanged += new global::System.EventHandler(this.ValidPathEmptiable);
			this.GOLabel.AutoSize = true;
			this.GOLabel.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(6), base.LogicalToDeviceUnits(121));
			this.GOLabel.Name = "GOLabel";
			this.GOLabel.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(98, 12));
			this.GOLabel.TabIndex = 17;
			this.GOLabel.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_GOLabel_Text");
			this.EndingImageBrowse.FlatStyle = global::System.Windows.Forms.FlatStyle.Popup;
			this.EndingImageBrowse.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(490), base.LogicalToDeviceUnits(92));
			this.EndingImageBrowse.Name = "EndingImageBrowse";
			this.EndingImageBrowse.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(19, 19));
			this.EndingImageBrowse.TabIndex = 16;
			this.EndingImageBrowse.Text = "...";
			this.EndingImageBrowse.UseVisualStyleBackColor = true;
			this.EndingImageBrowse.Click += new global::System.EventHandler(this.EndingImageBrowse_Click);
			this.EndingImage.BackColor = global::System.Drawing.SystemColors.Window;
			this.EndingImage.BorderStyle = global::System.Windows.Forms.BorderStyle.FixedSingle;
			this.EndingImage.ForeColor = global::System.Drawing.SystemColors.WindowText;
			this.EndingImage.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(110), base.LogicalToDeviceUnits(93));
			this.EndingImage.Name = "EndingImage";
			this.EndingImage.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(374, 19));
			this.EndingImage.TabIndex = 15;
			this.HelpTip.SetToolTip(this.EndingImage, DesignerText.Get("DesignerText_side_Dialogs_NewProject_EndingImage_ToolTip"));
			this.EndingImage.TextChanged += new global::System.EventHandler(this.ValidPathEmptiable);
			this.EILabel.AutoSize = true;
			this.EILabel.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(6), base.LogicalToDeviceUnits(95));
			this.EILabel.Name = "EILabel";
			this.EILabel.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(82, 12));
			this.EILabel.TabIndex = 14;
			this.EILabel.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_EILabel_Text");
			this.TitleImageBrowse.FlatStyle = global::System.Windows.Forms.FlatStyle.Popup;
			this.TitleImageBrowse.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(490), base.LogicalToDeviceUnits(68));
			this.TitleImageBrowse.Name = "TitleImageBrowse";
			this.TitleImageBrowse.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(19, 19));
			this.TitleImageBrowse.TabIndex = 13;
			this.TitleImageBrowse.Text = "...";
			this.TitleImageBrowse.UseVisualStyleBackColor = true;
			this.TitleImageBrowse.Click += new global::System.EventHandler(this.TitleImageBrowse_Click);
			this.TitleImage.BackColor = global::System.Drawing.SystemColors.Window;
			this.TitleImage.BorderStyle = global::System.Windows.Forms.BorderStyle.FixedSingle;
			this.TitleImage.ForeColor = global::System.Drawing.SystemColors.WindowText;
			this.TitleImage.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(110), base.LogicalToDeviceUnits(68));
			this.TitleImage.Name = "TitleImage";
			this.TitleImage.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(374, 19));
			this.TitleImage.TabIndex = 12;
			this.HelpTip.SetToolTip(this.TitleImage, DesignerText.Get("DesignerText_side_Dialogs_NewProject_TitleImage_ToolTip"));
			this.TitleImage.TextChanged += new global::System.EventHandler(this.ValidPathEmptiable);
			this.TILabel.AutoSize = true;
			this.TILabel.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(8), base.LogicalToDeviceUnits(70));
			this.TILabel.Name = "TILabel";
			this.TILabel.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(64, 12));
			this.TILabel.TabIndex = 11;
			this.TILabel.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_TILabel_Text");
			this.MapChipBrowse.FlatStyle = global::System.Windows.Forms.FlatStyle.Popup;
			this.MapChipBrowse.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(490), base.LogicalToDeviceUnits(18));
			this.MapChipBrowse.Name = "MapChipBrowse";
			this.MapChipBrowse.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(19, 19));
			this.MapChipBrowse.TabIndex = 7;
			this.MapChipBrowse.Text = "...";
			this.MapChipBrowse.UseVisualStyleBackColor = true;
			this.MapChipBrowse.Click += new global::System.EventHandler(this.MapChipBrowse_Click);
			this.MapChip.BackColor = global::System.Drawing.SystemColors.Window;
			this.MapChip.BorderStyle = global::System.Windows.Forms.BorderStyle.FixedSingle;
			this.MapChip.ForeColor = global::System.Drawing.SystemColors.WindowText;
			this.MapChip.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(110), base.LogicalToDeviceUnits(18));
			this.MapChip.Name = "MapChip";
			this.MapChip.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(374, 19));
			this.MapChip.TabIndex = 6;
			this.HelpTip.SetToolTip(this.MapChip, DesignerText.Get("DesignerText_side_Dialogs_NewProject_MapChip_ToolTip"));
			this.MapChip.TextChanged += new global::System.EventHandler(this.ValidPathEmptiable);
			this.MCLabel.AutoSize = true;
			this.MCLabel.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(6), base.LogicalToDeviceUnits(20));
			this.MCLabel.Name = "MCLabel";
			this.MCLabel.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(66, 12));
			this.MCLabel.TabIndex = 5;
			this.MCLabel.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_MCLabel_Text");
			this.RuntimeSet.DropDownStyle = global::System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.RuntimeSet.DropDownWidth = 500;
			this.RuntimeSet.FlatStyle = global::System.Windows.Forms.FlatStyle.Popup;
			this.RuntimeSet.FormattingEnabled = true;
			this.RuntimeSet.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(111), base.LogicalToDeviceUnits(62));
			this.RuntimeSet.Name = "RuntimeSet";
			this.RuntimeSet.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(416, 20));
			this.RuntimeSet.TabIndex = 1;
			this.HelpTip.SetToolTip(this.RuntimeSet, DesignerText.Get("DesignerText_side_Dialogs_NewProject_RuntimeSet_ToolTip"));
			this.RuntimeSet.SelectedIndexChanged += new global::System.EventHandler(this.RuntimeSet_SelectedIndexChanged);
			this.RSLabel.AutoSize = true;
			this.RSLabel.Font = new global::System.Drawing.Font("MS UI Gothic", 9f, global::System.Drawing.FontStyle.Bold, global::System.Drawing.GraphicsUnit.Point, 128);
			this.RSLabel.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(12), base.LogicalToDeviceUnits(65));
			this.RSLabel.Name = "RSLabel";
			this.RSLabel.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(82, 12));
			this.RSLabel.TabIndex = 0;
			this.RSLabel.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_RSLabel_Text");
			this.ProjectName.BorderStyle = global::System.Windows.Forms.BorderStyle.FixedSingle;
			this.ProjectName.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(111), base.LogicalToDeviceUnits(12));
			this.ProjectName.Name = "ProjectName";
			this.ProjectName.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(205, 19));
			this.ProjectName.TabIndex = 1;
			this.ProjectName.Text = "NewProject";
			this.HelpTip.SetToolTip(this.ProjectName, DesignerText.Get("DesignerText_side_Dialogs_NewProject_ProjectName_ToolTip"));
			this.ProjectName.TextChanged += new global::System.EventHandler(this.ValidText);
			this.PNLabel.AutoSize = true;
			this.PNLabel.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(12), base.LogicalToDeviceUnits(14));
			this.PNLabel.Name = "PNLabel";
			this.PNLabel.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(68, 12));
			this.PNLabel.TabIndex = 0;
			this.PNLabel.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_PNLabel_Text");
			this.RootDirBrowse.FlatStyle = global::System.Windows.Forms.FlatStyle.Popup;
			this.RootDirBrowse.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(508), base.LogicalToDeviceUnits(37));
			this.RootDirBrowse.Name = "RootDirBrowse";
			this.RootDirBrowse.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(19, 19));
			this.RootDirBrowse.TabIndex = 6;
			this.RootDirBrowse.Text = "...";
			this.RootDirBrowse.UseVisualStyleBackColor = true;
			this.RootDirBrowse.Click += new global::System.EventHandler(this.RootDirBrowse_Click);
			this.RootDir.BorderStyle = global::System.Windows.Forms.BorderStyle.FixedSingle;
			this.RootDir.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(111), base.LogicalToDeviceUnits(37));
			this.RootDir.Name = "RootDir";
			this.RootDir.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(391, 19));
			this.RootDir.TabIndex = 5;
			this.HelpTip.SetToolTip(this.RootDir, DesignerText.Get("DesignerText_side_Dialogs_NewProject_RootDir_ToolTip"));
			this.RootDir.TextChanged += new global::System.EventHandler(this.ValidDir);
			this.RDLabel.AutoSize = true;
			this.RDLabel.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(12), base.LogicalToDeviceUnits(39));
			this.RDLabel.Name = "RDLabel";
			this.RDLabel.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(82, 12));
			this.RDLabel.TabIndex = 4;
			this.RDLabel.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_RDLabel_Text");
			this.Cancel.DialogResult = global::System.Windows.Forms.DialogResult.Cancel;
			this.Cancel.FlatStyle = global::System.Windows.Forms.FlatStyle.Popup;
			this.Cancel.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(418), base.LogicalToDeviceUnits(282));
			this.Cancel.Name = "Cancel";
			this.Cancel.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(109, 23));
			this.Cancel.TabIndex = 10;
			this.Cancel.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_Cancel_Text");
			this.Cancel.UseVisualStyleBackColor = true;
			this.OK.FlatStyle = global::System.Windows.Forms.FlatStyle.Popup;
			this.OK.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(303), base.LogicalToDeviceUnits(282));
			this.OK.Name = "OK";
			this.OK.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(109, 23));
			this.OK.TabIndex = 9;
			this.OK.Text = "OK";
			this.OK.UseVisualStyleBackColor = true;
			this.OK.Click += new global::System.EventHandler(this.OK_Click);
			this.HelpTip.ToolTipTitle = DesignerText.Get("DesignerText_side_Dialogs_NewProject_ToolTipTitle");
			this.StageNum.Font = new global::System.Drawing.Font("MS UI Gothic", 9.75f, global::System.Drawing.FontStyle.Regular, global::System.Drawing.GraphicsUnit.Point, 128);
			this.StageNum.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(485), base.LogicalToDeviceUnits(11));
			global::System.Windows.Forms.NumericUpDown stageNum = this.StageNum;
			int[] array = new int[4];
			array[0] = 4;
			stageNum.Maximum = new decimal(array);
			global::System.Windows.Forms.NumericUpDown stageNum2 = this.StageNum;
			int[] array2 = new int[4];
			array2[0] = 1;
			stageNum2.Minimum = new decimal(array2);
			this.StageNum.Name = "StageNum";
			this.StageNum.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(42, 20));
			this.StageNum.TabIndex = 3;
			this.HelpTip.SetToolTip(this.StageNum, DesignerText.Get("DesignerText_side_Dialogs_NewProject_StageNum_ToolTip"));
			global::System.Windows.Forms.NumericUpDown stageNum3 = this.StageNum;
			int[] array3 = new int[4];
			array3[0] = 1;
			stageNum3.Value = new decimal(array3);
			this.label2.AutoSize = true;
			this.label2.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(338), base.LogicalToDeviceUnits(14));
			this.label2.Name = "label2";
			this.label2.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(141, 12));
			this.label2.TabIndex = 2;
			this.label2.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_label2_Text");
			this.LayerUnsupNotice.BackColor = global::System.Drawing.Color.LightGray;
			this.LayerUnsupNotice.ForeColor = global::System.Drawing.Color.Gray;
			this.LayerUnsupNotice.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(108), base.LogicalToDeviceUnits(43));
			this.LayerUnsupNotice.Margin = new global::System.Windows.Forms.Padding(3);
			this.LayerUnsupNotice.Name = "LayerUnsupNotice";
			this.LayerUnsupNotice.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(401, 19));
			this.LayerUnsupNotice.TabIndex = 21;
			this.LayerUnsupNotice.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_LayerUnsupNotice_Text");
			this.LayerUnsupNotice.TextAlign = global::System.Drawing.ContentAlignment.MiddleCenter;
			this.LayerUnsupNotice.Visible = false;
			this.Use3rdMapData.AutoSize = true;
			this.Use3rdMapData.Location = new global::System.Drawing.Point(base.LogicalToDeviceUnits(12), base.LogicalToDeviceUnits(87));
			this.Use3rdMapData.Name = "Use3rdMapData";
			this.Use3rdMapData.Size = base.LogicalToDeviceUnits(new global::System.Drawing.Size(252, 17));
			this.Use3rdMapData.TabIndex = 11;
			this.Use3rdMapData.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_Use3rdMapData_Text");
			this.Use3rdMapData.UseVisualStyleBackColor = true;
			this.HelpTip.SetToolTip(this.Use3rdMapData, DesignerText.Get("DesignerText_side_Dialogs_NewProject_Use3rdMapData_ToolTip"));
			base.AcceptButton = this.OK;
			//base.AutoScaleDimensions = new global::System.Drawing.SizeF(6f, 12f);
			//base.AutoScaleMode = global::System.Windows.Forms.AutoScaleMode.Font;
			base.CancelButton = this.Cancel;
			base.ClientSize = base.LogicalToDeviceUnits(new global::System.Drawing.Size(539, 317));
			base.ControlBox = false;
			base.Controls.Add(this.StageNum);
			base.Controls.Add(this.label2);
			base.Controls.Add(this.OK);
			base.Controls.Add(this.Cancel);
			base.Controls.Add(this.groupBox2);
			base.Controls.Add(this.Use3rdMapData);
			base.Controls.Add(this.PNLabel);
			base.Controls.Add(this.ProjectName);
			base.Controls.Add(this.RootDir);
			base.Controls.Add(this.RDLabel);
			base.Controls.Add(this.RootDirBrowse);
			base.Controls.Add(this.RuntimeSet);
			base.Controls.Add(this.RSLabel);
			base.FormBorderStyle = global::System.Windows.Forms.FormBorderStyle.FixedToolWindow;
			base.Name = "NewProject";
			base.ShowIcon = false;
			base.ShowInTaskbar = false;
			base.StartPosition = global::System.Windows.Forms.FormStartPosition.CenterParent;
			this.Text = DesignerText.Get("DesignerText_side_Dialogs_NewProject_Form_Text");
			base.Load += new global::System.EventHandler(this.NewProject_Load);
			base.Shown += new global::System.EventHandler(this.NewProject_Shown);
			this.groupBox2.ResumeLayout(false);
			this.groupBox2.PerformLayout();
			((global::System.ComponentModel.ISupportInitialize)this.StageNum).EndInit();
			base.ResumeLayout(false);
			base.PerformLayout();
		}

		private global::System.ComponentModel.IContainer components;

		private global::System.Windows.Forms.GroupBox groupBox2;

		private global::System.Windows.Forms.ComboBox RuntimeSet;

		private global::System.Windows.Forms.Label RSLabel;

		private global::System.Windows.Forms.Button MapChipBrowse;

		private global::System.Windows.Forms.TextBox MapChip;

		private global::System.Windows.Forms.Label MCLabel;

		private global::System.Windows.Forms.TextBox ProjectName;

		private global::System.Windows.Forms.Label PNLabel;

		private global::System.Windows.Forms.Button RootDirBrowse;

		private global::System.Windows.Forms.TextBox RootDir;

		private global::System.Windows.Forms.Label RDLabel;

		private global::System.Windows.Forms.Button Cancel;

		private global::System.Windows.Forms.Button OK;

		private global::System.Windows.Forms.Button GameoverBrowse;

		private global::System.Windows.Forms.TextBox GameoverImage;

		private global::System.Windows.Forms.Label GOLabel;

		private global::System.Windows.Forms.Button EndingImageBrowse;

		private global::System.Windows.Forms.TextBox EndingImage;

		private global::System.Windows.Forms.Label EILabel;

		private global::System.Windows.Forms.Button TitleImageBrowse;

		private global::System.Windows.Forms.TextBox TitleImage;

		private global::System.Windows.Forms.Label TILabel;

		private global::System.Windows.Forms.Label label1;

		private global::System.Windows.Forms.ToolTip HelpTip;

		private global::System.Windows.Forms.Button LayerPatternBrowse;

		private global::System.Windows.Forms.TextBox LayerPattern;

		private global::System.Windows.Forms.Label LPLabel;

		private global::System.Windows.Forms.Label label2;

		private global::System.Windows.Forms.NumericUpDown StageNum;

		private global::System.Windows.Forms.Label LayerUnsupNotice;

		private global::System.Windows.Forms.CheckBox Use3rdMapData;
	}
}
