using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class SpellEditor : BaseEditor
    {
        private readonly List<Unlockable> ListUnlockable;
        private bool AllowEvents;

        public SpellEditor()
        {
            ListUnlockable = new List<Unlockable>();
            AllowEvents = true;
            InitializeComponent();

            cbSpellType.Items.AddRange(Enum.GetNames(typeof(Spell.SpellTypes)));
            cbCastingTime.Items.AddRange(Enum.GetNames(typeof(Spell.CastingTimes)));
            cbRange.Items.AddRange(Enum.GetNames(typeof(Spell.Ranges)));
            cbTargetType.Items.AddRange(Enum.GetNames(typeof(Spell.TargetTypes)));
            cbArea.Items.AddRange(Enum.GetNames(typeof(Spell.Areas)));
            cbDefense.Items.AddRange(Enum.GetNames(typeof(Spell.Defenses)));
            cbDuration.Items.AddRange(Enum.GetNames(typeof(Spell.Durations)));
        }

        public SpellEditor(string FilePath, object[] Params)
            : this()
        {
            LifeSimCharacterParams.Init();
            List<string> ListUnlockableTypeName = new List<string>(LifeSimCharacterParams.DicUnlockableItemTypeByName.Keys);
            ListUnlockableTypeName.Sort(StringComparer.Ordinal);
            foreach (string UnlockableTypeName in ListUnlockableTypeName)
            {
                cbUnlockableType.Items.Add(UnlockableTypeName);
            }

            List<string> ListRequirementTypeName = new List<string>(LifeSimCharacterParams.DicRequirementByName.Keys);
            ListRequirementTypeName.Sort(StringComparer.Ordinal);
            foreach (string RequirementTypeName in ListRequirementTypeName)
            {
                cbRequirementType.Items.Add(RequirementTypeName);
            }

            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                SaveItem(FilePath, FilePath);
            }

            LoadSpell(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimSpells }, "Life Sim/Spells/", new string[] { ".pesp" }, typeof(SpellEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            this.Text = ItemName + " - Spell Editor";

            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            Spell Saving = new Spell();
            Saving.Name = txtName.Text;
            Saving.Description = txtDescription.Text;
            Saving.Rank = Convert.ToByte(txtRank.Value);
            Saving.SpellType = (Spell.SpellTypes)Math.Max(0, cbSpellType.SelectedIndex);
            foreach (string ActiveTraitPath in lsTraits.Items)
            {
                Saving.ListTraitsRelativePath.Add(ActiveTraitPath);
            }

            foreach (string ActiveLine in txtTraditions.Lines)
            {
                if (ActiveLine.Trim().Length > 0)
                {
                    Saving.ListTradition.Add(ActiveLine.Trim());
                }
            }

            Saving.CastingTime = (Spell.CastingTimes)Math.Max(0, cbCastingTime.SelectedIndex);
            Saving.MinActions = Convert.ToByte(txtMinActions.Value);
            Saving.MaxActions = Convert.ToByte(txtMaxActions.Value);
            Saving.CastingMinutes = Convert.ToUInt16(txtCastingMinutes.Value);
            Saving.Range = (Spell.Ranges)Math.Max(0, cbRange.SelectedIndex);
            Saving.RangeFeet = Convert.ToInt32(txtRangeFeet.Value);
            Saving.MaxTargetCount = Convert.ToByte(txtMaxTargetCount.Value);
            Saving.TargetDescription = txtTargetDescription.Text;
            Saving.TargetType = (Spell.TargetTypes)Math.Max(0, cbTargetType.SelectedIndex);
            Saving.Area = (Spell.Areas)Math.Max(0, cbArea.SelectedIndex);
            Saving.AreaFeet = Convert.ToInt32(txtAreaFeet.Value);
            Saving.AreaHeightFeet = Convert.ToInt32(txtAreaHeightFeet.Value);
            Saving.AreaIncludesSpellUser = ckAreaIncludesSpellUser.Checked;
            Saving.Defense = (Spell.Defenses)Math.Max(0, cbDefense.SelectedIndex);
            Saving.IsBasicSave = ckBasicSave.Checked;
            Saving.Duration = (Spell.Durations)Math.Max(0, cbDuration.SelectedIndex);
            Saving.DurationValue = Convert.ToInt32(txtDurationValue.Value);
            Saving.IsSustained = ckSustained.Checked;
            Saving.HeightenInterval = Convert.ToByte(txtHeightenInterval.Value);
            foreach (string HeightenedRank in txtHeightenedRanks.Text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Saving.ListHeightenedRank.Add(Convert.ToByte(HeightenedRank));
            }

            Saving.SkillChainName = txtSkillChain.Text;
            Saving.ListUnlockable = ListUnlockable;

            Saving.Write(BW);

            FS.Close();
            BW.Close();
        }

        private void LoadSpell(string SpellFilePath)
        {
            string SpellPath = GetContentItemName(SpellFilePath, "Spells");

            Spell LoadedSpell = new Spell(SpellPath);

            this.Text = SpellPath + " - Spell Editor";

            txtName.Text = LoadedSpell.Name;
            txtDescription.Text = LoadedSpell.Description;
            txtRank.Value = LoadedSpell.Rank;
            cbSpellType.SelectedIndex = (int)LoadedSpell.SpellType;

            lsTraits.Items.Clear();
            foreach (string ActiveTraitPath in LoadedSpell.ListTraitsRelativePath)
            {
                lsTraits.Items.Add(ActiveTraitPath);
            }

            txtTraditions.Lines = LoadedSpell.ListTradition.ToArray();

            cbCastingTime.SelectedIndex = (int)LoadedSpell.CastingTime;
            txtMinActions.Value = LoadedSpell.MinActions;
            txtMaxActions.Value = LoadedSpell.MaxActions;
            txtCastingMinutes.Value = LoadedSpell.CastingMinutes;
            cbRange.SelectedIndex = (int)LoadedSpell.Range;
            txtRangeFeet.Value = LoadedSpell.RangeFeet;
            txtMaxTargetCount.Value = LoadedSpell.MaxTargetCount;
            txtTargetDescription.Text = LoadedSpell.TargetDescription;
            cbTargetType.SelectedIndex = (int)LoadedSpell.TargetType;
            cbArea.SelectedIndex = (int)LoadedSpell.Area;
            txtAreaFeet.Value = LoadedSpell.AreaFeet;
            txtAreaHeightFeet.Value = LoadedSpell.AreaHeightFeet;
            ckAreaIncludesSpellUser.Checked = LoadedSpell.AreaIncludesSpellUser;
            cbDefense.SelectedIndex = (int)LoadedSpell.Defense;
            ckBasicSave.Checked = LoadedSpell.IsBasicSave;
            cbDuration.SelectedIndex = (int)LoadedSpell.Duration;
            txtDurationValue.Value = LoadedSpell.DurationValue;
            ckSustained.Checked = LoadedSpell.IsSustained;
            txtHeightenInterval.Value = LoadedSpell.HeightenInterval;

            List<string> ListHeightenedRankText = new List<string>();
            foreach (byte HeightenedRank in LoadedSpell.ListHeightenedRank)
            {
                ListHeightenedRankText.Add(HeightenedRank.ToString());
            }

            txtHeightenedRanks.Text = string.Join(", ", ListHeightenedRankText);
            txtSkillChain.Text = LoadedSpell.SkillChainName;

            ListUnlockable.Clear();
            lsUnlockables.Items.Clear();
            foreach (Unlockable LoadedUnlockable in LoadedSpell.ListUnlockable)
            {
                ListUnlockable.Add(LoadedUnlockable);
                lsUnlockables.Items.Add(LoadedUnlockable);
            }
        }

        private static string GetContentItemName(string ItemPath, string ItemFolder)
        {
            string RootPath = Path.Combine("Content", "Life Sim", ItemFolder);
            string RelativePath = Path.GetRelativePath(RootPath, ItemPath);
            return Path.ChangeExtension(RelativePath, null).Replace('\\', '/');
        }

        private void btnAddTrait_Click(object sender, EventArgs e)
        {
            List<string> ListSelectedTrait = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimTraits);
            if (ListSelectedTrait == null)
            {
                return;
            }

            foreach (string SelectedTrait in ListSelectedTrait)
            {
                if (SelectedTrait != null)
                {
                    lsTraits.Items.Add(GetContentItemName(SelectedTrait, "Traits"));
                }
            }
        }

        private void btnRemoveTrait_Click(object sender, EventArgs e)
        {
            if (lsTraits.SelectedIndex >= 0)
            {
                lsTraits.Items.RemoveAt(lsTraits.SelectedIndex);
            }
        }

        // A new unlock starts as the first item type: the type list changes it.
        private void btnAddUnlockable_Click(object sender, EventArgs e)
        {
            Unlockable NewUnlockable = new Unlockable();
            NewUnlockable.ItemToUnlock = LifeSimCharacterParams.DicUnlockableItemTypeByName[cbUnlockableType.Items[0].ToString()].Copy();
            ListUnlockable.Add(NewUnlockable);
            lsUnlockables.Items.Add(NewUnlockable);
            lsUnlockables.SelectedIndex = lsUnlockables.Items.Count - 1;
        }

        private void btnDeleteUnlockable_Click(object sender, EventArgs e)
        {
            int U = lsUnlockables.SelectedIndex;
            if (U < 0)
            {
                return;
            }

            ListUnlockable.RemoveAt(U);
            lsUnlockables.Items.RemoveAt(U);
        }

        private void lsUnlockables_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents)
            {
                return;
            }

            AllowEvents = false;
            lsUnlockRequirements.Items.Clear();
            pgRequirement.SelectedObject = null;
            cbRequirementType.SelectedIndex = -1;
            if (lsUnlockables.SelectedIndex >= 0)
            {
                Unlockable SelectedUnlockable = ListUnlockable[lsUnlockables.SelectedIndex];
                cbUnlockableType.Text = SelectedUnlockable.ItemToUnlock.UnlcokableTypeName;
                pgUnlockable.SelectedObject = SelectedUnlockable.ItemToUnlock;
                gbUnlockableRequirements.Enabled = true;
                foreach (UnlockRequirementEvaluator ActiveRequirement in SelectedUnlockable.ListUnlockRequirement)
                {
                    lsUnlockRequirements.Items.Add(ActiveRequirement);
                }
            }
            else
            {
                cbUnlockableType.SelectedIndex = -1;
                pgUnlockable.SelectedObject = null;
                gbUnlockableRequirements.Enabled = false;
            }

            AllowEvents = true;
            if (lsUnlockRequirements.Items.Count > 0)
            {
                lsUnlockRequirements.SelectedIndex = 0;
            }
        }

        private void cbUnlockableType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents || lsUnlockables.SelectedIndex < 0 || cbUnlockableType.SelectedItem == null)
            {
                return;
            }

            Unlockable SelectedUnlockable = ListUnlockable[lsUnlockables.SelectedIndex];
            SelectedUnlockable.ItemToUnlock = LifeSimCharacterParams.DicUnlockableItemTypeByName[cbUnlockableType.SelectedItem.ToString()].Copy();
            pgUnlockable.SelectedObject = SelectedUnlockable.ItemToUnlock;

            // Assigning the item again makes the list show its new type name.
            AllowEvents = false;
            lsUnlockables.Items[lsUnlockables.SelectedIndex] = SelectedUnlockable;
            AllowEvents = true;
        }

        private void lsUnlockRequirements_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents)
            {
                return;
            }

            AllowEvents = false;
            if (lsUnlockRequirements.SelectedIndex >= 0)
            {
                UnlockRequirementEvaluator SelectedRequirement = ListUnlockable[lsUnlockables.SelectedIndex].ListUnlockRequirement[lsUnlockRequirements.SelectedIndex];
                cbRequirementType.Text = SelectedRequirement.RequirementTypeName;
                pgRequirement.SelectedObject = SelectedRequirement;
            }
            else
            {
                cbRequirementType.SelectedIndex = -1;
                pgRequirement.SelectedObject = null;
            }

            AllowEvents = true;
        }

        // A new requirement starts as the first requirement type: the type list changes it.
        private void btnAddUnlockRequirement_Click(object sender, EventArgs e)
        {
            if (lsUnlockables.SelectedIndex < 0)
            {
                return;
            }

            UnlockRequirementEvaluator NewRequirement = LifeSimCharacterParams.DicRequirementByName[cbRequirementType.Items[0].ToString()].Copy();
            ListUnlockable[lsUnlockables.SelectedIndex].ListUnlockRequirement.Add(NewRequirement);
            lsUnlockRequirements.Items.Add(NewRequirement);
            lsUnlockRequirements.SelectedIndex = lsUnlockRequirements.Items.Count - 1;
        }

        private void btnDeleteUnlockRequirement_Click(object sender, EventArgs e)
        {
            int R = lsUnlockRequirements.SelectedIndex;
            if (R < 0)
            {
                return;
            }

            ListUnlockable[lsUnlockables.SelectedIndex].ListUnlockRequirement.RemoveAt(R);
            lsUnlockRequirements.Items.RemoveAt(R);
        }

        private void cbRequirementType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents || lsUnlockRequirements.SelectedIndex < 0 || cbRequirementType.SelectedItem == null)
            {
                return;
            }

            UnlockRequirementEvaluator NewRequirement = LifeSimCharacterParams.DicRequirementByName[cbRequirementType.SelectedItem.ToString()].Copy();
            ListUnlockable[lsUnlockables.SelectedIndex].ListUnlockRequirement[lsUnlockRequirements.SelectedIndex] = NewRequirement;
            pgRequirement.SelectedObject = NewRequirement;

            // Assigning the item makes the list show the new type name.
            AllowEvents = false;
            lsUnlockRequirements.Items[lsUnlockRequirements.SelectedIndex] = NewRequirement;
            AllowEvents = true;
        }

        private void btnSetSkillChain_Click(object sender, EventArgs e)
        {
            List<string> ListSelectedChain = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimEffectChains);
            if (ListSelectedChain == null)
            {
                return;
            }

            foreach (string SelectedChain in ListSelectedChain)
            {
                if (SelectedChain == null)
                {
                    txtSkillChain.Text = string.Empty;
                }
                else
                {
                    txtSkillChain.Text = GetContentItemName(SelectedChain, "Effect Chains");
                }
            }
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }
    }
}
