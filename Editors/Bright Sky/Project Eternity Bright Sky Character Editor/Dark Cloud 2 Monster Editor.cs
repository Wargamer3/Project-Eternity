using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// Edits one Dark Cloud 2 monster: its stats, what it leaves and the damage it takes, then its motions, hits and other lists, each on its own tab.
    /// </summary>
    public partial class DarkCloud2MonsterEditor : BaseEditor
    {
        private Monster ActiveMonster;

        public DarkCloud2MonsterEditor()
        {
            InitializeComponent();
        }

        public DarkCloud2MonsterEditor(string FilePath, object[] Params)
            : this()
        {
            string RelativePath = DarkCloud2FileList.GetRelativePath(FilePath, BrightSky2Content.MonstersPath, Monster.FileExtension);
            this.FilePath = BrightSky2Content.MonstersPath + RelativePath + Monster.FileExtension;
            ActiveMonster = LoadMonster(RelativePath);
            FillPages();
            Text = DarkCloud2FileList.GetListedName(RelativePath, ActiveMonster.Name) + " - Dark Cloud 2 Monster Editor";
        }

        public override EditorInfo[] LoadEditors()
        {
            Dictionary<string, string> DicNameByPath = new Dictionary<string, string>();
            foreach (string RelativePath in DarkCloud2FileList.GetRelativePaths(BrightSky2Content.MonstersPath, Monster.FileExtension))
            {
                DicNameByPath.Add(RelativePath, LoadMonster(RelativePath).Name);
            }

            return new EditorInfo[]
            {
                DarkCloud2FileList.CreateInfo(DarkCloud2FileList.MonsterRootPath, BrightSky2Content.MonstersPath, Monster.FileExtension, typeof(DarkCloud2MonsterEditor), DicNameByPath),
            };
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveMonster.Save(BW);

            BW.Close();
            FS.Close();
        }

        private static Monster LoadMonster(string RelativePath)
        {
            FileStream FS = new FileStream(BrightSky2Content.MonstersPath + RelativePath + Monster.FileExtension, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            Monster LoadedMonster = new Monster(BR);
            BR.Close();
            FS.Close();
            return LoadedMonster;
        }

        private void FillPages()
        {
            tcMonster.TabPages.Clear();
            tcMonster.TabPages.Add(new FieldPage("General", DarkCloud2CharacterFields.CreateMonsterPanel(), ActiveMonster));
            foreach (ElementPage SharedPage in DarkCloud2CharacterPages.CreateSharedPages(ActiveMonster))
            {
                tcMonster.TabPages.Add(SharedPage);
            }
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            // Clicking the menu does not leave the field being typed in.
            Validate();
            SaveItem(FilePath, null);
        }
    }
}
