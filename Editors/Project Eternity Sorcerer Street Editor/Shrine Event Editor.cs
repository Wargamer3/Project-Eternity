using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.Editors.SorcererStreetShrineEditor
{
    public partial class ShrineEventEditor : BaseEditor
    {
        private enum ItemSelectionChoices { OracleAnimation, Skill };

        private const string AnimationFolderPath = "Content/Animations/";
        private const string AnimationFileExtension = ".pea";
        private const string SkillChainFolderPath = "Content/Sorcerer Street/Skill Chains/";
        private const string SkillChainFileExtension = ".pesc";

        private ItemSelectionChoices ItemSelectionChoice;

        public ShrineEventEditor()
        {
            InitializeComponent();
            FilePath = null;
        }

        public ShrineEventEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream FS = File.Create(FilePath);
                FS.Close();
                SaveItem(FilePath, FilePath);
            }

            LoadEvent(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathSorcererStreetShrineEvents }, "Sorcerer Street/Shrine Events/", new string[] { ShrineEvent.FileExtension }, typeof(ShrineEventEditor)),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
            BW.Write(txtName.Text);
            BW.Write(txtDescription.Text.Replace("\r\n", "\n"));
            BW.Write(txtOracleAnimation.Text);
            BW.Write(cbOminousOpening.Checked);
            BW.Write(txtSkill.Text);
        }

        private void LoadEvent(string EventFilePath)
        {
            string EventPath = EventFilePath.Substring(ShrineEvent.FolderPath.Length, EventFilePath.Length - ShrineEvent.FolderPath.Length - ShrineEvent.FileExtension.Length);
            ShrineEvent LoadedEvent = new ShrineEvent(EventPath, null, null, null);

            this.Text = LoadedEvent.Name + " - Project Eternity Shrine Event Editor";

            txtName.Text = LoadedEvent.Name;
            txtDescription.Text = LoadedEvent.Description.Replace("\n", "\r\n");
            txtOracleAnimation.Text = LoadedEvent.OracleAnimationPath;
            cbOminousOpening.Checked = LoadedEvent.HasOminousOpening;
            txtSkill.Text = LoadedEvent.SkillChainName;
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, null);
        }

        private void btnSetOracleAnimation_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.OracleAnimation;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimations));
        }

        private void btnSetSkill_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Skill;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetSkillChains));
        }

        protected void ListMenuItemsSelected(List<string> Items)
        {
            if (Items == null)
            {
                return;
            }

            for (int I = 0; I < Items.Count; I++)
            {
                switch (ItemSelectionChoice)
                {
                    case ItemSelectionChoices.OracleAnimation:
                        if (Items[I] == null)
                        {
                            txtOracleAnimation.Text = string.Empty;
                        }
                        else
                        {
                            txtOracleAnimation.Text = Items[I].Substring(AnimationFolderPath.Length, Items[I].Length - AnimationFolderPath.Length - AnimationFileExtension.Length);
                        }

                        break;

                    case ItemSelectionChoices.Skill:
                        if (Items[I] == null)
                        {
                            txtSkill.Text = string.Empty;
                        }
                        else
                        {
                            txtSkill.Text = Items[I].Substring(SkillChainFolderPath.Length, Items[I].Length - SkillChainFolderPath.Length - SkillChainFileExtension.Length);
                        }

                        break;
                }
            }
        }
    }
}
