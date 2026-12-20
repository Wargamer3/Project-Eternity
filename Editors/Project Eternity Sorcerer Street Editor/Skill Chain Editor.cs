using ProjectEternity.GameScreens.SorcererStreetScreen;
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Editor;

namespace ProjectEternity.Editors.SorcererStreetSkillChainEditor
{
    public partial class SorcererStreetSkillChainEditor : SkillChainEditor.SkillChainEditor
    {
        public SorcererStreetSkillChainEditor()
            : base()
        {

            tvSkills.NodeMouseClick += (sender, args) => tvSkills.SelectedNode = args.Node;
            List<BaseSkillRequirement> ListRequirement = new List<BaseSkillRequirement>();
            foreach (BaseSkillRequirement Requirement in BaseSkillRequirement.DicDefaultRequirement.Values)
            {
                if (Requirement is SorcererStreetRequirement || Requirement is OnCreatedRequirement)
                {
                    ListRequirement.Add(Requirement);
                }
            }
            ListRequirement.Sort((First, Second) => string.Compare(First.ToString(), Second.ToString(), StringComparison.CurrentCulture));
            cboRequirementType.Items.AddRange(ListRequirement.ToArray());

            List<BaseEffect> ListEffect = new List<BaseEffect>();
            foreach (BaseEffect AvailableEffect in BaseEffect.DicDefaultEffect.Values)
            {
                if (AvailableEffect is SorcererStreetEffect)
                {
                    ListEffect.Add(AvailableEffect);
                }
            }

            ListEffect.Sort((First, Second) => string.Compare(First.ToString(), Second.ToString(), StringComparison.CurrentCulture));
            cboEffectType.Items.AddRange(ListEffect.ToArray());

            foreach (AutomaticSkillTargetType AvailableTarget in AutomaticSkillTargetType.DicDefaultTarget.Values)
            {
                if (AvailableTarget is SorcererStreetAutomaticTargetType)
                {
                    cboTargetType.Items.Add(AvailableTarget);
                }
            }
        }

        public SorcererStreetSkillChainEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                SaveItem(FilePath, "New Item");
            }

            LoadSkillChain(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathSorcererStreetSkillChains }, "Sorcerer Street/Skill Chains/", new string[] { ".pesc" }, typeof(SorcererStreetSkillChainEditor), true, null, true)
            };

            return Info;
        }

        private void LoadSkillChain(string SkillChainPath)
        {
            AllowEvent = false;

            string Name = SkillChainPath.Substring(0, SkillChainPath.Length - 5).Substring(37);
            this.Text = Name + " - Project Eternity Sorcerer Street Skill Chain Editor";

            FileStream FS = new FileStream("Content/Sorcerer Street/Skill Chains/" + Name + ".pesc", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            BR.BaseStream.Seek(0, SeekOrigin.Begin);

            int tvSkillsNodesCount = BR.ReadInt32();
            for (int N = 0; N < tvSkillsNodesCount; ++N)
            {
                BaseAutomaticSkill ActiveSkill = new BaseAutomaticSkill(BR, BaseSkillRequirement.DicDefaultRequirement, BaseEffect.DicDefaultEffect, AutomaticSkillTargetType.DicDefaultTarget);
                CreateTree(ActiveSkill, tvSkills.Nodes);
            }

            BR.Close();
            FS.Close();

            AllowEvent = true;
        }
    }
}
