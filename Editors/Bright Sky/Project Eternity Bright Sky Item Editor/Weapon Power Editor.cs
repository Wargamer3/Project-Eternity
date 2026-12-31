using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// Edits one power of the weapons of Dark Cloud, made of the effects and requirements of the DLLs in Effects/Bright Sky.
    /// </summary>
    public class WeaponPowerEditor : SkillChainEditor.SkillChainEditor
    {
        public const string RootPath = "Bright Sky/Weapon Effects";

        public WeaponPowerEditor()
        {
        }

        public WeaponPowerEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            tvSkills.NodeMouseClick += tvSkills_NodeMouseClick;

            WeaponPowerParams PowerParams = new WeaponPowerParams();
            FillChoices(cboRequirementType, new List<object>(PowerParams.DicRequirement.Values));
            FillChoices(cboEffectType, new List<object>(PowerParams.DicEffect.Values));
            FillChoices(cboTargetType, new List<object>(PowerParams.DicAutomaticSkillTarget.Values));
            if (!File.Exists(FilePath))
            {
                SaveItem(FilePath, null);
            }

            LoadSkillChain(PowerParams);
        }

        public override EditorInfo[] LoadEditors()
        {
            Directory.CreateDirectory(BrightSkyContent.WeaponEffectsPath);
            return new EditorInfo[]
            {
                new EditorInfo(new string[] { RootPath }, "Bright Sky/Weapon Effects/", new string[] { WeaponEffect.FileExtension }, typeof(WeaponPowerEditor)),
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

        private void LoadSkillChain(WeaponPowerParams PowerParams)
        {
            AllowEvent = false;
            Text = Path.GetFileNameWithoutExtension(FilePath) + " - Weapon Power Editor";

            FileStream FS = new FileStream(FilePath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            int ListSkillCount = BR.ReadInt32();
            for (int S = 0; S < ListSkillCount; ++S)
            {
                CreateTree(new BaseAutomaticSkill(BR, PowerParams.DicRequirement, PowerParams.DicEffect, PowerParams.DicAutomaticSkillTarget), tvSkills.Nodes);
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
