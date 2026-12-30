using System;
using System.IO;
using System.Windows.Forms;
using MasaoPlus.Dialogs;

namespace MasaoPlus
{
    internal static class MasaoSpaceImportWorkflow
    {
        internal static string CreateProjectFromList(IWin32Window owner)
        {
            using var host = new MasaoSpacePostHost(selectFromList: true);
            if (host.ShowDialog(owner) != DialogResult.OK || host.ImportedGame == null) return null;
            using var imported = host.ImportedGame;
            return CreateProject(owner, imported, host.GameId);
        }

        private static string CreateProject(IWin32Window owner, MasaoSpaceImport imported, int id)
        {
            try
            {
                if (imported.HasScript && MessageBox.Show(owner, Localization.Get("MasaoSpace_ImportScriptWarning"),
                    Localization.Get("MasaoSpace_Import"), MessageBoxButtons.OKCancel, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.OK) return null;
                string source = $"https://masao.space/play/{id}";
                using var conversion = new HTMLInheritance(source, imported.Json, imported.Version,
                    imported.AssetDirectory, $"masao-{id}");
                return conversion.ShowDialog(owner) == DialogResult.OK ? conversion.ProjectFile : null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(owner, ex.Message, Localization.Get("MasaoSpace_ImportError"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }
    }
}
