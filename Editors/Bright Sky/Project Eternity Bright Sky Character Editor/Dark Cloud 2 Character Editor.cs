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
    /// Edits one character of Dark Cloud 2: Max, Monica, the ridepod, a monster form of Monica or the moves a weapon gives.
    /// </summary>
    public partial class DarkCloud2CharacterEditor : BaseEditor
    {
        private PlayerCharacter ActiveCharacter;

        public DarkCloud2CharacterEditor()
        {
            InitializeComponent();
        }

        public DarkCloud2CharacterEditor(string FilePath, object[] Params)
            : this()
        {
            string RelativePath = DarkCloud2FileList.GetRelativePath(FilePath, BrightSky2Content.CharactersPath, PlayerCharacter.FileExtension);
            this.FilePath = BrightSky2Content.CharactersPath + RelativePath + PlayerCharacter.FileExtension;
            ActiveCharacter = LoadCharacter(RelativePath);
            FillPages();
            Text = DarkCloud2FileList.GetListedName(RelativePath, ActiveCharacter.Name) + " - Dark Cloud 2 Character Editor";
        }

        public override EditorInfo[] LoadEditors()
        {
            Dictionary<string, string> DicNameByPath = new Dictionary<string, string>();
            foreach (string RelativePath in DarkCloud2FileList.GetRelativePaths(BrightSky2Content.CharactersPath, PlayerCharacter.FileExtension))
            {
                DicNameByPath.Add(RelativePath, LoadCharacter(RelativePath).Name);
            }

            return new EditorInfo[]
            {
                DarkCloud2FileList.CreateInfo(DarkCloud2FileList.CharacterRootPath, BrightSky2Content.CharactersPath, PlayerCharacter.FileExtension, typeof(DarkCloud2CharacterEditor), DicNameByPath),
            };
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveCharacter.Save(BW);

            BW.Close();
            FS.Close();
        }

        private static PlayerCharacter LoadCharacter(string RelativePath)
        {
            return new PlayerCharacter(BrightSky2Content.CharactersPath, RelativePath);
        }

        private void FillPages()
        {
            tcCharacter.TabPages.Clear();
            tcCharacter.TabPages.Add(new FieldPage("General", DarkCloud2CharacterFields.CreateCharacterPanel(), ActiveCharacter));
            foreach (ElementPage SharedPage in DarkCloud2CharacterPages.CreateSharedPages(ActiveCharacter))
            {
                tcCharacter.TabPages.Add(SharedPage);
            }

            if (ActiveCharacter.ListPart.Count > 0)
            {
                tcCharacter.TabPages.Add(DarkCloud2CharacterPages.CreatePartPage(ActiveCharacter));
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
