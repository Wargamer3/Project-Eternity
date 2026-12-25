using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// Edits one special power of the weapons and attachments of Dark Cloud 2, made of the effects and requirements of the DLLs in Effects/Bright Sky.
    /// </summary>
    public class DarkCloud2WeaponEffectEditor : SkillChainEditor.SkillChainEditor
    {
        public DarkCloud2WeaponEffectEditor()
        {
        }

        public DarkCloud2WeaponEffectEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            tvSkills.NodeMouseClick += tvSkills_NodeMouseClick;

            DarkCloud2EffectParams EffectParams = new DarkCloud2EffectParams();
            FillChoices(cboRequirementType, new List<object>(EffectParams.DicRequirement.Values));
            FillChoices(cboEffectType, new List<object>(EffectParams.DicEffect.Values));
            FillChoices(cboTargetType, new List<object>(EffectParams.DicAutomaticSkillTarget.Values));
            if (!File.Exists(FilePath))
            {
                SaveItem(FilePath, null);
            }

            LoadSkillChain(EffectParams);
        }

        public override EditorInfo[] LoadEditors()
        {
            Directory.CreateDirectory(BrightSky2Content.WeaponEffectsPath);
            return new EditorInfo[]
            {
                new EditorInfo(new string[] { DarkCloud2FileList.WeaponEffectRootPath }, "Bright Sky 2/Weapon Effects/", new string[] { WeaponEffect.FileExtension },
                    typeof(DarkCloud2WeaponEffectEditor)),
            };
        }

        /// <summary>
        /// The choices in the order of their names.
        /// </summary>
        private static void FillChoices(ComboBox cboChoice, List<object> ListChoice)
        {
            cboChoice.Sorted = true;
            foreach (object ActiveChoice in ListChoice)
            {
                cboChoice.Items.Add(ActiveChoice);
            }
        }

        private void LoadSkillChain(DarkCloud2EffectParams EffectParams)
        {
            AllowEvent = false;
            Text = Path.GetFileNameWithoutExtension(FilePath) + " - Dark Cloud 2 Weapon Effect Editor";

            FileStream FS = new FileStream(FilePath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            int ListSkillCount = BR.ReadInt32();
            for (int S = 0; S < ListSkillCount; ++S)
            {
                BaseAutomaticSkill LoadedSkill = new BaseAutomaticSkill(BR, EffectParams.DicRequirement, EffectParams.DicEffect, EffectParams.DicAutomaticSkillTarget);
                CreateTree(LoadedSkill, tvSkills.Nodes);
            }

            BR.Close();
            FS.Close();
            tvSkills.ExpandAll();
            AllowEvent = true;
        }

        private void tvSkills_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            tvSkills.SelectedNode = e.Node;
        }
    }
}
