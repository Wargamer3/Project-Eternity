using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The sharing tools of the asset library: packaging a saved group with the files it needs, renaming it along with the links that
    // name it, and the packages of the Packages folder with what importing one adds or still misses. Selecting a group or a package
    // lists its dependencies first, so missing models and effects show before anything is placed or imported.
    sealed class AssetSharing
    {
        public const string PackagePrefix = "Package / ";

        public readonly List<string> ListReportLines;
        public bool ShowingPackages;
        string ReportedRow;
        Task<string> RenameInput;
        string RenamedGroup;
        readonly EditorTextPrompt TextPrompt;

        public AssetSharing(EditorTextPrompt TextPrompt)
        {
            this.TextPrompt = TextPrompt;
            ListReportLines = new List<string>();
            ReportedRow = string.Empty;
        }

        // The package rows that the search finds, in place of the assets.
        public void AddRows(List<string> ListRows, string Search)
        {
            foreach (string PackageName in BuildingPackage.GetPackageNames())
            {
                if (PackageName.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ListRows.Add(PackagePrefix + PackageName);
                }
            }
        }

        public string TogglePackages()
        {
            ShowingPackages = !ShowingPackages;
            ReportedRow = string.Empty;
            ListReportLines.Clear();
            if (ShowingPackages)
            {
                return "Packages in " + BuildingPackage.PackageFolder + ". Select one to see what importing it adds.";
            }
            return "Showing the asset library.";
        }

        public static bool IsPackageRow(string Row)
        {
            return Row.StartsWith(PackagePrefix, StringComparison.Ordinal);
        }

        public static bool IsGroupRow(string Row)
        {
            return Row.StartsWith(CatalogLayout.Prefix, StringComparison.Ordinal);
        }

        static string GetPackageName(string Row)
        {
            return Row.Substring(PackagePrefix.Length);
        }

        static string GetGroupName(string Row)
        {
            return Row.Substring(CatalogLayout.Prefix.Length);
        }

        // Lists the dependencies of the selected group or package again when the selection changed.
        public void Refresh(string SelectedRow)
        {
            if (SelectedRow == ReportedRow)
            {
                return;
            }
            ReportedRow = SelectedRow;
            ListReportLines.Clear();
            if (IsPackageRow(SelectedRow))
            {
                string Message;
                BuildingDependencies Packaged = BuildingPackage.Preview(GetPackageName(SelectedRow), out Message);
                ListReportLines.Add(Message);
                if (Packaged != null)
                {
                    ListReportLines.AddRange(Packaged.GetReportLines());
                }
            }
            else if (IsGroupRow(SelectedRow))
            {
                string GroupPath = CatalogLayout.SourcePath(SelectedRow);
                if (File.Exists(GroupPath))
                {
                    BuildResult Group = StructureFile.ReadGroup(GroupPath);
                    BuildingDependencies Local = BuildingDependencies.GetLocalDependencies(Group.AddBuilding, Group.AddFurniture);
                    ListReportLines.Add(Local.GetSummary());
                    ListReportLines.AddRange(Local.GetReportLines());
                }
            }
        }

        // Lists the report again on the next refresh, after files changed.
        public void Forget()
        {
            ReportedRow = string.Empty;
        }

        public string ExportSelected(string SelectedRow)
        {
            if (!IsGroupRow(SelectedRow))
            {
                return "Select a saved group to package.";
            }
            string Message;
            BuildingPackage.Export(GetGroupName(SelectedRow), false, out Message);
            return Message;
        }

        public string ImportSelected(string SelectedRow)
        {
            if (!IsPackageRow(SelectedRow))
            {
                return "Select a package to import.";
            }
            string Message;
            BuildingPackage.Import(GetPackageName(SelectedRow), out Message);
            Forget();
            return Message;
        }

        public void AskRename(string SelectedRow)
        {
            if (!IsGroupRow(SelectedRow))
            {
                return;
            }
            RenamedGroup = GetGroupName(SelectedRow);
            RenameInput = TextPrompt.Show("Rename saved group", "Links, favorites and recent assets of this map follow the new name.", RenamedGroup);
        }

        public bool IsNaming()
        {
            return RenameInput != null;
        }

        // Once the player answered the rename prompt, renames the group and gives what happened, or an empty message when they cancelled.
        public bool HasAnsweredRename(out string Message)
        {
            Message = string.Empty;
            if (!RenameInput.IsCompleted)
            {
                return false;
            }
            string Name = RenameInput.GetAwaiter().GetResult();
            RenameInput = null;
            if (Name != null)
            {
                SavedGroupRename.Rename(RenamedGroup, Name.Trim(), out Message);
                Forget();
            }
            return true;
        }
    }
}
