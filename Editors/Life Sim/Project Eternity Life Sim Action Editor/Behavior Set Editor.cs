using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Security;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class BehaviorSetEditor : BaseEditor
    {
        private bool AllowEvents;

        public BehaviorSetEditor()
        {
            InitializeComponent();

            AllowEvents = true;
        }

        public BehaviorSetEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                InitializeBehaviorTypes();
                Name = GetContentItemName(FilePath);
                txtName.Text = Name;
                this.Text = Name + " - Behavior Set Editor";
            }
            else
            {
                LoadBehaviorSet(this.FilePath);
            }
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimBehaviorSets }, "Life Sim/Behavior Sets/", new string[] { ".pebset" }, typeof(BehaviorSetEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            List<AIBehavior> BehaviorsToSave = new List<AIBehavior>();
            foreach (AIBehavior ActiveBehavior in lsBehaviors.Items)
            {
                BehaviorsToSave.Add(ActiveBehavior);
            }

            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                throw new InvalidDataException("A behavior set must have a name.");
            }

            HashSet<string> BehaviorNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (AIBehavior ActiveBehavior in BehaviorsToSave)
            {
                if (ActiveBehavior == null || string.IsNullOrWhiteSpace(ActiveBehavior.BehaviorName))
                {
                    throw new InvalidDataException("Every behavior set entry must reference a named behavior.");
                }

                if (!BehaviorNames.Add(ActiveBehavior.BehaviorName))
                {
                    throw new ArgumentException("A behavior set cannot contain duplicate behavior entries: " + ActiveBehavior.BehaviorName, nameof(BehaviorsToSave));
                }
            }

            if (BehaviorsToSave.Count > 0)
            {
                EditorAtomicSave.EnsureBehaviorRegistry();
                foreach (AIBehavior ActiveBehavior in BehaviorsToSave)
                {
                    if (!LifeSimCharacterParams.DicBehaviorPrototypeByName.ContainsKey(ActiveBehavior.BehaviorName))
                    {
                        throw new InvalidDataException("A behavior set references an unknown behavior: " + ActiveBehavior.BehaviorName);
                    }
                }
            }

            EditorAtomicSave.Write(ItemPath, BW =>
                CharacterBehaviorSet.Write(BW, txtName.Text, txtDescription.Text, BehaviorsToSave));
            this.Text = ItemName + " - Behavior Set Editor";
        }

        private void LoadBehaviorSet(string BehaviorSetPath)
        {
            InitializeBehaviorTypes();

            Name = GetContentItemName(BehaviorSetPath);

            CharacterBehaviorSet LoadedBehaviorSet = new CharacterBehaviorSet(Name);

            this.Text = Name + " - Behavior Set Editor";

            txtName.Text = LoadedBehaviorSet.Name;
            txtDescription.Text = LoadedBehaviorSet.Description;

            foreach (AIBehavior ActiveBehavior in LoadedBehaviorSet.ListBehaviors)
            {
                lsBehaviors.Items.Add(ActiveBehavior);
            }

            if (lsBehaviors.Items.Count > 0)
            {
                lsBehaviors.SelectedIndex = 0;
            }
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            try
            {
                SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
            }
            catch (Exception ex) when (ex is InvalidDataException
                || ex is ArgumentException
                || ex is IOException
                || ex is UnauthorizedAccessException
                || ex is SecurityException)
            {
                MessageBox.Show(this, ex.Message, "Unable to save behavior set", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void DeleteItemFromList(ListBox ActiveListBox)
        {
            if (ActiveListBox.SelectedIndex >= 0)
            {
                int LastIndex = ActiveListBox.SelectedIndex;

                ActiveListBox.Items.RemoveAt(LastIndex);

                if (ActiveListBox.Items.Count > 0)
                {
                    if (ActiveListBox.Items.Count >= LastIndex)
                    {
                        ActiveListBox.SelectedIndex = ActiveListBox.Items.Count - 1;
                    }
                    else
                    {
                        ActiveListBox.SelectedIndex = LastIndex;
                    }
                }
            }
        }

        #region Lists

        private void btnAddBehavior_Click(object sender, EventArgs e)
        {
            if (cbBehaviorType.Items.Count == 0)
            {
                MessageBox.Show(this, "No Life Sim behaviors are available. Load the Life Sim effects plugin before authoring behavior sets.",
                    "No behaviors available", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            AIBehavior NewBehavior = (AIBehavior)cbBehaviorType.Items[0];
            lsBehaviors.Items.Add(NewBehavior.Copy());
            lsBehaviors.SelectedIndex = lsBehaviors.Items.Count - 1;

            cbBehaviorType.Enabled = true;
        }

        private void btnDeleteBehavior_Click(object sender, EventArgs e)
        {
            DeleteItemFromList(lsBehaviors);

            cbBehaviorType.Enabled = lsBehaviors.Items.Count > 0;
            cbBehaviorType.Text = string.Empty;
            cbBehaviorType.SelectedIndex = -1;
        }

        private void lsBehaviors_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents)
            {
                return;
            }

            if (lsBehaviors.SelectedItem != null)
            {
                AllowEvents = false;

                AIBehavior SelectedBehavior = (AIBehavior)lsBehaviors.SelectedItem;

                cbBehaviorType.Text = SelectedBehavior.ToString();
                pgBehavior.SelectedObject = SelectedBehavior;

                AllowEvents = true;
            }
            else
            {
                cbBehaviorType.SelectedItem = null;
                pgBehavior.SelectedObject = null;
            }
        }

        private void cbBehaviorType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents)
            {
                return;
            }

            if (lsBehaviors.SelectedItem != null)
            {
                AllowEvents = false;

                AIBehavior SelectedBehavior = ((AIBehavior)cbBehaviorType.SelectedItem).Copy();

                lsBehaviors.Items[lsBehaviors.SelectedIndex] = SelectedBehavior;
                pgBehavior.SelectedObject = SelectedBehavior;

                AllowEvents = true;
            }
        }

        private static string GetContentItemName(string ItemPath)
        {
            string RootPath = Path.Combine("Content", "Life Sim", "Behavior Sets");
            string RelativePath = Path.GetRelativePath(RootPath, ItemPath);
            return Path.ChangeExtension(RelativePath, null);
        }

        private void InitializeBehaviorTypes()
        {
            EditorAtomicSave.EnsureBehaviorRegistry();
            foreach (AIBehavior ActiveBehavior in LifeSimCharacterParams.DicBehaviorPrototypeByName.Values)
            {
                cbBehaviorType.Items.Add(ActiveBehavior);
            }
        }

        #endregion
    }
}
