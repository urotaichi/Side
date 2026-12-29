using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using MasaoPlus.Dialogs;
using MasaoPlus.Properties;
#if !MICROSOFT_STORE
using WMPLib;
#endif

namespace MasaoPlus.Controls
{
    public partial class ConfigList : UserControl
    {
        protected sealed class ListItem(int index, string label)
        {
            public int Index { get; } = index;
            public string Label { get; } = label;

            public override string ToString() => Label;
        }

        protected sealed class ListCell : DataGridViewComboBoxCell
        {
            public ListCell()
            {
                FlatStyle = FlatStyle.Popup;
                DisplayMember = nameof(ListItem.Label);
                ValueMember = nameof(ListItem.Index);
            }

            public override object ParseFormattedValue(object formattedValue, DataGridViewCellStyle cellStyle,
                TypeConverter formattedValueTypeConverter, TypeConverter valueTypeConverter)
            {
                if (DataGridView?.CurrentCell == this &&
                    DataGridView.EditingControl is DataGridViewComboBoxEditingControl editor &&
                    editor.SelectedIndex >= 0)
                {
                    return ((ListItem)Items[editor.SelectedIndex]).Index;
                }

                return base.ParseFormattedValue(formattedValue, cellStyle, formattedValueTypeConverter, valueTypeConverter);
            }
        }

        private class ComboBoxColumnHandler
        {
            private readonly DataGridView _dataGridView;

            public bool IsSynchronizingSelection { get; private set; }

            public ComboBoxColumnHandler(DataGridView dataGridView)
            {
                _dataGridView = dataGridView;
                _dataGridView.EditingControlShowing += DataGridView_EditingControlShowing;
            }

            private void DataGridView_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
            {
                if (e.Control is ComboBox comboBox)
                {
                    // 現在の列がComboBox列かチェック
                    if (_dataGridView.CurrentCell is DataGridViewComboBoxCell)
                    {
                        if (_dataGridView.CurrentCell is ListCell listCell &&
                            listCell.Value is int selectedIndex &&
                            comboBox is DataGridViewComboBoxEditingControl editor &&
                            editor.SelectedIndex != selectedIndex)
                        {
                            IsSynchronizingSelection = true;
                            try
                            {
                                editor.SelectedIndex = selectedIndex;
                                editor.EditingControlValueChanged = false;
                                _dataGridView.NotifyCurrentCellDirty(false);
                            }
                            finally
                            {
                                IsSynchronizingSelection = false;
                            }
                        }

                        // 最大幅を計算
                        int maxWidth = CalculateMaxDropDownWidth(comboBox);

                        // 画面の右端を超えないように調整
                        int maxAllowedWidth = Screen.FromControl(_dataGridView).WorkingArea.Width -
                                            _dataGridView.GetCellDisplayRectangle(_dataGridView.CurrentCell.ColumnIndex,
                                            _dataGridView.CurrentCell.RowIndex, false).Left;
                        comboBox.DropDownWidth = Math.Min(maxWidth, maxAllowedWidth);
                    }
                }
            }

            private static int CalculateMaxDropDownWidth(ComboBox comboBox)
            {
                int maxWidth = 0;
                using (Graphics g = comboBox.CreateGraphics())
                {
                    foreach (object item in comboBox.Items)
                    {
                        int width = (int)g.MeasureString(item.ToString(), comboBox.Font).Width;
                        maxWidth = Math.Max(maxWidth, width);
                    }
                }
                return maxWidth + SystemInformation.VerticalScrollBarWidth + 10;
            }
        }

        private readonly ComboBoxColumnHandler _comboBoxHandler;

        protected bool IsSynchronizingListSelection => _comboBoxHandler?.IsSynchronizingSelection == true;

        public ConfigList()
        {
            InitializeComponent();
            _comboBoxHandler = new ComboBoxColumnHandler(ConfView);
        }

        public virtual void Prepare()
        {
            ConfigSelector.Items.Clear();
            ConfigSelector.Items.Add(ControlsText.Get("ConfigCategoryAll"));
            foreach (string text in Global.cpd.project.Config.Categories)
            {
                if (text == null) continue;
                string displayCategory = text;
                foreach (ConfigParam parameter in Global.cpd.project.Config.Configurations)
                {
                    if (parameter.Category == text)
                    {
                        displayCategory = parameter.DisplayCategory;
                        if (displayCategory != text) break;
                    }
                }
                ConfigSelector.Items.Add(displayCategory);
            }
            ConfigSelector.SelectedIndex = 0;
        }

        public virtual void Reload()
        {
            ConfigSelector_SelectedIndexChanged(this, new EventArgs());
        }


        // 表示を変える
        protected virtual void ConfigSelector_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ConfigSelector.Items.Count < 1)
            {
                return;
            }

            ClearAndPrepareView();
            PopulateConfigurationRows();
            ApplyWrapModeIfEnabled();
        }

        private void ClearAndPrepareView()
        {
            OrigIdx.Clear();
            ConfView.Rows.Clear();
        }

        private void PopulateConfigurationRows()
        {
            for (int i = 0; i < Global.cpd.project.Config.Configurations.Length; i++)
            {
                ConfigParam configParam = Global.cpd.project.Config.Configurations[i];
                if (ShouldIncludeConfiguration(configParam))
                {
                    TrackSpecialIndices(configParam, i);
                    AddConfigurationRow(configParam, i);
                }
            }
        }

        private bool ShouldIncludeConfiguration(ConfigParam configParam)
        {
            bool isInSelectedCategory = ConfigSelector.SelectedIndex == 0 ||
                                      configParam.Category == Global.cpd.project.Config.Categories[ConfigSelector.SelectedIndex - 1];

            bool isNotSpecialRelation = configParam.Relation != "STAGENUM" &&
                                      configParam.Relation != "STAGESTART" &&
                                      configParam.Relation != "STAGESELECT";

            return isInSelectedCategory && isNotSpecialRelation;
        }

        private void TrackSpecialIndices(ConfigParam configParam, int index)
        {
            if (configParam.Name == "width")
                width_index = index;
            else if (configParam.Name == "height")
                height_index = index;
        }

        private void AddConfigurationRow(ConfigParam configParam, int originalIndex)
        {
            OrigIdx.Add(originalIndex);
            ConfView.Rows.Add([configParam.DisplayDescription, configParam.Value]);

            int rowIndex = OrigIdx.Count - 1;
            SetupCellForConfigType(configParam, rowIndex);
            SetRowBackgroundColor(configParam, rowIndex);
        }

        private void SetupCellForConfigType(ConfigParam configParam, int rowIndex)
        {
            switch (configParam.Type)
            {
                case ConfigParam.Types.b:
                case ConfigParam.Types.b0:
                    SetupBooleanCell(configParam, rowIndex, "true", "false");
                    break;
                case ConfigParam.Types.b2:
                    SetupBooleanCell(configParam, rowIndex, "false", "true");
                    break;
                case ConfigParam.Types.i:
                    SetupNumericCell(configParam, rowIndex);
                    break;
                case ConfigParam.Types.t:
                    SetupTextCell(configParam, rowIndex);
                    break;
                case ConfigParam.Types.f:
                case ConfigParam.Types.f_i:
                case ConfigParam.Types.f_a:
                    SetupFileCell(configParam, rowIndex);
                    break;
                case ConfigParam.Types.l:
                    SetupListCell(configParam, rowIndex);
                    break;
                case ConfigParam.Types.l_a:
                    SetupAthleticListCell(configParam, rowIndex);
                    break;
                case ConfigParam.Types.c:
                    SetupColorCell(configParam, rowIndex);
                    break;
            }
        }

        private void SetupBooleanCell(ConfigParam configParam, int rowIndex, string trueValue, string falseValue)
        {
            DataGridViewCheckBoxCell cell = new()
            {
                TrueValue = trueValue,
                FalseValue = falseValue
            };

            if (bool.TryParse(configParam.Value, out bool flag))
            {
                cell.Value = (configParam.Type == ConfigParam.Types.b2 ? !flag : flag).ToString();
            }
            else
            {
                cell.Value = false;
            }

            ConfView[1, rowIndex] = cell;
        }

        private void SetupNumericCell(ConfigParam configParam, int rowIndex)
        {
            DataGridViewNumericUpdownCell cell = new()
            {
                Value = configParam.Value
            };
            if (int.TryParse(configParam.Min, out int min))
            {
                cell.Min = min;
            }
            if (int.TryParse(configParam.Max, out int max))
            {
                cell.Max = max;
            }
            ConfView[1, rowIndex] = cell;
        }

        private void SetupTextCell(ConfigParam configParam, int rowIndex)
        {
            if (Global.config.localSystem.UsePropExTextEditor)
            {
                DataGridViewButtonCell cell = new()
                {
                    Value = configParam.Value,
                    FlatStyle = FlatStyle.Popup
                };
                ConfView[1, rowIndex] = cell;
            }
            else
            {
                ConfView[1, rowIndex].Value = configParam.Value;
                ConfView[1, rowIndex].Style.WrapMode = DataGridViewTriState.True;
                ConfView[1, rowIndex].Style.Alignment = DataGridViewContentAlignment.TopLeft;
                ConfView[1, rowIndex].ToolTipText = ControlsText.Get("ConfigTextNewlineTooltip");
            }
        }

        private void SetupFileCell(ConfigParam configParam, int rowIndex)
        {
            DataGridViewButtonCell cell = new()
            {
                Value = configParam.Value + "...",
                FlatStyle = FlatStyle.Popup
            };
            ConfView[1, rowIndex] = cell;
        }

        private void SetupListCell(ConfigParam configParam, int rowIndex)
        {
            DataGridViewComboBoxCell cell = new ListCell();
            AddListItems(cell, configParam);

            if (int.TryParse(configParam.Value, out int num) && num <= cell.Items.Count && num > 0)
            {
                cell.Value = num - 1;
            }
            else
            {
                cell.Value = 0;
            }

            ConfView[1, rowIndex] = cell;
        }

        private void SetupAthleticListCell(ConfigParam configParam, int rowIndex)
        {
            DataGridViewComboBoxCell cell = new ListCell();
            AddListItems(cell, configParam);

            int MaxAthleticNumber = Global.cpd.runtime.Definitions.MaxAthleticNumber;
            if (int.TryParse(configParam.Value, out int num) &&
                (num > 0 && num <= MaxAthleticNumber || num >= 1001 && num <= 1249))
            {
                if (num <= MaxAthleticNumber)
                {
                    cell.Value = num - 1;
                }
                else
                {
                    cell.Value = num - (1001 - MaxAthleticNumber);
                }
            }
            else
            {
                cell.Value = 0;
            }

            ConfView[1, rowIndex] = cell;
        }

        private static void AddListItems(DataGridViewComboBoxCell cell, ConfigParam configParam)
        {
            for (int i = 0; i < configParam.ListItems.Length; i++)
            {
                cell.Items.Add(new ListItem(i, configParam.GetDisplayListItem(i)));
            }
        }

        private void SetupColorCell(ConfigParam configParam, int rowIndex)
        {
            DataGridViewButtonCell cell = new()
            {
                Value = configParam.Value
            };

            Colors colors = new(configParam.Value);
            cell.Style.BackColor = colors.c;
            cell.Style.SelectionBackColor = colors.c;
            cell.FlatStyle = FlatStyle.Popup;

            ConfView[1, rowIndex] = cell;
        }

        private void SetRowBackgroundColor(ConfigParam configParam, int rowIndex)
        {
            ConfView.Rows[rowIndex].DefaultCellStyle.BackColor = configParam.Category switch
            {
                "システム" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.LightCyan : Color.DarkCyan,
                "表示" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.AliceBlue : Color.DarkBlue,
                "BGM" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.GhostWhite : Color.DarkSlateGray,
                "効果音" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.SeaShell : Color.Maroon,
                "仕掛け" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.MistyRose : Color.DarkRed,
                "障害物" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.MistyRose : Color.DarkRed,
                "画像" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.Honeydew : Color.DarkOliveGreen,
                "装備" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.MintCream : Color.DarkGreen,
                "敵" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.Lavender : Color.DarkMagenta,
                "お店" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.LavenderBlush : Color.DarkViolet,
                "地図" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.Azure : Color.DarkSlateBlue,
                "オリジナルボス" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.LightYellow : Color.DarkGoldenrod,
                "リンク土管" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.MistyRose : Color.DarkRed,
                "メッセージ" => (Global.state.DarkMode == SystemColorMode.Classic) ? Color.OldLace : Color.Firebrick,
                _ => default,
            };

            if (Global.state.DarkMode == SystemColorMode.Dark)
            {
                ConfView.Rows[rowIndex].DefaultCellStyle.SelectionForeColor = Color.White;
            }
        }

        public void ApplyWrapModeIfEnabled()
        {
            if (Global.config.localSystem.WrapPropText)
                ConfView.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        }

        protected virtual void ConfigSelector_Resize(object sender, EventArgs e)
        {
            ConfigSelector.Refresh();
        }

        protected virtual void ConfView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (!IsValidCellEventArgs(e))
            {
                return;
            }

            int configIndex = OrigIdx[e.RowIndex];
            ConfigParam configParam = Global.cpd.project.Config.Configurations[configIndex];

            if (HandleConfigParamClick(configParam, configIndex, e))
            {
                Global.state.EditFlag = true;
            }
        }

        private bool IsValidCellEventArgs(DataGridViewCellEventArgs e)
        {
            return e.ColumnIndex == 1 &&
                   e.RowIndex >= 0 &&
                   e.RowIndex < OrigIdx.Count;
        }

        private bool HandleConfigParamClick(ConfigParam configParam, int configIndex, DataGridViewCellEventArgs e)
        {
            return configParam.Type switch
            {
                ConfigParam.Types.t => HandleTextConfig(configParam, configIndex, e),
                ConfigParam.Types.f or ConfigParam.Types.f_i or ConfigParam.Types.f_a => HandleFileConfig(configParam, configIndex, e),
                ConfigParam.Types.c => HandleColorConfig(configParam, configIndex, e),
                ConfigParam.Types.l or ConfigParam.Types.l_a => false,
                _ => false
            };
        }

        private bool HandleTextConfig(ConfigParam configParam, int configIndex, DataGridViewCellEventArgs e)
        {
            if (!Global.config.localSystem.UsePropExTextEditor)
            {
                return false;
            }

            using PropertyTextInputDialog dialog = new();
            dialog.InputStr = configParam.Value;

            if (dialog.ShowDialog() != DialogResult.Cancel)
            {
                ConfView[e.ColumnIndex, e.RowIndex].Value = dialog.InputStr;
                Global.cpd.project.Config.Configurations[configIndex].Value = dialog.InputStr;
                return true;
            }

            return false;
        }

        private bool HandleFileConfig(ConfigParam configParam, int configIndex, DataGridViewCellEventArgs e)
        {
            using OpenFileDialog openFileDialog = new();
            SetupFileDialog(openFileDialog, configParam);

            if (openFileDialog.ShowDialog() != DialogResult.OK)
            {
                return false;
            }

            string selectedFile = openFileDialog.FileName;
            string targetPath = Path.Combine(Global.cpd.where, Path.GetFileName(selectedFile));

            if (!TryCopyFileToProject(selectedFile, ref targetPath))
            {
                return false;
            }

            UpdateFileConfigValue(configParam, configIndex, targetPath, e);
            HandleFileConfigRelations(configParam, configIndex);

            return true;
        }

        private static void SetupFileDialog(OpenFileDialog dialog, ConfigParam configParam)
        {
            dialog.InitialDirectory = Global.cpd.where;
            dialog.FileName = configParam.Value;

            dialog.Filter = configParam.Type switch
            {
                ConfigParam.Types.f_i => ControlsText.Get("FileDialogImageFiles") + "(*.gif;*.png;*.jpg;*.bmp;*.webp)|*.gif;*.png;*.jpg;*.bmp;*.webp|" + ControlsText.Get("FileDialogAllFiles") + " (*.*)|*.*",
                ConfigParam.Types.f_a => ControlsText.Get("FileDialogAudioFiles") + "(*.wav;*.mp3;*.ogg)|*.wav;*.mp3;*.ogg|" + ControlsText.Get("FileDialogAllFiles") + " (*.*)|*.*",
                _ => ControlsText.Get("FileDialogAllFiles") + " (*.*)|*.*"
            };
        }

        protected static bool TryCopyFileToProject(string sourceFile, ref string targetPath)
        {
            if (IsInProjectDirectory(sourceFile))
            {
                return true;
            }

            if (!ConfirmFileCopy())
            {
                return false;
            }

            while (true)
            {
                try
                {
                    File.Copy(sourceFile, targetPath, true);
                    return true;
                }
                catch (IOException)
                {
                    if (!HandleFileCopyError(sourceFile, ref targetPath))
                    {
                        return false;
                    }
                }
            }
        }

        private static bool ConfirmFileCopy()
        {
            string message = ControlsText.Format("FileCopyConfirmMessage", Environment.NewLine);

            return MessageBox.Show(message, ControlsText.Get("FileAddTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        private static bool HandleFileCopyError(string sourceFile, ref string targetPath)
        {
            MessageBox.Show(ControlsText.Format("FileCopyFailedMessage", Environment.NewLine),
                          ControlsText.Get("FileCopyFailedTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);

            return GetAlternativeFilePath(sourceFile, ref targetPath);
        }

        private static bool GetAlternativeFilePath(string sourceFile, ref string targetPath)
        {
            while (true)
            {
                using SaveFileDialog saveDialog = new();
                SetupSaveDialog(saveDialog, sourceFile, targetPath);

                if (saveDialog.ShowDialog() != DialogResult.OK)
                {
                    return false;
                }

                if (ValidateAlternativePath(saveDialog.FileName, ref targetPath))
                {
                    return true;
                }
            }
        }

        private static void SetupSaveDialog(SaveFileDialog dialog, string sourceFile, string targetPath)
        {
            dialog.InitialDirectory = Path.GetDirectoryName(targetPath);
            dialog.FileName = Path.GetFileName(targetPath);
            dialog.Filter = ControlsText.Get("FileDialogSaveFile") + "|*" + Path.GetExtension(sourceFile);
            dialog.AddExtension = true;
            dialog.DefaultExt = Path.GetExtension(sourceFile);
            dialog.OverwritePrompt = true;
        }

        private static bool ValidateAlternativePath(string selectedPath, ref string targetPath)
        {
            string fullSelectedPath = Path.GetFullPath(selectedPath);
            string selectedDirectory = Path.TrimEndingDirectorySeparator(Path.GetDirectoryName(fullSelectedPath));
            string projectDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Global.cpd.where));
            if (!string.Equals(selectedDirectory, projectDirectory, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(ControlsText.Get("ProjectDirectoryOnlyMessage"),
                              ControlsText.Get("SelectionErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                return false;
            }

            targetPath = fullSelectedPath;
            return true;
        }

        private static bool IsInProjectDirectory(string filePath)
        {
            string fileDirectory = Path.TrimEndingDirectorySeparator(Path.GetDirectoryName(Path.GetFullPath(filePath)));
            string projectDirectory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Global.cpd.where));
            return string.Equals(fileDirectory, projectDirectory, StringComparison.OrdinalIgnoreCase);
        }

        private void UpdateFileConfigValue(ConfigParam configParam, int configIndex, string filePath, DataGridViewCellEventArgs e)
        {
            string fileName = Path.GetFileName(filePath);
            ConfView[e.ColumnIndex, e.RowIndex].Value = $"{fileName}...";
            Global.cpd.project.Config.Configurations[configIndex].Value = fileName;
            if (Global.cpd.project.Config.Configurations[configIndex].Relation == "PATTERN" || Global.cpd.project.Config.Configurations[configIndex].Relation == "LAYERCHIP")
            {
                if (Global.cpd.project.Config.Configurations[configIndex].Relation == "PATTERN")
                {
                    ProjectLoading.SetStageDataSources();
                }
                else if (Global.cpd.project.Config.Configurations[configIndex].Relation == "LAYERCHIP")
                {
                    ProjectLoading.SetLayerDataSources();
                }
                Global.MainWnd.LayerObjectConfigList.ConfView.Rows.Clear();
                Global.MainWnd.LayerObjectConfigList.PopulateLayerObjectRows(Global.MainWnd.LayerObjectConfigList.ConfigSelector.SelectedIndex);
            }
        }

        private static void HandleFileConfigRelations(ConfigParam configParam, int configIndex)
        {
            string relation = configParam.Relation;
            if (string.IsNullOrEmpty(relation))
            {
                HandleSpecialFileConfigs(configParam);
                return;
            }

            RefreshDesignerForRelation(relation);
            HandleSpecialFileConfigs(configParam);
        }

        protected static void RefreshDesignerForRelation(string relation)
        {
            switch (relation)
            {
                case "PATTERN":
                    Global.MainWnd.MainDesigner.PrepareImages();
                    Global.MainWnd.MainDesigner.UpdateForegroundBuffer();
                    if (!Global.state.EditingForeground)
                    {
                        Global.MainWnd.MainDesigner.InitTransparent();
                    }
                    break;
                case "LAYERCHIP":
                    Global.MainWnd.MainDesigner.PrepareImages();
                    Global.MainWnd.MainDesigner.UpdateBackgroundBuffer();
                    Global.MainWnd.MainDesigner.InitTransparentForBackground();
                    break;
            }
            Global.MainWnd.MainDesigner.Refresh();
        }

        private static void HandleSpecialFileConfigs(ConfigParam configParam)
        {
            if (configParam.Name == "filename_oriboss_left1")
            {
                Global.MainWnd.MainDesigner.PrepareImages();
                Global.MainWnd.MainDesigner.UpdateForegroundBuffer();
                Global.MainWnd.MainDesigner.Refresh();
            }
            else if (reg_file_prepare().IsMatch(configParam.Name))
            {
                Global.MainWnd.MainDesigner.PrepareImages();
                Global.MainWnd.MainDesigner.UpdateForegroundBuffer();
                Global.MainWnd.MainDesigner.UpdateBackgroundBuffer();
                Global.MainWnd.MainDesigner.Refresh();
            }
        }

        private bool HandleColorConfig(ConfigParam configParam, int configIndex, DataGridViewCellEventArgs e)
        {
            using ColorDialog colorDialog = new();
            Colors colors = new(configParam.Value);
            colorDialog.Color = colors.c;

            if (colorDialog.ShowDialog() != DialogResult.OK)
            {
                return false;
            }

            UpdateColorConfigValue(colors, colorDialog.Color, configIndex, e);
            if (!string.IsNullOrEmpty(configParam.Relation) && configParam.Relation.StartsWith("BACKGROUND"))
            {
                HandleBackgroundColorUpdate(configParam, colorDialog.Color);
            }

            return true;
        }

        private void UpdateColorConfigValue(Colors colors, Color newColor, int configIndex, DataGridViewCellEventArgs e)
        {
            colors.c = newColor;
            ConfView[e.ColumnIndex, e.RowIndex].Value = colors.ToString();
            ConfView[e.ColumnIndex, e.RowIndex].Style.BackColor = colors.c;
            ConfView[e.ColumnIndex, e.RowIndex].Style.SelectionBackColor = colors.c;
            Global.cpd.project.Config.Configurations[configIndex].Value = colors.ToString();
        }

        private static void HandleBackgroundColorUpdate(ConfigParam configParam, Color color)
        {
            var backgroundMappings = new Dictionary<string, int>
            {
                { "BACKGROUND", 0 },
                { "BACKGROUND2", 1 },
                { "BACKGROUND3", 2 },
                { "BACKGROUND4", 3 },
                { "BACKGROUNDM", 4 }
            };

            if (backgroundMappings.TryGetValue(configParam.Relation, out int stageIndex) &&
                Global.state.EdittingStage == stageIndex)
            {
                Global.state.Background = color;
                Global.MainWnd.UpdateLayer();
            }
        }

        private void ConfView_PreviewAudio(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex != 0)
                return;

            if (!IsAudioPreviewRow(e.RowIndex))
                return;

            int num = OrigIdx[e.RowIndex];
            if (now_playing_item != num)
            {
                PlayAudio(e.RowIndex);
            }
            else
            {
                StopAudio();
            }
        }

        private bool IsAudioPreviewRow(int rowIndex)
        {
            if (rowIndex >= OrigIdx.Count || rowIndex < 0)
                return false;

            int num = OrigIdx[rowIndex];
            ConfigParam configParam = Global.cpd.project.Config.Configurations[num];
            return configParam.Type == ConfigParam.Types.f_a;
        }

        private bool isPlaying = false;

#if !MICROSOFT_STORE
        private void MediaPlayer_PlayStateChange(int NewState)
        {
            if (NewState == (int)WMPPlayState.wmppsStopped ||
                NewState == (int)WMPPlayState.wmppsMediaEnded)
            {
                isPlaying = false;
                now_playing_item = -1;

                // コントロールスレッドで実行する必要がある
                if (InvokeRequired)
                {
                    Invoke(new Action(() => menuStopAudio.Enabled = false));
                }
                else
                {
                    menuStopAudio.Enabled = false;
                }
            }
            else if (NewState == (int)WMPPlayState.wmppsPlaying)
            {
                isPlaying = true;
                if (InvokeRequired)
                {
                    Invoke(new Action(() => menuStopAudio.Enabled = true));
                }
                else
                {
                    menuStopAudio.Enabled = true;
                }
            }
        }
#endif

        private void PlayAudio(int rowIndex)
        {
#if !MICROSOFT_STORE
            if (!IsAudioPreviewRow(rowIndex))
                return;

            int num = OrigIdx[rowIndex];
            ConfigParam configParam = Global.cpd.project.Config.Configurations[num];

            if (now_playing_item != num)
            {
                now_playing_item = num;
                mediaPlayer.URL = Path.Combine(Global.cpd.where, configParam.Value);
            }
            else
            {
                mediaPlayer.controls.stop();
            }
            mediaPlayer.controls.play();
#endif
        }

        private void StopAudio()
        {
#if !MICROSOFT_STORE
            if (now_playing_item != -1)
            {
                now_playing_item = -1;
                mediaPlayer.controls.stop();
            }
#endif
        }

        private void MenuPlayAudio_Click(object sender, EventArgs e)
        {
#if !MICROSOFT_STORE
            PlayAudio(rightClickedRowIndex);
#endif
        }

        private void MenuStopAudio_Click(object sender, EventArgs e)
        {
#if !MICROSOFT_STORE
            StopAudio();
#endif
        }

        private static void PreviewAudio_error(object pMediaObject)
        {
#if !MICROSOFT_STORE
            MessageBox.Show(ControlsText.Get("FileReadFailedMessage"), ControlsText.Get("ErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
#endif
        }

        protected virtual void ConfView_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                var hitTest = ConfView.HitTest(e.X, e.Y);
                if (hitTest.Type == DataGridViewHitTestType.Cell &&
                    hitTest.RowIndex >= 0 &&
                    IsAudioPreviewRow(hitTest.RowIndex))
                {
                    rightClickedRowIndex = hitTest.RowIndex;

                    // メニューアイテムの有効/無効を設定
                    int configIndex = OrigIdx[hitTest.RowIndex];
                    ConfigParam configParam = Global.cpd.project.Config.Configurations[configIndex];
                    string audioPath = Path.Combine(Global.cpd.where, configParam.Value);

                    menuPlayAudio.Enabled = File.Exists(audioPath);
                    menuStopAudio.Enabled = isPlaying;

                    audioContextMenu.Show(ConfView, e.Location);
                }
            }
        }

        protected virtual void ConfView_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            if (e.Control is DataGridViewTextBoxEditingControl dataGridViewTextBoxEditingControl)
            {
                dataGridViewTextBoxEditingControl.PreviewKeyDown += ct_PreviewKeyDown;
                dataGridViewTextBoxEditingControl.ScrollBars = ScrollBars.Both;
            }
        }

        private void ct_PreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            Keys keyCode = e.KeyCode;
            if (keyCode != Keys.Return)
            {
                return;
            }
            e.IsInputKey = true;
        }

        protected virtual void ConfView_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (!IsSynchronizingListSelection && ConfView.CurrentCellAddress.X == 1 && ConfView.IsCurrentCellDirty)
            {
                ConfView.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        protected virtual void ConfView_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (!IsValidCellEventArgs(e))
            {
                return;
            }

            int configIndex = OrigIdx[e.RowIndex];
            ConfigParam configParam = Global.cpd.project.Config.Configurations[configIndex];

            if (ProcessConfigValueChange(configParam, configIndex, e))
            {
                HandlePostValueChangeActions(configParam, configIndex);
                Global.state.EditFlag = true;
            }
        }

        private bool ProcessConfigValueChange(ConfigParam configParam, int configIndex, DataGridViewCellEventArgs e)
        {
            return configParam.Type switch
            {
                ConfigParam.Types.b or ConfigParam.Types.b2 or ConfigParam.Types.b0 => ProcessBooleanValue(configParam, configIndex, e),
                ConfigParam.Types.s => ProcessStringValue(configParam, configIndex, e),
                ConfigParam.Types.i => ProcessIntegerValue(configParam, configIndex, e),
                ConfigParam.Types.t => ProcessTextValue(configParam, configIndex, e),
                ConfigParam.Types.f or ConfigParam.Types.f_i or ConfigParam.Types.f_a => false,
                ConfigParam.Types.l => ProcessListValue(configParam, configIndex, e),
                ConfigParam.Types.l_a => ProcessAthleticListValue(configParam, configIndex, e),
                _ => false
            };
        }

        private bool ProcessBooleanValue(ConfigParam configParam, int configIndex, DataGridViewCellEventArgs e)
        {
            string newValue = ConfView[e.ColumnIndex, e.RowIndex].Value?.ToString() ?? "";
            if (configParam.Value == newValue)
            {
                return false;
            }

            Global.cpd.project.Config.Configurations[configIndex].Value = newValue;
            return true;
        }

        private bool ProcessStringValue(ConfigParam configParam, int configIndex, DataGridViewCellEventArgs e)
        {
            if (ConfView[e.ColumnIndex, e.RowIndex].Value == null)
            {
                ConfView[e.ColumnIndex, e.RowIndex].Value = "";
            }

            string newValue = ConfView[e.ColumnIndex, e.RowIndex].Value.ToString();
            if (configParam.Value == newValue)
            {
                return false;
            }

            Global.cpd.project.Config.Configurations[configIndex].Value = newValue;
            return true;
        }

        private bool ProcessIntegerValue(ConfigParam configParam, int configIndex, DataGridViewCellEventArgs e)
        {
            if (ConfView[e.ColumnIndex, e.RowIndex].Value == null)
            {
                ConfView[e.ColumnIndex, e.RowIndex].Value = "0";
            }

            string valueString = ConfView[e.ColumnIndex, e.RowIndex].Value.ToString();
            if (!int.TryParse(valueString, out int parsedValue))
            {
                MessageBox.Show(ControlsText.Get("InvalidConfigValueMessage"), ControlsText.Get("InvalidConfigValueTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                if (configParam.Value == valueString)
                {
                    return false;
                }
                ConfView[e.ColumnIndex, e.RowIndex].Value = configParam.Value;
                return false;
            }

            Global.cpd.project.Config.Configurations[configIndex].Value = parsedValue.ToString();
            return true;
        }

        private bool ProcessTextValue(ConfigParam configParam, int configIndex, DataGridViewCellEventArgs e)
        {
            if (ConfView[e.ColumnIndex, e.RowIndex].Value == null)
            {
                ConfView[e.ColumnIndex, e.RowIndex].Value = "";
            }

            string text = ConfView[e.ColumnIndex, e.RowIndex].Value.ToString();
            string[] lines = text.Split([Environment.NewLine], StringSplitOptions.None);

            if (configParam.Rows > 0)
            {
                lines = ProcessTextRows(lines, configParam.Rows);
            }

            string processedText = string.Join(Environment.NewLine, lines);
            if (configParam.Value == processedText)
            {
                return false;
            }

            Global.cpd.project.Config.Configurations[configIndex].Value = processedText;
            ConfView[e.ColumnIndex, e.RowIndex].Value = processedText;
            return true;
        }

        private static string[] ProcessTextRows(string[] lines, int maxRows)
        {
            List<string> lineList = [.. lines];

            if (lineList.Count > maxRows)
            {
                MessageBox.Show(ControlsText.Format("TooManyRowsMessage", Environment.NewLine),
                              ControlsText.Get("TooManyRowsTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                lineList.RemoveRange(maxRows, lineList.Count - maxRows);
            }
            else if (lineList.Count < maxRows)
            {
                while (lineList.Count < maxRows)
                {
                    lineList.Add("0");
                }
            }

            return [.. lineList];
        }

        private bool ProcessListValue(ConfigParam configParam, int configIndex, DataGridViewCellEventArgs e)
        {
            var comboCell = (DataGridViewComboBoxCell)ConfView[e.ColumnIndex, e.RowIndex];
            if (comboCell.Value is not int selectedIndex || selectedIndex < 0 || selectedIndex >= comboCell.Items.Count)
                throw new InvalidOperationException("The selected configuration item is invalid.");

            string newValue = (selectedIndex + 1).ToString();

            if (configParam.Value == newValue)
            {
                return false;
            }

            Global.cpd.project.Config.Configurations[configIndex].Value = newValue;

            if (configParam.Name == "mcs_screen_size")
            {
                HandleScreenSizeChange(newValue);
            }

            return true;
        }

        private void HandleScreenSizeChange(string newValue)
        {
            if (newValue == "1")
            {
                ApplyScreenSize640x480();
            }
            else if (newValue == "2")
            {
                ApplyScreenSize512x320();
            }

            UpdateEditingReferences();
            NotifyScreenSizeChange();
        }

        private void ApplyScreenSize640x480()
        {
            Global.cpd.project.Config.Configurations[width_index].Value = "640";
            Global.cpd.project.Config.Configurations[height_index].Value = "480";

            int tmp_y = Global.cpd.runtime.Definitions.MapSize.y;
            Global.cpd.runtime.Definitions.MapSize.x = 19;
            Global.cpd.runtime.Definitions.MapSize.y = 14;

            ResizeMapData(tmp_y);
            Global.state.MinimumStageSize = new Size(20, 15);

            ResizeAllStageData();
        }

        private static void ResizeMapData(int originalHeight)
        {
            Global.cpd.project.MapData.Resize(Global.cpd.runtime.Definitions.MapSize.y);
            for (int i = 0; i < Global.cpd.runtime.Definitions.MapSize.y; i++)
            {
                int paddingNeeded = i < originalHeight
                    ? Global.cpd.runtime.Definitions.MapSize.x - Global.cpd.project.MapData[i].Length
                    : Global.cpd.runtime.Definitions.MapSize.x;

                for (int j = 0; j < paddingNeeded; j++)
                {
                    Global.cpd.project.MapData[i] += ".";
                }
            }
        }

        private static void ResizeAllStageData()
        {
            string nullcode = Global.cpd.Mapchip[0].code;

            ResizeStageData(Global.cpd.project.StageData, ref Global.cpd.project.Runtime.Definitions.StageSize, nullcode);
            ResizeStageData(Global.cpd.project.StageData2, ref Global.cpd.project.Runtime.Definitions.StageSize2, nullcode);
            ResizeStageData(Global.cpd.project.StageData3, ref Global.cpd.project.Runtime.Definitions.StageSize3, nullcode);
            ResizeStageData(Global.cpd.project.StageData4, ref Global.cpd.project.Runtime.Definitions.StageSize4, nullcode);

            if (Global.cpd.project.Runtime.Definitions.LayerSize.bytesize != 0)
            {
                ProcessAllLayerData();
            }
        }

        private static void ResizeStageData(LayerObject data, ref Runtime.DefinedData.StageSizeData sizeData, string nullcode)
        {
            ResizeDataHeight(sizeData, Global.state.MinimumStageSize.Height, data, nullcode);
            ResizeDataWidth(sizeData.x, Global.state.MinimumStageSize.Width, data, nullcode);
            UpdateStageSizeData(ref sizeData);
        }

        private static void ResizeDataHeight(Runtime.DefinedData.StageSizeData beforeSize, int height, LayerObject data, string nullcode)
        {
            if (beforeSize.y < height)
            {
                data.Resize(height);
                var array = new string[beforeSize.x];
                for (int j = 0; j < array.Length; j++)
                {
                    array[j] = nullcode;
                }
                var s = string.Join(",", array);
                for (int i = beforeSize.y; i < data.Length; i++)
                {
                    data[i] = s;
                }
            }
        }

        private static void ResizeDataWidth(int before, int width, LayerObject data, string nullcode)
        {
            if (before < width)
            {
                for (int i = 0; i < data.Length; i++)
                {
                    var array = data[i].Split(',');
                    Array.Resize(ref array, width);
                    for (int j = before; j < array.Length; j++)
                    {
                        array[j] = nullcode;
                    }
                    data[i] = string.Join(",", array);
                }
            }
        }

        private static void UpdateStageSizeData(ref Runtime.DefinedData.StageSizeData size)
        {
            if (size.x < Global.state.MinimumStageSize.Width) size.x = Global.state.MinimumStageSize.Width;
            if (size.y < Global.state.MinimumStageSize.Height) size.y = Global.state.MinimumStageSize.Height;
            size.bytesize = Global.cpd.project.Runtime.Definitions.StageSize.bytesize;
        }

        private static void ProcessAllLayerData()
        {
            ProcessLayerDataCollection(Global.cpd.project.LayerData, ref Global.cpd.project.Runtime.Definitions.LayerSize);
            ProcessLayerDataCollection(Global.cpd.project.LayerData2, ref Global.cpd.project.Runtime.Definitions.LayerSize2);
            ProcessLayerDataCollection(Global.cpd.project.LayerData3, ref Global.cpd.project.Runtime.Definitions.LayerSize3);
            ProcessLayerDataCollection(Global.cpd.project.LayerData4, ref Global.cpd.project.Runtime.Definitions.LayerSize4);
        }

        private static void ProcessLayerDataCollection(List<LayerObject> layerData, ref Runtime.DefinedData.LayerSizeData sizeData)
        {
            string nullcode = Global.cpd.Layerchip[0].code;
            for (int i = 0; i < layerData.Count; i++)
            {
                ResizeDataHeight(sizeData, Global.state.MinimumStageSize.Height, layerData[i], nullcode);
                ResizeDataWidth(sizeData.x, Global.state.MinimumStageSize.Width, layerData[i], nullcode);
            }

            if (sizeData.x < Global.state.MinimumStageSize.Width) sizeData.x = Global.state.MinimumStageSize.Width;
            if (sizeData.y < Global.state.MinimumStageSize.Height) sizeData.y = Global.state.MinimumStageSize.Height;
            sizeData.bytesize = Global.cpd.project.Runtime.Definitions.LayerSize.bytesize;
        }

        private void ApplyScreenSize512x320()
        {
            Global.cpd.project.Config.Configurations[width_index].Value = "512";
            Global.cpd.project.Config.Configurations[height_index].Value = "320";
            Global.cpd.runtime.Definitions.MapSize.x = 15;
            Global.cpd.runtime.Definitions.MapSize.y = 9;

            Global.cpd.project.MapData.Resize(Global.cpd.runtime.Definitions.MapSize.y);
            for (int i = 0; i < Global.cpd.runtime.Definitions.MapSize.y; i++)
            {
                Global.cpd.project.MapData[i] = Global.cpd.project.MapData[i][..Global.cpd.runtime.Definitions.MapSize.x];
            }
            Global.state.MinimumStageSize = new Size(16, 10);
        }

        private static void UpdateEditingReferences()
        {
            switch (Global.state.EdittingStage)
            {
                case 0:
                    if (Global.state.EditingForeground)
                    {
                        Global.cpd.EditingMap = Global.cpd.project.StageData;
                    }
                    else
                    {
                        Global.cpd.EditingLayer = Global.cpd.project.LayerData[Global.state.EdittingLayerIndex];
                    }
                    break;
                case 1:
                    if (Global.state.EditingForeground)
                    {
                        Global.cpd.EditingMap = Global.cpd.project.StageData2;
                    }
                    else
                    {
                        Global.cpd.EditingLayer = Global.cpd.project.LayerData2[Global.state.EdittingLayerIndex];
                    }
                    break;
                case 2:
                    if (Global.state.EditingForeground)
                    {
                        Global.cpd.EditingMap = Global.cpd.project.StageData3;
                    }
                    else
                    {
                        Global.cpd.EditingLayer = Global.cpd.project.LayerData3[Global.state.EdittingLayerIndex];
                    }
                    break;
                case 3:
                    if (Global.state.EditingForeground)
                    {
                        Global.cpd.EditingMap = Global.cpd.project.StageData4;
                    }
                    else
                    {
                        Global.cpd.EditingLayer = Global.cpd.project.LayerData4[Global.state.EdittingLayerIndex];
                    }
                    break;
                case 4:
                    Global.cpd.EditingMap = Global.cpd.project.MapData;
                    break;
            }
        }

        private static void NotifyScreenSizeChange()
        {
            Global.state.StageSizeChanged = true;
            Global.MainWnd.MainDesigner.ForceBufferResize();
            Global.MainWnd.UpdateLayer();
            Global.MainWnd.UpdateScrollbar();
        }

        private bool ProcessAthleticListValue(ConfigParam configParam, int configIndex, DataGridViewCellEventArgs e)
        {
            var comboCell = (DataGridViewComboBoxCell)ConfView[e.ColumnIndex, e.RowIndex];
            if (comboCell.Value is not int selectedIndex || selectedIndex < 0 || selectedIndex >= comboCell.Items.Count)
                throw new InvalidOperationException("The selected configuration item is invalid.");

            int configParamNum = selectedIndex + 1;
            int maxAthleticNumber = Global.cpd.runtime.Definitions.MaxAthleticNumber;

            string newValue = configParamNum <= maxAthleticNumber
                ? configParamNum.ToString()
                : (configParamNum - 1 - maxAthleticNumber + 1001).ToString();

            bool isCurrentValue = configParamNum <= maxAthleticNumber
                ? configParam.Value == configParamNum.ToString()
                : configParam.Value == (configParamNum - 1 - maxAthleticNumber + 1001).ToString();

            if (isCurrentValue)
            {
                return false;
            }

            Global.cpd.project.Config.Configurations[configIndex].Value = newValue;
            return true;
        }

        private static void HandlePostValueChangeActions(ConfigParam configParam, int configIndex)
        {
            if (!string.IsNullOrEmpty(configParam.ChipRelation))
            {
                Global.state.ChipRegister[configParam.ChipRelation] = Global.cpd.project.Config.Configurations[configIndex].Value;
                Global.MainWnd.RefreshAll();
            }
        }

        protected virtual void ConfView_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == 1)
            {
                ConfView.BeginEdit(true);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        protected virtual void InitializeComponent()
        {
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ConfigSelector = new ComboBox();
            ConfView = new DataGridView();
            CNames = new DataGridViewTextBoxColumn();
            CValues = new DataGridViewTextBoxColumn();
            ((ISupportInitialize)ConfView).BeginInit();
            SuspendLayout();

            ConfigSelector.Dock = DockStyle.Top;
            ConfigSelector.DropDownStyle = ComboBoxStyle.DropDownList;
            ConfigSelector.FlatStyle = FlatStyle.System;
            ConfigSelector.FormattingEnabled = true;
            ConfigSelector.Location = new Point(0, 0);
            ConfigSelector.Name = "ConfigSelector";
            ConfigSelector.Size = LogicalToDeviceUnits(new Size(298, 20));
            ConfigSelector.TabIndex = 3;
            ConfigSelector.Resize += ConfigSelector_Resize;
            ConfigSelector.SelectedIndexChanged += ConfigSelector_SelectedIndexChanged;

            //先頭行
            ConfView.AllowUserToAddRows = false;
            ConfView.AllowUserToDeleteRows = false;
            ConfView.AllowUserToResizeRows = false;
            ConfView.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            ConfView.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells;
            ConfView.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            ConfView.Columns.AddRange(
            [
                CNames,
                CValues
            ]);
            ConfView.Dock = DockStyle.Fill;
            ConfView.EditMode = DataGridViewEditMode.EditOnEnter;
            ConfView.Location = new Point(0, LogicalToDeviceUnits(20));
            ConfView.MultiSelect = false;
            ConfView.Name = "ConfView";
            ConfView.RowHeadersVisible = false;
            ConfView.RowTemplate.Height = 21;
            ConfView.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            ConfView.Size = LogicalToDeviceUnits(new Size(298, 338));
            ConfView.TabIndex = 4;
            ConfView.CellValueChanged += ConfView_CellValueChanged;
            ConfView.CellClick += ConfView_CellClick;
            ConfView.EditingControlShowing += ConfView_EditingControlShowing;
            ConfView.CurrentCellDirtyStateChanged += ConfView_CurrentCellDirtyStateChanged;
            ConfView.CellContentClick += ConfView_CellContentClick;
            ConfView.CellDoubleClick += ConfView_PreviewAudio;
            ConfView.MouseDown += ConfView_MouseDown;

            CNames.HeaderText = ControlsText.Get("ConfigItemNameHeader");
            CNames.Name = "CNames";
            CNames.ReadOnly = true;
            CNames.SortMode = DataGridViewColumnSortMode.NotSortable;
            CValues.FillWeight = 50f;
            CValues.HeaderText = ControlsText.Get("ConfigValueHeader");
            CValues.Name = "CValues";
            CValues.SortMode = DataGridViewColumnSortMode.NotSortable;
            // AutoScaleDimensions = new SizeF(6f, 12f);
            // AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(ConfView);
            Controls.Add(ConfigSelector);
            Name = "ConfigList";
            Size = LogicalToDeviceUnits(new Size(298, 358));
            ((ISupportInitialize)ConfView).EndInit();
            ResumeLayout(false);

            // メディアプレーヤークラスのインスタンスを作成する
#if !MICROSOFT_STORE
            mediaPlayer = new WindowsMediaPlayer();
            mediaPlayer.MediaError += PreviewAudio_error;
            mediaPlayer.PlayStateChange += MediaPlayer_PlayStateChange;
#endif

            audioContextMenu = new ContextMenuStrip();
            menuPlayAudio = new ToolStripMenuItem
            {
                Name = "menuPlayAudio",
                Text = ControlsText.Get("AudioPlay"),
                Size = LogicalToDeviceUnits(new Size(179, 22)),
                Image = new IconImageView(DeviceDpi, Resources.control_play_blue).View()
            };
            menuStopAudio = new ToolStripMenuItem
            {
                Name = "menuStopAudio",
                Text = ControlsText.Get("AudioStop"),
                Size = LogicalToDeviceUnits(new Size(179, 22)),
                Image = new IconImageView(DeviceDpi, Resources.control_stop_blue).View()
            };

            audioContextMenu.Items.AddRange([menuPlayAudio, menuStopAudio]);
            audioContextMenu.Size = LogicalToDeviceUnits(new Size(180, 48));

            menuPlayAudio.Click += MenuPlayAudio_Click;
            menuStopAudio.Click += MenuStopAudio_Click;
        }

        protected readonly List<int> OrigIdx = [];

        private readonly IContainer components;

        public ComboBox ConfigSelector;

        public DataGridView ConfView;

        protected DataGridViewTextBoxColumn CNames;

        protected DataGridViewTextBoxColumn CValues;

        private int width_index, height_index;

#if !MICROSOFT_STORE
        private WindowsMediaPlayer mediaPlayer;
#endif

        private int now_playing_item = -1;

        [GeneratedRegex("^(filename_haikei|filename_second_haikei|filename_chizu)")]
        private static partial Regex reg_file_prepare();

        private ContextMenuStrip audioContextMenu;
        private ToolStripMenuItem menuPlayAudio;
        private ToolStripMenuItem menuStopAudio;
        private int rightClickedRowIndex = -1;
    }
}
