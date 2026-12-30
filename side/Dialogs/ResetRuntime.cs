using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MasaoPlus.Dialogs
{
    public partial class ResetRuntime : Form
    {
        public ResetRuntime()
        {
            InitializeComponent();
        }

        private void ResetRuntime_Shown(object sender, EventArgs e)
        {
            try
            {
                Application.DoEvents();
                Enabled = false;
                ChipMethod.SelectedIndex = 0;
                StateLabel.Text = DialogText.Get("Loading");
                StateLabel.Refresh();
                string runtimeDirectory = Global.definition.GetRuntimeDirectoryPath();
                if (!Directory.Exists(runtimeDirectory))
                {
                    MessageBox.Show(DialogText.Get("RuntimeFolderMissing", Environment.NewLine), DialogText.Get("RuntimeDefinitionErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
                else
                {
                    string[] files = Directory.GetFiles(runtimeDirectory, "*.xml", SearchOption.TopDirectoryOnly);
                    foreach (string text in files)
                    {
                        try
                        {
                            string text2 = Path.Combine(Path.GetDirectoryName(text), Path.GetFileNameWithoutExtension(text));
                            if (Directory.Exists(text2))
                            {
                                Runtime runtime = Runtime.ParseXML(text);
                                string[] array2 = Runtime.CheckFiles(text2, runtime);
                                if (array2.Length == 0)
                                {
                                    runtimes.Add(text);
                                    runtimedatas.Add(runtime);
                                    RuntimeView.Items.Add(new ListViewItem(
                                    [
                                        runtime.Definitions.DisplayName,
                                        runtime.Definitions.Author,
                                        (runtime.Definitions.LayerSize.bytesize != 0) ? "○" : "×"
                                    ]));
                                }
                                else
                                {
                                    MessageBox.Show(DialogText.Get("RequiredFilesMissing", Environment.NewLine, Path.GetFileName(text), string.Join(",", array2)), DialogText.Get("RuntimeDefinitionErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                                }
                            }
                            else
                            {
                                MessageBox.Show(DialogText.Get("RuntimeFolderForFileMissing", Path.GetFileName(text)), DialogText.Get("RuntimeDefinitionErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(DialogText.Get("RuntimeLoadFailed", Path.GetFileName(text), Environment.NewLine, ex.Message), DialogText.Get("RuntimeDefinitionErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                        }
                    }
                    if (RuntimeView.Items.Count == 0)
                    {
                        MessageBox.Show(DialogText.Get("NoAvailableRuntime"), DialogText.Get("RuntimeLoadErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                        DialogResult = DialogResult.Cancel;
                        Close();
                    }
                }
            }
            finally
            {
                StateLabel.Text = "";
                StateLabel.Refresh();
                Enabled = true;
            }
        }

        private void Accept_Click(object sender, EventArgs e)
        {
            Enabled = false;
            try
            {
                if (RuntimeView.SelectedIndices.Count == 0)
                {
                    MessageBox.Show(DialogText.Get("RuntimeNotSelected"), DialogText.Get("SelectionErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                }
                else
                {
                    Runtime runtime = runtimedatas[RuntimeView.SelectedIndices[0]];
                    string nRPath = runtimes[RuntimeView.SelectedIndices[0]];
                    bool isLayerMigration = !CurrentProjectData.UseLayer && runtime.Definitions.LayerSize.bytesize != 0;
                    if (isLayerMigration)
                    {
                        MessageBox.Show(DialogText.Get("LayerMigrationInfo", Environment.NewLine), DialogText.Get("LayerMigrationTitle"), MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
                        using OpenFileDialog openFileDialog = new();
                        openFileDialog.DefaultExt = "*.gif";
                        openFileDialog.Filter = DialogText.Get("LayerImageFilter");
                        openFileDialog.InitialDirectory = Global.cpd.where;
                        if (openFileDialog.ShowDialog() != DialogResult.OK)
                        {
                            return;
                        }
                        Global.cpd.project.Config.LayerImage = Path.GetFileName(openFileDialog.FileName);
                    }
                    if (MessageBox.Show(DialogText.Get("MigrationStartPrompt", Environment.NewLine), DialogText.Get("OperationConfirmTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Exclamation) != DialogResult.Cancel)
                    {
                        StateLabel.Text = DialogText.Get("MigratingProject");
                        StateLabel.Refresh();
                        MoveProject(nRPath, runtime, isLayerMigration);
                    }
                }
            }
            finally
            {
                StateLabel.Text = "";
                Enabled = true;
            }
        }

        private void ChipDefinitionValidation_CheckedChanged(object sender, EventArgs e)
        {
            ChipMethod.Enabled = ChipDefinitionValidation.Checked;
        }

        private void NoTouch_CheckedChanged(object sender, EventArgs e)
        {
            if (NoTouch.Checked && MessageBox.Show(DialogText.Get("DataMigrationWarning", Environment.NewLine), DialogText.Get("WarningTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Exclamation) == DialogResult.Cancel)
            {
                NoTouch.Checked = false;
            }
            ChipDefinitionValidation.Enabled = !NoTouch.Checked;
            ChipMethod.Enabled = !NoTouch.Checked;
        }

        private void MoveProject(string nRPath, Runtime nR, bool isLayerMigration)
        {
            Project project = new();
            ChipDataClass chipDataClass;
            try
            {
                project.Config = ConfigurationOwner.LoadXML(Path.Combine(Path.Combine(Path.GetDirectoryName(nRPath), Path.GetFileNameWithoutExtension(nRPath)), nR.Definitions.Configurations));
                project.Runtime = nR;
                chipDataClass = ChipDataClass.ParseXML(Path.Combine(Path.Combine(Path.GetDirectoryName(nRPath), Path.GetFileNameWithoutExtension(nRPath)), nR.Definitions.ChipDefinition));
            }
            catch
            {
                MessageBox.Show(DialogText.Get("MigrationFailed", Environment.NewLine), DialogText.Get("MigrationFailedTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Hand);
                return;
            }
            StateLabel.Text = DialogText.Get("MigratingSettings");
            StateLabel.Refresh();
            int num = 0;
            int num2 = 0;
            foreach (ConfigParam configParam in project.Config.Configurations)
            {
                StateLabel.Text = DialogText.Get("MigratingSettingsProgress", num2, project.Config.Configurations.Length);
                StateLabel.Refresh();
                bool flag = false;
                foreach (ConfigParam configParam2 in Global.cpd.project.Config.Configurations)
                {
                    if (configParam.Name == configParam2.Name && configParam.Typestr == configParam2.Typestr)
                    {
                        project.Config.Configurations[num].Value = configParam2.Value;
                        flag = true;
                        break;
                    }
                }
                if (!flag)
                {
                    num2++;
                }
                num++;
            }
            CopyRuntimeSizes(project, Global.cpd.project, isLayerMigration);
            project.Use3rdMapData = Global.cpd.project.Use3rdMapData;
            project.CustomPartsDefinition = Global.cpd.project?.CustomPartsDefinition;
            if (CurrentProjectData.UseLayer || isLayerMigration)
            {
                for (int i = 0; i < chipDataClass.Layerchip.Length; i++)
                {
                    chipDataClass.Layerchip[i].code = ChipDataClass.CharToCode(chipDataClass.Layerchip[i].character);
                }
            }
            for (int i = 0; i < chipDataClass.Mapchip.Length; i++)
            {
                chipDataClass.Mapchip[i].code = ChipDataClass.CharToCode(chipDataClass.Mapchip[i].character);
            }
            if (NoTouch.Checked) // 手を加えない（全部そのままコピー）
            {
                StateLabel.Text = DialogText.Get("CopyingStages");
                StateLabel.Refresh();
                project.StageData = (LayerObject)Global.cpd.project.StageData.Clone();
                project.StageData2 = (LayerObject)Global.cpd.project.StageData2.Clone();
                project.StageData3 = (LayerObject)Global.cpd.project.StageData3.Clone();
                project.StageData4 = (LayerObject)Global.cpd.project.StageData4.Clone();
                CopyLayers(project, Global.cpd.project);
                project.MapData = (LayerObject)Global.cpd.project.MapData.Clone();
            }
            else
            {
                ChipsData NullChip = chipDataClass.Mapchip[0];
                if (project.CustomPartsDefinition == null)
                {
                    project.StageData = StageDataCopy(project, Global.cpd.project.StageData, [.. chipDataClass.Mapchip, .. chipDataClass?.VarietyChip], NullChip, project.Runtime.Definitions.StageSize);
                    project.StageData2 = StageDataCopy(project, Global.cpd.project.StageData2, [.. chipDataClass.Mapchip, .. chipDataClass?.VarietyChip], NullChip, project.Runtime.Definitions.StageSize2);
                    project.StageData3 = StageDataCopy(project, Global.cpd.project.StageData3, [.. chipDataClass.Mapchip, .. chipDataClass?.VarietyChip], NullChip, project.Runtime.Definitions.StageSize3);
                    project.StageData4 = StageDataCopy(project, Global.cpd.project.StageData4, [.. chipDataClass.Mapchip, .. chipDataClass?.VarietyChip], NullChip, project.Runtime.Definitions.StageSize4);
                }
                else
                {
                    project.StageData = StageDataCopy(project, Global.cpd.project.StageData, [.. chipDataClass.Mapchip, .. chipDataClass?.VarietyChip, .. project.CustomPartsDefinition], NullChip, project.Runtime.Definitions.StageSize);
                    project.StageData2 = StageDataCopy(project, Global.cpd.project.StageData2, [.. chipDataClass.Mapchip, .. chipDataClass?.VarietyChip, .. project.CustomPartsDefinition], NullChip, project.Runtime.Definitions.StageSize2);
                    project.StageData3 = StageDataCopy(project, Global.cpd.project.StageData3, [.. chipDataClass.Mapchip, .. chipDataClass?.VarietyChip, .. project.CustomPartsDefinition], NullChip, project.Runtime.Definitions.StageSize3);
                    project.StageData4 = StageDataCopy(project, Global.cpd.project.StageData4, [.. chipDataClass.Mapchip, .. chipDataClass?.VarietyChip, .. project.CustomPartsDefinition], NullChip, project.Runtime.Definitions.StageSize4);
                }

                if (project.Runtime.Definitions.LayerSize.bytesize != 0) // レイヤーあり
                {
                    NullChip = chipDataClass.Layerchip[0];
                    if (isLayerMigration)
                    {
                        // レイヤー移行時：配列を新規作成してヌル文字で埋める
                        project.LayerData = [[.. new string[project.Runtime.Definitions.LayerSize.y]]];
                        project.LayerData2 = [[.. new string[project.Runtime.Definitions.LayerSize2.y]]];
                        project.LayerData3 = [[.. new string[project.Runtime.Definitions.LayerSize3.y]]];
                        project.LayerData4 = [[.. new string[project.Runtime.Definitions.LayerSize4.y]]];

                        string character = NullChip.character;

                        Project.SetLayerData(project.LayerData, project.Runtime.Definitions.LayerSize.x, character);
                        Project.SetLayerData(project.LayerData2, project.Runtime.Definitions.LayerSize2.x, character);
                        Project.SetLayerData(project.LayerData3, project.Runtime.Definitions.LayerSize3.x, character);
                        Project.SetLayerData(project.LayerData4, project.Runtime.Definitions.LayerSize4.x, character);
                    }
                    else
                    {
                        // 通常の移行時：既存データをコピー
                        foreach (var layer in Global.cpd.project.LayerData)
                        {
                            project.LayerData.Add(LayerDataCopy(project, layer, chipDataClass.Layerchip, NullChip, project.Runtime.Definitions.LayerSize));
                        }
                        foreach (var layer in Global.cpd.project.LayerData2)
                        {
                            project.LayerData2.Add(LayerDataCopy(project, layer, chipDataClass.Layerchip, NullChip, project.Runtime.Definitions.LayerSize2));
                        }
                        foreach (var layer in Global.cpd.project.LayerData3)
                        {
                            project.LayerData3.Add(LayerDataCopy(project, layer, chipDataClass.Layerchip, NullChip, project.Runtime.Definitions.LayerSize3));
                        }
                        foreach (var layer in Global.cpd.project.LayerData4)
                        {
                            project.LayerData4.Add(LayerDataCopy(project, layer, chipDataClass.Layerchip, NullChip, project.Runtime.Definitions.LayerSize4));
                        }
                    }
                }
                else
                {
                    CopyLayers(project, Global.cpd.project);
                }

                NullChip = chipDataClass.WorldChip[0];
                project.MapData = MapDataCopy(project, Global.cpd.project.MapData, chipDataClass.WorldChip, NullChip);
            }
            StateLabel.Text = DialogText.Get("MigratingOtherData");
            StateLabel.Refresh();
            project.Config.ConfigReady();
            project.Config.PatternImage = Global.cpd.project.Config.PatternImage;
            project.Config.EndingImage = Global.cpd.project.Config.EndingImage;
            project.Config.GameoverImage = Global.cpd.project.Config.GameoverImage;
            if (project.Runtime.Definitions.LayerSize.bytesize != 0)
            {
                project.Config.LayerImage = Global.cpd.project.Config.LayerImage;
            }
            project.Name = Global.cpd.project.Name;
            project.VirtualPad = Global.cpd.project.VirtualPad;
            project.Config.TitleImage = Global.cpd.project.Config.TitleImage;
            StateLabel.Text = DialogText.Get("CopyingRuntimeFiles");
            StateLabel.Refresh();
            foreach (string text2 in Directory.GetFiles(Path.Combine(Path.GetDirectoryName(nRPath), Path.GetFileNameWithoutExtension(nRPath)), "*", SearchOption.TopDirectoryOnly))
            {
                if (!(Path.GetFileName(text2) == nR.Definitions.Configurations))
                {
                    string text3 = Path.Combine(Global.cpd.where, Path.GetFileName(text2));
                    if (File.Exists(text3))
                    {
                        if (MessageBox.Show(DialogText.Get("OverwriteExistingPrompt", text3, Environment.NewLine), DialogText.Get("ProjectOverwriteWarningTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation) == DialogResult.No)
                        {
                            goto IL_B9B;
                        }
                    }
                    try
                    {
                        File.Copy(text2, text3, true);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(DialogText.Get("FileCopyFailed", Environment.NewLine, ex.Message), DialogText.Get("CopyFailedTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                    }
                }
            IL_B9B:;
            }
            StateLabel.Text = DialogText.Get("ApplyingData");
            StateLabel.Refresh();
            Global.cpd.project = project;
            Global.state.Background = Global.cpd.project.Config.Background;
            Global.cpd.runtime = Global.cpd.project.Runtime;
            if (CurrentProjectData.UseLayer)
            {
                Global.cpd.Layerchip = chipDataClass.Layerchip;
            }
            Global.cpd.Mapchip = chipDataClass.Mapchip;
            Global.cpd.Worldchip = chipDataClass.WorldChip;
            Global.cpd.VarietyChip = chipDataClass?.VarietyChip;
            Global.cpd.CustomPartsChip = Global.cpd.project.CustomPartsDefinition;
            if (Global.cpd.CustomPartsChip != null && Global.cpd.CustomPartsChip.Length > 0) Global.state.CurrentCustomPartsChip = Global.cpd.CustomPartsChip[0];
            Global.cpd.EditingMap = Global.cpd.project.StageData;
            if (CurrentProjectData.UseLayer)
            {
                Global.cpd.EditingLayer = Global.cpd.project.LayerData[0];
            }
            StateLabel.Text = DialogText.Get("RestartingEditor");
            StateLabel.Refresh();
            Global.MainWnd.MainDesigner.PrepareImages();
            Global.MainWnd.MainDesigner.CreateDrawItemReference();
            Global.MainWnd.MainDesigner.UpdateForegroundBuffer();
            if (CurrentProjectData.UseLayer)
            {
                if (isLayerMigration)
                {
                    Global.MainWnd.MainDesigner.BackLayerBmp = new List<Bitmap>(Global.cpd.LayerCount);
                    for (int i = 0; i < Global.cpd.LayerCount; i++)
                    {
                        Global.MainWnd.MainDesigner.BackLayerBmp.Add(null);
                    }
                }
                Global.MainWnd.MainDesigner.UpdateBackgroundBuffer();
            }
            Global.MainWnd.ChipItemReady();
            Global.MainWnd.MasaoConfigList.Prepare();
            Global.MainWnd.CustomPartsConfigList.Prepare();
            ProjectLoading.SetStageDataSources();
            if (CurrentProjectData.UseLayer)
            {
                ProjectLoading.SetLayerDataSources();
            }
            Global.MainWnd.LayerObjectConfigList.Prepare();
            if (isLayerMigration)
            {
                Global.MainWnd.LayerObjectConfigList.Reload();
            }
            Global.MainWnd.MEditStage1_Click(this, new EventArgs());
            Global.MainWnd.EditPatternChip_Click(this, new EventArgs());
            Global.state.EditingForeground = true;
            Global.state.EditFlag = true;
            DialogResult = DialogResult.OK;
            Close();
        }

        private static void CopyLayers(Project project, Project previous)
        {
            foreach (var layer in previous.LayerData) project.LayerData.Add((LayerObject)layer.Clone());
            foreach (var layer in previous.LayerData2) project.LayerData2.Add((LayerObject)layer.Clone());
            foreach (var layer in previous.LayerData3) project.LayerData3.Add((LayerObject)layer.Clone());
            foreach (var layer in previous.LayerData4) project.LayerData4.Add((LayerObject)layer.Clone());
        }

        private static void CopyRuntimeSizes(Project project, Project previous, bool isLayerMigration)
        {
            project.Runtime.Definitions.StageSize = previous.Runtime.Definitions.StageSize;
            project.Runtime.Definitions.StageSize2 = previous.Runtime.Definitions.StageSize2;
            project.Runtime.Definitions.StageSize3 = previous.Runtime.Definitions.StageSize3;
            project.Runtime.Definitions.StageSize4 = previous.Runtime.Definitions.StageSize4;
            if (isLayerMigration)
            {
                Project.SetStageSize(ref project.Runtime.Definitions.LayerSize2, project.Runtime.Definitions.LayerSize);
                Project.SetStageSize(ref project.Runtime.Definitions.LayerSize3, project.Runtime.Definitions.LayerSize);
                Project.SetStageSize(ref project.Runtime.Definitions.LayerSize4, project.Runtime.Definitions.LayerSize);
            }
            else if (project.Runtime.Definitions.LayerSize.bytesize != 0)
            {
                project.Runtime.Definitions.LayerSize = previous.Runtime.Definitions.LayerSize;
                project.Runtime.Definitions.LayerSize2 = previous.Runtime.Definitions.LayerSize2;
                project.Runtime.Definitions.LayerSize3 = previous.Runtime.Definitions.LayerSize3;
                project.Runtime.Definitions.LayerSize4 = previous.Runtime.Definitions.LayerSize4;
            }
            project.Runtime.Definitions.MapSize = previous.Runtime.Definitions.MapSize;
        }

        private LayerObject StageDataCopy(Project project, LayerObject StageData, ChipsData[] Mapchip, ChipsData nullchip, Runtime.DefinedData.StageSizeData size)
        {
            string nullcharacter;
            if (project.Use3rdMapData) nullcharacter = nullchip.code;
            else nullcharacter = nullchip.character;

            LayerObject result = [.. new string[size.y]];

            for (int k = 0; k < size.y; k++)
            {
                StateLabel.Text = DialogText.Get("MigratingStageProgress", k, size.y);
                StateLabel.Refresh();
                StringBuilder stringBuilder = new();
                string[] stagearray = new string[size.x];
                if (k < StageData.Length)
                {
                    int l;
                    for (l = 0; l < Global.cpd.runtime.Definitions.StageSize.x; l++)
                    {
                        if (l >= size.x)
                        {
                            break;
                        }
                        string text;
                        if (project.Use3rdMapData)
                        {
                            text = StageData.GetCell(k, l, true, 1);
                            stagearray[l] = nullcharacter;
                            switch (ChipMethod.SelectedIndex)
                            {
                                case 0: // 文字で合わせる
                                    foreach (ChipsData chipsData in Mapchip)
                                    {
                                        if (chipsData.code == text)
                                        {
                                            stagearray[l] = chipsData.code;
                                            break;
                                        }
                                    }
                                    break;
                                case 1: // マップチップ（パターン画像）の位置で合わせる
                                    {
                                        ChipsData chipsData2 = Global.MainWnd.MainDesigner.DrawItemCodeRef[text];
                                        foreach (ChipsData chipsData3 in Mapchip)
                                        {
                                            if (chipsData2.Chips[0].pattern == chipsData3.Chips[0].pattern)
                                            {
                                                stagearray[l] = chipsData3.code;
                                                break;
                                            }
                                        }
                                        break;
                                    }
                                case 2: // 定義リストの順番で合わせる
                                    {
                                        int num3 = 0;
                                        foreach (ChipsData chipsData4 in Global.cpd.Mapchip)
                                        {
                                            if (chipsData4.code == text)
                                            {
                                                break;
                                            }
                                            num3++;
                                        }
                                        if (num3 < Mapchip.Length)
                                        {
                                            stagearray[l] = Mapchip[num3].code;
                                        }
                                        else
                                        {
                                            stagearray[l] = nullcharacter;
                                        }
                                        break;
                                    }
                            }
                        }
                        else
                        {
                            text = StageData.GetCell(k, l, false, Global.cpd.runtime.Definitions.StageSize.bytesize);
                            int previousLength = stringBuilder.Length;
                            switch (ChipMethod.SelectedIndex)
                            {
                                case 0: // 文字で合わせる
                                    foreach (ChipsData chipsData in Mapchip)
                                    {
                                        if (chipsData.character == text)
                                        {
                                            stringBuilder.Append(chipsData.character);
                                            break;
                                        }
                                    }
                                    break;
                                case 1: // マップチップ（パターン画像）の位置で合わせる
                                    {
                                        ChipsData chipsData2 = Global.MainWnd.MainDesigner.DrawItemRef[text];
                                        foreach (ChipsData chipsData3 in Mapchip)
                                        {
                                            if (chipsData2.Chips[0].pattern == chipsData3.Chips[0].pattern)
                                            {
                                                stringBuilder.Append(chipsData3.character);
                                                break;
                                            }
                                        }
                                        break;
                                    }
                                case 2: // 定義リストの順番で合わせる
                                    {
                                        int num3 = 0;
                                        foreach (ChipsData chipsData4 in Global.cpd.Mapchip)
                                        {
                                            if (chipsData4.character == text)
                                            {
                                                break;
                                            }
                                            num3++;
                                        }
                                        if (num3 < Mapchip.Length)
                                        {
                                            stringBuilder.Append(Mapchip[num3].character);
                                        }
                                        else
                                        {
                                            stringBuilder.Append(nullcharacter);
                                        }
                                        break;
                                    }
                            }
                            if (stringBuilder.Length == previousLength) stringBuilder.Append(nullcharacter);
                        }
                    }
                    while (l < size.x)
                    {
                        if (project.Use3rdMapData) stagearray[l] = nullcharacter;
                        else stringBuilder.Append(nullcharacter);
                        l++;
                    }
                }
                else
                {
                    for (int num5 = 0; num5 < size.x; num5++)
                    {
                        if (project.Use3rdMapData) stagearray[num5] = nullcharacter;
                        else stringBuilder.Append(nullcharacter);
                    }
                }
                if (project.Use3rdMapData) result[k] = string.Join(",", stagearray);
                else result[k] = stringBuilder.ToString();
            }
            return result;
        }
        private LayerObject LayerDataCopy(Project project, LayerObject LayerData, ChipsData[] Layerchip, ChipsData nullchip, Runtime.DefinedData.StageSizeData size)
        {
            string nullcharacter;
            if (project.Use3rdMapData) nullcharacter = nullchip.code;
            else nullcharacter = nullchip.character;

            LayerObject result = [.. new string[size.y]];

            for (int num6 = 0; num6 < size.y; num6++)
            {
                StateLabel.Text = DialogText.Get("MigratingLayerProgress", num6, size.y);
                StateLabel.Refresh();
                StringBuilder stringBuilder = new();
                string[] stagearray = new string[size.x];
                if (CurrentProjectData.UseLayer)
                {
                    if (num6 < LayerData.Length)
                    {
                        int num7;
                        for (num7 = 0; num7 < size.x; num7++)
                        {
                            if (num7 >= size.x)
                            {
                                break;
                            }
                            string text;
                            if (project.Use3rdMapData)
                            {
                                text = LayerData.GetCell(num6, num7, true, 1);
                                stagearray[num7] = nullcharacter;
                                switch (ChipMethod.SelectedIndex)
                                {
                                    case 0: // 文字で合わせる
                                        foreach (ChipsData chipsData5 in Layerchip)
                                        {
                                            if (chipsData5.code == text)
                                            {
                                                stagearray[num7] = chipsData5.code;
                                                break;
                                            }
                                        }
                                        break;
                                    case 1: // マップチップ（レイヤー画像）の位置で合わせる
                                        {
                                            ChipsData chipsData6 = Global.MainWnd.MainDesigner.DrawLayerCodeRef[text];
                                            foreach (ChipsData chipsData7 in Layerchip)
                                            {
                                                if (chipsData6.Chips[0].pattern == chipsData7.Chips[0].pattern)
                                                {
                                                    stagearray[num7] = chipsData7.code;
                                                    break;
                                                }
                                            }
                                            break;
                                        }
                                    case 2: // 定義リストの順番で合わせる
                                        {
                                            int num10 = 0;
                                            foreach (ChipsData chipsData8 in Global.cpd.Layerchip)
                                            {
                                                if (chipsData8.code == text)
                                                {
                                                    break;
                                                }
                                                num10++;
                                            }
                                            if (num10 < Layerchip.Length)
                                            {
                                                stagearray[num7] = Layerchip[num10].code;
                                            }
                                            else
                                            {
                                                stagearray[num7] = nullcharacter;
                                            }
                                            break;
                                        }
                                }
                            }
                            else
                            {
                                text = LayerData.GetCell(num6, num7, false, size.bytesize);
                                int previousLength = stringBuilder.Length;
                                switch (ChipMethod.SelectedIndex)
                                {
                                    case 0: // 文字で合わせる
                                        foreach (ChipsData chipsData5 in Layerchip)
                                        {
                                            if (chipsData5.character == text)
                                            {
                                                stringBuilder.Append(chipsData5.character);
                                                break;
                                            }
                                        }
                                        break;
                                    case 1: // マップチップ（レイヤー画像）の位置で合わせる
                                        {
                                            ChipsData chipsData6 = Global.MainWnd.MainDesigner.DrawLayerRef[text];
                                            foreach (ChipsData chipsData7 in Layerchip)
                                            {
                                                if (chipsData6.Chips[0].pattern == chipsData7.Chips[0].pattern)
                                                {
                                                    stringBuilder.Append(chipsData7.character);
                                                    break;
                                                }
                                            }
                                            break;
                                        }
                                    case 2: // 定義リストの順番で合わせる
                                        {
                                            int num10 = 0;
                                            foreach (ChipsData chipsData8 in Global.cpd.Layerchip)
                                            {
                                                if (chipsData8.character == text)
                                                {
                                                    break;
                                                }
                                                num10++;
                                            }
                                            if (num10 < Layerchip.Length)
                                            {
                                                stringBuilder.Append(Layerchip[num10].character);
                                            }
                                            else
                                            {
                                                stringBuilder.Append(nullcharacter);
                                            }
                                            break;
                                        }
                                }
                                if (stringBuilder.Length == previousLength) stringBuilder.Append(nullcharacter);
                            }
                        }
                        while (num7 < size.x)
                        {
                            if (project.Use3rdMapData) stagearray[num7] = nullcharacter;
                            else stringBuilder.Append(nullcharacter);
                            num7++;
                        }
                    }
                    else
                    {
                        for (int num12 = 0; num12 < size.x; num12++)
                        {
                            if (project.Use3rdMapData) stagearray[num12] = nullcharacter;
                            else stringBuilder.Append(nullcharacter);
                        }
                    }
                }
                else
                {
                    for (int num13 = 0; num13 < project.LayerData[0].Length; num13++)
                    {
                        for (int num14 = 0; num14 < size.x; num14++)
                        {
                            if (project.Use3rdMapData) stagearray[num14] = nullcharacter;
                            else stringBuilder.Append(nullcharacter);
                        }
                    }
                }
                if (project.Use3rdMapData) result[num6] = string.Join(",", stagearray);
                else result[num6] = stringBuilder.ToString();
            }
            return result;
        }
        private LayerObject MapDataCopy(Project project, LayerObject MapData, ChipsData[] Worldchip, ChipsData nullchip)
        {// 上記StageDataCopyとほぼ同じ
            string nullcharacter = nullchip.character;

            LayerObject result = [.. new string[project.Runtime.Definitions.MapSize.y]];

            for (int k = 0; k < project.Runtime.Definitions.MapSize.y; k++)
            {
                StateLabel.Text = DialogText.Get("MigratingMapProgress", k, project.Runtime.Definitions.MapSize.y);
                StateLabel.Refresh();
                StringBuilder stringBuilder = new();
                if (k < MapData.Length)
                {
                    int l;
                    for (l = 0; l < Global.cpd.runtime.Definitions.MapSize.x; l++)
                    {
                        if (l >= project.Runtime.Definitions.MapSize.x)
                        {
                            break;
                        }
                        string text = MapData[k].Substring(l * Global.cpd.runtime.Definitions.MapSize.bytesize, Global.cpd.runtime.Definitions.MapSize.bytesize);
                        int previousLength = stringBuilder.Length;
                        switch (ChipMethod.SelectedIndex)
                        {
                            case 0: // 文字で合わせる
                                foreach (ChipsData chipsData in Worldchip)
                                {
                                    if (chipsData.character == text)
                                    {
                                        stringBuilder.Append(chipsData.character);
                                        break;
                                    }
                                }
                                break;
                            case 1: // マップチップ（パターン画像）の位置で合わせる
                                {
                                    ChipsData chipsData2 = Global.MainWnd.MainDesigner.DrawItemRef[text];
                                    foreach (ChipsData chipsData3 in Worldchip)
                                    {
                                        if (chipsData2.Chips[0].pattern == chipsData3.Chips[0].pattern)
                                        {
                                            stringBuilder.Append(chipsData3.character);
                                            break;
                                        }
                                    }
                                    break;
                                }
                            case 2: // 定義リストの順番で合わせる
                                {
                                    int num3 = 0;
                                    foreach (ChipsData chipsData4 in Global.cpd.Mapchip)
                                    {
                                        if (chipsData4.character == text)
                                        {
                                            break;
                                        }
                                        num3++;
                                    }
                                    if (num3 < Worldchip.Length)
                                    {
                                        stringBuilder.Append(Worldchip[num3].character);
                                    }
                                    else
                                    {
                                        stringBuilder.Append(nullcharacter);
                                    }
                                    break;
                                }
                        }
                        if (stringBuilder.Length == previousLength) stringBuilder.Append(nullcharacter);
                    }
                    while (l < project.Runtime.Definitions.MapSize.x)
                    {
                        stringBuilder.Append(nullcharacter);
                        l++;
                    }
                }
                else
                {
                    for (int num5 = 0; num5 < project.Runtime.Definitions.MapSize.x; num5++)
                    {
                        stringBuilder.Append(nullcharacter);
                    }
                }
                result[k] = stringBuilder.ToString();
            }
            return result;
        }


        public List<string> runtimes = [];

        public List<Runtime> runtimedatas = [];
    }
}
