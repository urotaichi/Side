using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MasaoPlus.Dialogs
{
    public partial class ProjectLoading : Form
    {
        public ProjectLoading(string LoadProject)
        {
            load = LoadProject;
            InitializeComponent();
        }

        private async void ProjectLoading_Shown(object sender, EventArgs e)
        {
            Application.DoEvents();
            await Task.Run(LoadProject);
            EndInvInv();
        }

        public void EndInvInv()
        {
            Global.MainWnd.UpdateLayerVisibility();
            Global.MainWnd.UpdateTitle();
            Global.MainWnd.LayerObjectConfigList.Prepare();
            Global.MainWnd.LayerObjectConfigList.Reload();
            Global.MainWnd.GuiChipList.RecalculateScrollbar();
            Global.MainWnd.CustomPartsConfigList.UpdateControlStates();
            DialogResult = DialogResult.OK;
            Close();
        }

        public void LoadProject()
        {
            try
            {
                try
                {
                    Global.state.ChipRegister = [];
                    Global.cpd.project = Project.ParseXML(load);
                    bool isLegacyUpgrade = false;
                    if (Global.cpd.project.ProjVer != 0.0 && Global.cpd.project.ProjVer < Global.definition.CProjVer)
                    {
                        MessageBox.Show(DialogText.Get("LegacyProjectNotice", Environment.NewLine), DialogText.Get("LegacyProjectTitle"), MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                        SetState(DialogText.Get("ConvertingProject"));
                        isLegacyUpgrade = true;
                    }
                    if (Global.cpd.project == null)
                    {
                        MessageBox.Show(DialogText.Get("ProjectLoadFailed", Environment.NewLine), DialogText.Get("ProjectLoadErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                        DialogResult = DialogResult.Abort;
                        Close();
                    }
                    SetState(DialogText.Get("LoadingProjectConfig"));
                    Global.cpd.where = Path.GetDirectoryName(load);
                    Global.cpd.filename = load;
                    Global.state.Background = Global.cpd.project.Config.Background;
                    if (Global.cpd.project.Config.ScreenSize == "1")
                    {
                        Global.state.MinimumStageSize = new Size(20, 15);
                    }
                    Global.cpd.runtime = Global.cpd.project.Runtime;
                    string[] array = Runtime.CheckFiles(Global.cpd.where, Global.cpd.runtime, false);
                    if (array.Length != 0)
                    {
                        MessageBox.Show(DialogText.Get("MissingRuntimeFiles", Environment.NewLine, string.Join(",", array)), DialogText.Get("RuntimeDefinitionErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                        MessageBox.Show(DialogText.Get("ProjectLoadFailed", Environment.NewLine), DialogText.Get("ProjectLoadErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                        DialogResult = DialogResult.Abort;
                        Close();
                    }
                    void setStageSize(ref Runtime.DefinedData.StageSizeData size)
                    {
                        if (size.x < Global.state.MinimumStageSize.Width) size.x = Global.cpd.project.Runtime.Definitions.StageSize.x;
                        if (size.y < Global.state.MinimumStageSize.Height) size.y = Global.cpd.project.Runtime.Definitions.StageSize.y;
                        size.bytesize = Global.cpd.project.Runtime.Definitions.StageSize.bytesize;
                    }
                    setStageSize(ref Global.cpd.project.Runtime.Definitions.StageSize2);
                    setStageSize(ref Global.cpd.project.Runtime.Definitions.StageSize3);
                    setStageSize(ref Global.cpd.project.Runtime.Definitions.StageSize4);
                    if (Global.cpd.project.Runtime.Definitions.LayerSize.bytesize != 0)
                    {
                        void setLayerSize(ref Runtime.DefinedData.LayerSizeData size)
                        {
                            if (size.x < Global.state.MinimumStageSize.Width) size.x = Global.cpd.project.Runtime.Definitions.LayerSize.x;
                            if (size.y < Global.state.MinimumStageSize.Height) size.y = Global.cpd.project.Runtime.Definitions.LayerSize.y;
                            size.bytesize = Global.cpd.project.Runtime.Definitions.LayerSize.bytesize;
                        }
                        setLayerSize(ref Global.cpd.project.Runtime.Definitions.LayerSize2);
                        setLayerSize(ref Global.cpd.project.Runtime.Definitions.LayerSize3);
                        setLayerSize(ref Global.cpd.project.Runtime.Definitions.LayerSize4);
                    }
                    SetState(DialogText.Get("LoadingChipData"));
                    string chipDefinitionPath = Path.Combine(Path.GetDirectoryName(load), Global.cpd.runtime.Definitions.ChipDefinition);
                    ChipDataClass chipDataClass = ChipDataClass.ParseXML(chipDefinitionPath);
                    if (chipDataClass != null)
                    {
                        ValidateLayerChipDefinition(chipDataClass, Global.cpd.runtime, chipDefinitionPath);
                    }
                    if (CurrentProjectData.UseLayer)
                    {
                        for (int i = 0; i < chipDataClass.Layerchip.Length; i++)
                        {
                            chipDataClass.Layerchip[i].code = ChipDataClass.CharToCode(chipDataClass.Layerchip[i].character);
                        }
                        Global.cpd.Layerchip = chipDataClass.Layerchip;
                    }
                    for (int i = 0; i < chipDataClass.Mapchip.Length; i++)
                    {
                        chipDataClass.Mapchip[i].code = ChipDataClass.CharToCode(chipDataClass.Mapchip[i].character);
                    }
                    Global.cpd.Mapchip = chipDataClass.Mapchip;
                    Global.cpd.Worldchip = chipDataClass.WorldChip;
                    Global.cpd.VarietyChip = chipDataClass?.VarietyChip;
                    Global.cpd.CustomPartsChip = Global.cpd.project?.CustomPartsDefinition;
                    if (Global.cpd.CustomPartsChip != null && Global.cpd.CustomPartsChip.Length > 0) Global.state.CurrentCustomPartsChip = Global.cpd.CustomPartsChip[0];
                    Global.cpd.EditingMap = Global.cpd.project.StageData;
                    if (CurrentProjectData.UseLayer)
                    {
                        Global.cpd.EditingLayer = Global.cpd.project.LayerData[0];
                    }
                    Global.MainWnd.MainDesigner.CreateDrawItemReference();
                    SetState(DialogText.Get("PreparingImages"));
                    SetStageDataSources();
                    if (CurrentProjectData.UseLayer)
                    {
                        SetLayerDataSources();
                    }
                    Global.MainWnd.MainDesigner.PrepareImages();
                    SetState(DialogText.Get("InitializingDesigner"));
                    Global.MainWnd.MainDesigner.UpdateForegroundBuffer();
                    if (CurrentProjectData.UseLayer)
                    {
                        Global.MainWnd.MainDesigner.BackLayerBmp = new List<Bitmap>(Global.cpd.LayerCount);
                        for (int i = 0; i < Global.cpd.LayerCount; i++)
                        {
                            Global.MainWnd.MainDesigner.BackLayerBmp.Add(null);
                        }
                        Global.MainWnd.MainDesigner.UpdateBackgroundBuffer();
                    }
                    if (Global.state.TransparentUnactiveLayer)
                    {
                        Global.MainWnd.MainDesigner.InitTransparent();
                    }
                    SetState(DialogText.Get("CreatingChipList"));
                    Global.MainWnd.ChipItemReady();
                    SetState(DialogText.Get("StartingEditing"));
                    Global.MainWnd.MasaoConfigList.Prepare();
                    Global.MainWnd.CustomPartsConfigList.Prepare();
                    if (isLegacyUpgrade) Global.state.EditFlag = true;
                }
                catch (InvalidOperationException)
                {
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(DialogText.Get("ProjectLoadFailedWithDetails", Environment.NewLine, ex.Message), DialogText.Get("ProjectLoadErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Hand);
                Application.Restart();
                Environment.Exit(-1);
            }
        }

        public static void ValidateLayerChipDefinition(ChipDataClass chips, Runtime runtime, string path)
        {
            if (runtime.Definitions.LayerSize.bytesize != 0 && (chips.Layerchip == null || chips.Layerchip.Length == 0))
            {
                throw new InvalidDataException(DialogText.Get("MissingLayerChipDefinition", path));
            }
        }

        public static void SetStageDataSources()
        {
            var stageConfigs = new[]
            {
                (Global.cpd.project.StageData, Global.cpd.runtime.Definitions.StageSize),
                (StageData: Global.cpd.project.StageData2, StageSize: Global.cpd.runtime.Definitions.StageSize2),
                (StageData: Global.cpd.project.StageData3, StageSize: Global.cpd.runtime.Definitions.StageSize3),
                (StageData: Global.cpd.project.StageData4, StageSize: Global.cpd.runtime.Definitions.StageSize4)
            };

            foreach (var (StageData, StageSize) in stageConfigs)
            {
                StageData.Source = Global.cpd.project.Config.PatternImage;
                var layerValue = StageSize.mainPattern.Value;
                if (!string.IsNullOrEmpty(layerValue))
                {
                    StageData.Source = layerValue;
                }
            }
        }

        public static void SetLayerDataSources()
        {
            SetLayerDataSources(Global.cpd.project, Global.cpd.runtime);
        }

        public static void SetLayerDataSources(Project project, Runtime runtime)
        {
            var layerConfigs = new[]
            {
                (project.LayerData, runtime.Definitions.LayerSize),
                (LayerData: project.LayerData2, LayerSize: runtime.Definitions.LayerSize2),
                (LayerData: project.LayerData3, LayerSize: runtime.Definitions.LayerSize3),
                (LayerData: project.LayerData4, LayerSize: runtime.Definitions.LayerSize4)
            };

            foreach (var (LayerData, LayerSize) in layerConfigs)
            {
                for (int i = 0; i < LayerData.Count; i++)
                {
                    LayerData[i].Source = project.Config.LayerImage;
                    if (LayerSize?.mapchips?.ElementAtOrDefault(i) != null)
                    {
                        var layerValue = LayerSize.mapchips.ElementAtOrDefault(i).Value;
                        if (!string.IsNullOrEmpty(layerValue))
                        {
                            LayerData[i].Source = layerValue;
                        }
                    }
                    else
                    {
                        LayerSize.mapchips.Add(new Runtime.DefinedData.StageSizeData.LayerObject());
                    }

                }
            }
        }

        private void SetState(string text)
        {
            SetStateDelg method = new(SetStateInv);
            Invoke(method,
            [
                text
            ]);
        }

        private void SetStateInv(string text)
        {
            WaiterText.Text = text;
            WaiterText.Refresh();
        }

        private readonly string load = "";

        private delegate void LoadProjectDlg();

        private delegate void SetStateDelg(string text);
    }
}
