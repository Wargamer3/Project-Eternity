using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Editor;

namespace ProjectEternity.Editors.LifeSimSkillChainEditor
{
    public partial class LifeSimSkillChainEditor : SkillChainEditor.SkillChainEditor
    {
        // How much of a description a line of the tree shows.
        private const int LongestLine = 80;

        public LifeSimSkillChainEditor()
            : base()
        {

            tvSkills.NodeMouseClick += (sender, args) => tvSkills.SelectedNode = args.Node;
            // A description that was just written shows once the tree is used again.
            tvSkills.Enter += (sender, args) => ShowDescriptions();
            tvSkills.AfterSelect += (sender, args) => ShowDescriptions();
            tvSkills.ShowNodeToolTips = true;

            List<BaseSkillRequirement> ListRequirement = new List<BaseSkillRequirement>();
            foreach (BaseSkillRequirement AvailableRequirement in BaseSkillRequirement.DicDefaultRequirement.Values)
            {
                if (AvailableRequirement.GetType().BaseType.Name == "LifeSimRequirement")
                {
                    ListRequirement.Add(AvailableRequirement);
                }
            }

            ListRequirement.Sort((First, Second) => string.Compare(First.ToString(), Second.ToString(), StringComparison.CurrentCulture));
            cboRequirementType.Items.AddRange(ListRequirement.ToArray());

            List<BaseEffect> ListEffect = new List<BaseEffect>();
            foreach (BaseEffect AvailableEffect in BaseEffect.DicDefaultEffect.Values)
            {
                if (AvailableEffect.GetType().BaseType.Name == "LifeSimEffect")
                {
                    ListEffect.Add(AvailableEffect);
                }
            }

            ListEffect.Sort((First, Second) => string.Compare(First.ToString(), Second.ToString(), StringComparison.CurrentCulture));
            cboEffectType.Items.AddRange(ListEffect.ToArray());

            foreach (AutomaticSkillTargetType AvailableTarget in AutomaticSkillTargetType.DicDefaultTarget.Values)
            {
                if (AvailableTarget.GetType().BaseType.Name == "LifeSimAutomaticTargetType")
                {
                    cboTargetType.Items.Add(AvailableTarget);
                }
            }
        }

        public LifeSimSkillChainEditor(string FilePath, object[] Params)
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
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimEffectChains }, "Life Sim/Effect Chains/", new string[] { ".pesc" }, typeof(LifeSimSkillChainEditor), true, null, true)
            };

            return Info;
        }

        private void LoadSkillChain(string SkillChainPath)
        {
            AllowEvent = false;

            string Name = SkillChainPath.Substring(0, SkillChainPath.Length - 5).Substring(31);
            this.Text = Name + " - Project Eternity Life Sim Effect Chain Editor";

            FileStream FS = new FileStream("Content/Life Sim/Effect Chains/" + Name + ".pesc", FileMode.Open, FileAccess.Read);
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

            ShowDescriptions();
            AllowEvent = true;
        }

        // The rules of a file often start with the same condition: each one bears its description, and its tooltip has the whole of it with that condition.
        private void ShowDescriptions()
        {
            foreach (TreeNode RuleNode in tvSkills.Nodes)
            {
                BaseAutomaticSkill Rule = (BaseAutomaticSkill)RuleNode.Tag;
                string ConditionName = Rule.ListSkillLevel[0].ListActivation[0].ListRequirement[0].SkillRequirementName;
                string Line = ConditionName;
                string ToolTip = string.Empty;
                if (Rule.Description.Length > 0)
                {
                    Line = Rule.Description;
                    ToolTip = ConditionName + Environment.NewLine + Rule.Description;
                    if (Line.Length > LongestLine)
                    {
                        Line = Line.Substring(0, LongestLine) + "...";
                    }
                }

                if (RuleNode.Text != Line)
                {
                    RuleNode.Text = Line;
                }

                RuleNode.ToolTipText = ToolTip;
            }
        }
    }
}
