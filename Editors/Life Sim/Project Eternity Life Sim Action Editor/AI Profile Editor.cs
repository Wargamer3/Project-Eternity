using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Security;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public class AIProfileEditor : BaseEditor
    {
        readonly TextBox txtName;
        readonly TextBox txtDescription;
        readonly TabControl tabConfiguration;
        readonly TabPage tabBehaviorSets;
        readonly TabPage tabPersonalities;
        readonly ListBox lsBehaviorSets;
        readonly Button btnAddBehaviorSet;
        readonly Button btnRemoveBehaviorSet;
        readonly ListBox lsPersonalities;
        readonly Button btnAddPersonality;
        readonly Button btnRemovePersonality;
        readonly PropertyGrid pgPersonality;
        readonly TextBox txtEffectivePreview;

        public AIProfileEditor()
        {
            Text = "AI Profile Editor";
            ClientSize = new System.Drawing.Size(560, 600);

            MenuStrip menuStrip = new MenuStrip();
            ToolStripMenuItem tsmSave = new ToolStripMenuItem("Save");
            tsmSave.Click += tsmSave_Click;
            menuStrip.Items.Add(tsmSave);

            Label lblName = new Label { Text = "Name:", AutoSize = true, Location = new System.Drawing.Point(12, 35) };
            txtName = new TextBox { Location = new System.Drawing.Point(62, 32), Size = new System.Drawing.Size(486, 20) };
            Label lblDescription = new Label { Text = "Description:", AutoSize = true, Location = new System.Drawing.Point(12, 63) };
            txtDescription = new TextBox { Location = new System.Drawing.Point(12, 82), Size = new System.Drawing.Size(536, 70), Multiline = true };
            tabConfiguration = new TabControl { Location = new System.Drawing.Point(12, 170), Size = new System.Drawing.Size(536, 415) };
            tabBehaviorSets = new TabPage("Behavior Sets");
            tabPersonalities = new TabPage("Personalities");
            tabConfiguration.TabPages.Add(tabBehaviorSets);
            tabConfiguration.TabPages.Add(tabPersonalities);

            lsBehaviorSets = new ListBox { Location = new System.Drawing.Point(8, 8), Size = new System.Drawing.Size(370, 365) };
            btnAddBehaviorSet = new Button { Text = "Add Behavior Set", Location = new System.Drawing.Point(384, 8), Size = new System.Drawing.Size(136, 25) };
            btnRemoveBehaviorSet = new Button { Text = "Remove Selected", Location = new System.Drawing.Point(384, 39), Size = new System.Drawing.Size(136, 25) };
            btnAddBehaviorSet.Click += btnAddBehaviorSet_Click;
            btnRemoveBehaviorSet.Click += btnRemoveBehaviorSet_Click;

            lsPersonalities = new ListBox { Location = new System.Drawing.Point(8, 8), Size = new System.Drawing.Size(190, 365) };
            btnAddPersonality = new Button { Text = "Add Personality", Location = new System.Drawing.Point(208, 8), Size = new System.Drawing.Size(130, 25) };
            btnRemovePersonality = new Button { Text = "Remove Selected", Location = new System.Drawing.Point(344, 8), Size = new System.Drawing.Size(176, 25) };
            pgPersonality = new PropertyGrid { Location = new System.Drawing.Point(208, 39), Size = new System.Drawing.Size(312, 234), ToolbarVisible = false };
            txtEffectivePreview = new TextBox
            {
                Location = new System.Drawing.Point(208, 278),
                Size = new System.Drawing.Size(312, 95),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                TabStop = false,
                Text = "Profile-wide combined modifiers",
            };
            btnAddPersonality.Click += btnAddPersonality_Click;
            btnRemovePersonality.Click += btnRemovePersonality_Click;
            lsPersonalities.SelectedIndexChanged += lsPersonalities_SelectedIndexChanged;
            pgPersonality.PropertyValueChanged += pgPersonality_PropertyValueChanged;

            tabBehaviorSets.Controls.Add(lsBehaviorSets);
            tabBehaviorSets.Controls.Add(btnAddBehaviorSet);
            tabBehaviorSets.Controls.Add(btnRemoveBehaviorSet);
            tabPersonalities.Controls.Add(lsPersonalities);
            tabPersonalities.Controls.Add(btnAddPersonality);
            tabPersonalities.Controls.Add(btnRemovePersonality);
            tabPersonalities.Controls.Add(pgPersonality);
            tabPersonalities.Controls.Add(txtEffectivePreview);

            Controls.Add(menuStrip);
            Controls.Add(lblName);
            Controls.Add(txtName);
            Controls.Add(lblDescription);
            Controls.Add(txtDescription);
            Controls.Add(tabConfiguration);
            MainMenuStrip = menuStrip;
        }

        public AIProfileEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                string RootPath = Path.Combine("Content", "Life Sim", "AI Profiles");
                string RelativePath = Path.GetRelativePath(RootPath, FilePath);
                txtName.Text = Path.ChangeExtension(RelativePath, null);
                Text = txtName.Text + " - AI Profile Editor";
            }
            else
            {
                LoadProfile(FilePath);
            }
        }

        public override EditorInfo[] LoadEditors()
        {
            return new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimAIProfiles }, "Life Sim/AI Profiles/", new string[] { ".peaiprof" }, typeof(AIProfileEditor), true, null, false),
            };
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            List<string> BehaviorSetPaths = new List<string>();
            foreach (string ActiveBehaviorSet in lsBehaviorSets.Items)
            {
                BehaviorSetPaths.Add(ActiveBehaviorSet);
            }

            List<Personality> Personalities = new List<Personality>();
            foreach (Personality ActivePersonality in lsPersonalities.Items)
            {
                Personalities.Add(ActivePersonality);
            }

            ValidateForSave(txtName.Text, BehaviorSetPaths, Personalities);
            EditorAtomicSave.Write(ItemPath, BW =>
                CharacterAIProfile.Write(BW, txtName.Text, txtDescription.Text, BehaviorSetPaths, Personalities));
            Text = ItemName + " - AI Profile Editor";
        }

        static void ValidateForSave(string Name, IList<string> BehaviorSetPaths, IList<Personality> Personalities)
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new InvalidDataException("An AI profile must have a name.");
            }

            HashSet<string> BehaviorSetPathNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string BehaviorSetPath in BehaviorSetPaths)
            {
                if (string.IsNullOrWhiteSpace(BehaviorSetPath))
                {
                    throw new InvalidDataException("AI profile behavior-set references cannot be empty.");
                }

                if (!BehaviorSetPathNames.Add(BehaviorSetPath))
                {
                    throw new InvalidDataException("AI profile behavior-set references must be unique: " + BehaviorSetPath);
                }

                string BehaviorSetRoot = Path.GetFullPath(Path.Combine("Content", "Life Sim", "Behavior Sets"));
                string ReferencedBehaviorSet = Path.GetFullPath(Path.Combine(BehaviorSetRoot, BehaviorSetPath + ".pebset"));
                string RootPrefix = BehaviorSetRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!ReferencedBehaviorSet.StartsWith(RootPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("AI profile behavior-set references must stay inside the Behavior Sets folder: " + BehaviorSetPath);
                }

                if (!File.Exists(ReferencedBehaviorSet))
                {
                    throw new InvalidDataException("AI profile references a behavior set that does not exist: " + BehaviorSetPath);
                }
            }

            HashSet<string> PersonalityNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> BehaviorNames = new List<string>();
            foreach (Personality ActivePersonality in Personalities)
            {
                if (ActivePersonality == null || string.IsNullOrWhiteSpace(ActivePersonality.Name))
                {
                    throw new InvalidDataException("Every personality in an AI profile must have a name.");
                }

                if (!PersonalityNames.Add(ActivePersonality.Name))
                {
                    throw new InvalidDataException("Personality names in an AI profile must be unique: " + ActivePersonality.Name);
                }

                AddBehaviorReferences(ActivePersonality.ListForbiddenBehaviorNames, "forbidden", BehaviorNames);
                AddBehaviorReferences(ActivePersonality.ListGrantedBehaviorNames, "granted", BehaviorNames);
                foreach (string GrantedBehaviorName in ActivePersonality.ListGrantedBehaviorNames)
                {
                    if (ActivePersonality.ListForbiddenBehaviorNames.Contains(GrantedBehaviorName))
                    {
                        throw new InvalidDataException("A behavior cannot be both forbidden and granted: " + GrantedBehaviorName);
                    }
                }

                if (ActivePersonality.ListWeightDelta == null)
                {
                    throw new InvalidDataException("Personality behavior weights cannot be null.");
                }

                HashSet<string> WeightedNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (PersonalityWeight ActiveWeight in ActivePersonality.ListWeightDelta)
                {
                    if (ActiveWeight == null || string.IsNullOrWhiteSpace(ActiveWeight.BehaviorName))
                    {
                        throw new InvalidDataException("Personality behavior weights must reference a named behavior.");
                    }

                    if (!WeightedNames.Add(ActiveWeight.BehaviorName))
                    {
                        throw new InvalidDataException("Personality behavior weights cannot contain duplicates: " + ActiveWeight.BehaviorName);
                    }

                    BehaviorNames.Add(ActiveWeight.BehaviorName);
                }
            }

            if (BehaviorNames.Count > 0)
            {
                EditorAtomicSave.EnsureBehaviorRegistry();
                foreach (string BehaviorName in BehaviorNames)
                {
                    if (!LifeSimCharacterParams.DicBehaviorPrototypeByName.ContainsKey(BehaviorName))
                    {
                        throw new InvalidDataException("Personality references an unknown behavior: " + BehaviorName);
                    }
                }
            }
        }

        static void AddBehaviorReferences(List<string> References, string ReferenceType, List<string> BehaviorNames)
        {
            if (References == null)
            {
                throw new InvalidDataException("Personality " + ReferenceType + " behavior references cannot be null.");
            }

            HashSet<string> UniqueReferences = new HashSet<string>(StringComparer.Ordinal);
            foreach (string BehaviorName in References)
            {
                if (string.IsNullOrWhiteSpace(BehaviorName))
                {
                    throw new InvalidDataException("Personality " + ReferenceType + " behavior references cannot be empty.");
                }

                if (!UniqueReferences.Add(BehaviorName))
                {
                    throw new ArgumentException("Personality " + ReferenceType + " behavior references cannot contain duplicates: " + BehaviorName, nameof(References));
                }

                BehaviorNames.Add(BehaviorName);
            }
        }

        void LoadProfile(string ProfilePath)
        {
            string RootPath = Path.Combine("Content", "Life Sim", "AI Profiles");
            string RelativePath = Path.GetRelativePath(RootPath, ProfilePath);
            string ProfileName = Path.ChangeExtension(RelativePath, null);
            CharacterAIProfile LoadedProfile = new CharacterAIProfile(ProfileName);

            txtName.Text = LoadedProfile.Name;
            txtDescription.Text = LoadedProfile.Description;
            lsBehaviorSets.Items.Clear();
            foreach (string ActiveBehaviorSet in LoadedProfile.BehaviorSetPaths)
            {
                lsBehaviorSets.Items.Add(ActiveBehaviorSet);
            }

            lsPersonalities.Items.Clear();
            foreach (Personality ActivePersonality in LoadedProfile.ListPersonality)
            {
                lsPersonalities.Items.Add(ActivePersonality);
            }

            RefreshEffectivePreview();
            if (lsPersonalities.Items.Count > 0)
            {
                lsPersonalities.SelectedIndex = 0;
            }
        }

        void tsmSave_Click(object sender, EventArgs e)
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
                MessageBox.Show(this, ex.Message, "Unable to save AI profile", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void btnAddBehaviorSet_Click(object sender, EventArgs e)
        {
            List<string> SelectedItems = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimBehaviorSets);
            if (SelectedItems == null)
            {
                return;
            }

            string RootPath = Path.Combine("Content", "Life Sim", "Behavior Sets");
            foreach (string ActiveItem in SelectedItems)
            {
                string RelativePath = Path.GetRelativePath(RootPath, ActiveItem);
                lsBehaviorSets.Items.Add(Path.ChangeExtension(RelativePath, null));
            }
            RefreshEffectivePreview();
        }

        void btnRemoveBehaviorSet_Click(object sender, EventArgs e)
        {
            if (lsBehaviorSets.SelectedIndex >= 0)
            {
                lsBehaviorSets.Items.RemoveAt(lsBehaviorSets.SelectedIndex);
            }
        }

        void btnAddPersonality_Click(object sender, EventArgs e)
        {
            Personality NewPersonality = new Personality();
            NewPersonality.Name = "Personality " + (lsPersonalities.Items.Count + 1);
            lsPersonalities.Items.Add(NewPersonality);
            lsPersonalities.SelectedItem = NewPersonality;
        }

        void btnRemovePersonality_Click(object sender, EventArgs e)
        {
            if (lsPersonalities.SelectedIndex >= 0)
            {
                int SelectedIndex = lsPersonalities.SelectedIndex;
                lsPersonalities.Items.RemoveAt(SelectedIndex);
                pgPersonality.SelectedObject = null;
                if (lsPersonalities.Items.Count > 0)
                {
                    lsPersonalities.SelectedIndex = System.Math.Min(SelectedIndex, lsPersonalities.Items.Count - 1);
                }
                RefreshEffectivePreview();
            }
        }

        void lsPersonalities_SelectedIndexChanged(object sender, EventArgs e)
        {
            pgPersonality.SelectedObject = lsPersonalities.SelectedItem;
            lsPersonalities.Refresh();
            RefreshEffectivePreview();
        }

        void pgPersonality_PropertyValueChanged(object sender, PropertyValueChangedEventArgs e)
        {
            lsPersonalities.Refresh();
            RefreshEffectivePreview();
        }

        void RefreshEffectivePreview()
        {
            double HungerRate = 1;
            double HygieneRate = 1;
            double SleepRate = 1;
            double SocialRate = 1;
            double ComfortRate = 1;
            double FunRate = 1;
            double BladderRate = 1;
            long HungerAdjustment = 0;
            long HygieneAdjustment = 0;
            long SleepAdjustment = 0;
            long SocialAdjustment = 0;
            long ComfortAdjustment = 0;
            long FunAdjustment = 0;
            long BladderAdjustment = 0;

            foreach (Personality ActivePersonality in lsPersonalities.Items)
            {
                if (ActivePersonality == null)
                {
                    continue;
                }

                double NeedRate = ActivePersonality.NeedRate;
                HungerRate *= NeedRate * ActivePersonality.HungerRate;
                HygieneRate *= NeedRate * ActivePersonality.HygieneRate;
                SleepRate *= NeedRate * ActivePersonality.SleepRate;
                SocialRate *= NeedRate * ActivePersonality.SocialRate;
                ComfortRate *= NeedRate * ActivePersonality.ComfortRate;
                FunRate *= NeedRate * ActivePersonality.FunRate;
                BladderRate *= NeedRate * ActivePersonality.BladderRate;
                HungerAdjustment += ActivePersonality.HungerThresholdAdjustment;
                HygieneAdjustment += ActivePersonality.HygieneThresholdAdjustment;
                SleepAdjustment += ActivePersonality.SleepThresholdAdjustment;
                SocialAdjustment += ActivePersonality.SocialThresholdAdjustment;
                ComfortAdjustment += ActivePersonality.ComfortThresholdAdjustment;
                FunAdjustment += ActivePersonality.FunThresholdAdjustment;
                BladderAdjustment += ActivePersonality.BladderThresholdAdjustment;
            }

            txtEffectivePreview.Text = string.Format(
                "Profile-wide combined modifiers (rates multiply; thresholds add)\r\n"
                + "Rates  H:{0:G4}  Hy:{1:G4}  Sl:{2:G4}\r\n"
                + "        So:{3:G4}  C:{4:G4}  F:{5:G4}  B:{12:G4}\r\n"
                + "Triggers  H:{6}  Hy:{7}  Sl:{8}\r\n"
                + "          So:{9}  C:{10}  F:{11}  B:{13}",
                HungerRate, HygieneRate, SleepRate, SocialRate, ComfortRate, FunRate,
                ClampThreshold(PlayerCharacter.CriticalHunger, HungerAdjustment),
                ClampThreshold(PlayerCharacter.CriticalHygiene, HygieneAdjustment),
                ClampThreshold(PlayerCharacter.CriticalSleep, SleepAdjustment),
                ClampThreshold(PlayerCharacter.CriticalSocial, SocialAdjustment),
                ClampThreshold(PlayerCharacter.CriticalComfort, ComfortAdjustment),
                ClampThreshold(PlayerCharacter.CriticalFun, FunAdjustment),
                BladderRate, ClampThreshold(PlayerCharacter.CriticalBladder, BladderAdjustment));
        }

        static int ClampThreshold(int BaseThreshold, long Adjustment)
        {
            return (int)Math.Max(0, Math.Min(100, (long)BaseThreshold + Adjustment));
        }
    }

    internal static class EditorAtomicSave
    {
        public static void EnsureBehaviorRegistry()
        {
            if (LifeSimCharacterParams.DicBehaviorPrototypeByName.Count == 0)
            {
                LifeSimCharacterParams.Init();
            }
        }

        public static void Write(string DestinationPath, Action<BinaryWriter> Serialize)
        {
            if (string.IsNullOrWhiteSpace(DestinationPath))
            {
                throw new ArgumentException("A destination path is required.", nameof(DestinationPath));
            }

            if (Serialize == null)
            {
                throw new ArgumentNullException(nameof(Serialize));
            }

            byte[] SerializedBytes;
            using (MemoryStream Buffer = new MemoryStream())
            {
                using (BinaryWriter BW = new BinaryWriter(Buffer))
                {
                    Serialize(BW);
                    BW.Flush();
                }

                SerializedBytes = Buffer.ToArray();
            }

            string FullPath = Path.GetFullPath(DestinationPath);
            string DirectoryPath = Path.GetDirectoryName(FullPath);
            string TemporaryPath = Path.Combine(DirectoryPath,
                Path.GetFileName(FullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");

            try
            {
                using (FileStream Stream = new FileStream(TemporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    Stream.Write(SerializedBytes, 0, SerializedBytes.Length);
                    Stream.Flush(true);
                }

                if (File.Exists(FullPath))
                {
                    File.Replace(TemporaryPath, FullPath, null);
                }
                else
                {
                    File.Move(TemporaryPath, FullPath);
                }
            }
            finally
            {
                if (File.Exists(TemporaryPath))
                {
                    File.Delete(TemporaryPath);
                }
            }
        }
    }
}
