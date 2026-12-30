using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class WeaponTechniqueEditor : BaseEditor
    {
        private const string UsualBodyName = "Vampire Slayer";
        private const string WeaponFolder = "Content/Life Sim/Weapons/";
        private const string WeaponExtension = ".pew";
        private const double FrameSeconds = 1d / 60d;
        // How long the last pose stays before the chain starts again.
        private const double RestSeconds = .5d;

        // The weapons the most people know are looked for first, then the attacks of a body.
        private static readonly string[] ArrayKnownWeaponPath = new string[]
        {
            "Pathfinder 2e/Base - Martial/Longsword [AoN 386]", "Pathfinder 2e/Base - Martial/Greataxe [AoN 376]", "Pathfinder 2e/Base - Unarmed/Fist [AoN 356]",
        };
        private static readonly string[] ArrayWeaponFolder = new string[] { "Base - Martial", "Base - Simple", "Base - Advanced", "Base - Unarmed", "Ancestry Attacks", "Companion Attacks", "Eidolon Attacks" };
        // In the order of the list of chains.
        private static readonly TechniqueChain.Grips[] ArrayGrip = new TechniqueChain.Grips[]
        {
            TechniqueChain.Grips.FreeHands, TechniqueChain.Grips.OneHand, TechniqueChain.Grips.BothHands, TechniqueChain.Grips.OneHand, TechniqueChain.Grips.BothHands,
        };
        private const int FirstPiercingChain = 3;
        private static readonly double[] ArraySpeed = new double[] { 1d, .5d, .25d, .1d };

        private readonly Stopwatch FrameWatch;
        private WeaponTechnique EditedTechnique;
        // What the blows are made with, and how fast.
        private Weapon AttackWeapon;
        private ChainSchedule Schedule;
        private bool IsPlaying;
        private double PlayedSeconds;
        // The blow the character makes, and the one whose values are shown.
        private int ShownIndex;
        private int SelectedIndex;

        public WeaponTechniqueEditor()
        {
            InitializeComponent();
            FrameWatch = new Stopwatch();
            Schedule = new ChainSchedule();
            ShownIndex = -1;
        }

        public WeaponTechniqueEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            string TechniqueName = Path.ChangeExtension(Path.GetRelativePath(WeaponTechnique.ContentFolder, FilePath), null);
            if (!File.Exists(FilePath))
            {
                EditedTechnique = new WeaponTechnique(TechniqueName);
                SaveItem(FilePath, TechniqueName);
            }
            else
            {
                EditedTechnique = WeaponTechnique.Load(TechniqueName);
            }

            Text = TechniqueName + " - Weapon Technique Editor";
            pgTechnique.SelectedObject = EditedTechnique;
            pgTechnique.ExpandAllGridItems();
            cboSpeed.SelectedIndex = 0;
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimWeaponTechniques }, "Life Sim/Weapon Techniques/", new string[] { WeaponTechnique.FileExtension }, typeof(WeaponTechniqueEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS);
            EditedTechnique.Write(BW);
            Text = ItemName + " - Weapon Technique Editor";
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }

        // The preview needs its window, and the rules of the game for its characters.
        private void WeaponTechniqueEditor_Shown(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            LifeSimCharacterParams.Init();
            foreach (string BodyName in GesturePreviewControl.GetBodyNames())
            {
                cboBody.Items.Add(BodyName);
            }

            cboBody.SelectedItem = UsualBodyName;
            cboTarget.SelectedIndex = 1;
            cboChain.SelectedIndex = GetFirstChain();
            IsPlaying = true;
            FrameWatch.Restart();
            tmrFrame.Start();
        }

        // The first chain that has blows, or the one of the hands of the technique.
        private int GetFirstChain()
        {
            for (int C = 0; C < cboChain.Items.Count; C++)
            {
                if (GetOwnChain(C).Count > 0)
                {
                    return C;
                }
            }

            if (EditedTechnique.HandsUsed == WeaponTechnique.Hands.Empty)
            {
                return 0;
            }

            return 1;
        }

        private BlowChain GetOwnChain(int ChainIndex)
        {
            switch (ChainIndex)
            {
                case 0:
                    return EditedTechnique.Chain.FreeHandsChain;

                case 1:
                    return EditedTechnique.Chain.OneHandChain;

                case 2:
                    return EditedTechnique.Chain.BothHandsChain;

                case 3:
                    return EditedTechnique.Chain.PiercingOneHandChain;

                default:
                    return EditedTechnique.Chain.PiercingBothHandsChain;
            }
        }

        private string GetDamageType()
        {
            if (cboChain.SelectedIndex >= FirstPiercingChain)
            {
                return "Piercing";
            }

            return "Slashing";
        }

        private void cboBody_SelectedIndexChanged(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            Preview.ShowBody(cboBody.Text);
            if (AttackWeapon != null)
            {
                ShowChain();
            }
        }

        private void cboChain_SelectedIndexChanged(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            ShowWeapon(FindWeapon());
            SelectedIndex = 0;
            PlayedSeconds = 0d;
            ShowChain();
        }

        private void cboTarget_SelectedIndexChanged(object sender, EventArgs e)
        {
            Preview.TargetPose = Enum.GetValues<GesturePreviewControl.TargetPoses>()[cboTarget.SelectedIndex];
        }

        private void btnWeapon_Click(object sender, EventArgs e)
        {
            List<string> ListWeaponPath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimWeapons, "Weapon to show", false);
            if (ListWeaponPath != null && ListWeaponPath.Count > 0 && ListWeaponPath[0] != null)
            {
                ShowWeapon(new Weapon(Path.ChangeExtension(Path.GetRelativePath(WeaponFolder, ListWeaponPath[0]), null), null));
                ShowChain();
            }
        }

        private void ShowWeapon(Weapon ShownWeapon)
        {
            AttackWeapon = ShownWeapon;
            AttackWeapon.EnsureTraits();
            // An attack of the body leaves the hands empty.
            if (AttackWeapon.GetShownVisual() == null)
            {
                Preview.ShowWeapon(null);
            }
            else
            {
                Preview.ShowWeapon(AttackWeapon);
            }
        }

        // A weapon that chains these blows in the game, or else one that is held the same way. One without a file is made up when there is none.
        private Weapon FindWeapon()
        {
            foreach (string KnownWeaponPath in ArrayKnownWeaponPath)
            {
                Weapon KnownWeapon = new Weapon(KnownWeaponPath, null);
                if (HasEditedTechnique(KnownWeapon) && IsHeldAsShown(KnownWeapon) && HasShownDamage(KnownWeapon))
                {
                    return KnownWeapon;
                }
            }

            Weapon HeldWeapon = null;
            foreach (string FolderName in ArrayWeaponFolder)
            {
                foreach (string WeaponPath in Directory.EnumerateFiles(WeaponFolder + "Pathfinder 2e/" + FolderName, "*" + WeaponExtension))
                {
                    Weapon FoundWeapon = new Weapon(Path.ChangeExtension(Path.GetRelativePath(WeaponFolder, WeaponPath), null), null);
                    if (HasEditedTechnique(FoundWeapon) && IsHeldAsShown(FoundWeapon))
                    {
                        if (HasShownDamage(FoundWeapon))
                        {
                            return FoundWeapon;
                        }

                        if (HeldWeapon == null)
                        {
                            HeldWeapon = FoundWeapon;
                        }
                    }
                }
            }

            if (HeldWeapon != null)
            {
                return HeldWeapon;
            }

            Weapon NewWeapon = new Weapon();
            NewWeapon.Name = EditedTechnique.Name;
            NewWeapon.TechniqueName = EditedTechnique.Name;
            NewWeapon.WeaponType = Weapon.WeaponTypes.Melee;
            if (ArrayGrip[cboChain.SelectedIndex] == TechniqueChain.Grips.BothHands)
            {
                NewWeapon.HandType = Weapon.HandTypes.TwoHands;
            }

            return NewWeapon;
        }

        private bool HasEditedTechnique(Weapon CheckedWeapon)
        {
            return CheckedWeapon.WeaponType != Weapon.WeaponTypes.Range && CheckedWeapon.GetTechnique().Name == EditedTechnique.Name;
        }

        // A piercing weapon has blows of its own in some techniques, and makes the same as the others in the rest.
        private bool HasShownDamage(Weapon CheckedWeapon)
        {
            if (CheckedWeapon.DamageType == "Piercing")
            {
                bool HasPiercingChain = EditedTechnique.Chain.PiercingOneHandChain.Count > 0 || EditedTechnique.Chain.PiercingBothHandsChain.Count > 0;
                return cboChain.SelectedIndex >= FirstPiercingChain || !HasPiercingChain;
            }

            return cboChain.SelectedIndex < FirstPiercingChain;
        }

        // The bare hands always have the same hands, whether or not one of them carries a shield.
        private bool IsHeldAsShown(Weapon CheckedWeapon)
        {
            string HandsName = EditedTechnique.GetHandsName(CheckedWeapon.HandType);
            if (HandsName == "Unarmed")
            {
                return true;
            }

            return (HandsName == "Two Handed") == (ArrayGrip[cboChain.SelectedIndex] == TechniqueChain.Grips.BothHands);
        }

        private void pgTechnique_PropertyValueChanged(object sender, PropertyValueChangedEventArgs e)
        {
            ShowChain();
        }

        private void pgBlow_PropertyValueChanged(object sender, PropertyValueChangedEventArgs e)
        {
            pgTechnique.Refresh();
            ShowChain();
        }

        // The list of blows and the editor of a gesture have windows of their own: what they changed is shown on the way back.
        private void WeaponTechniqueEditor_Activated(object sender, EventArgs e)
        {
            if (AttackWeapon == null)
            {
                return;
            }

            ShowChain();
            if (!pgBlow.ContainsFocus)
            {
                pgBlow.Refresh();
            }
        }

        // Lays the blows out in time again, after anything changed.
        private void ShowChain()
        {
            BlowChain OwnChain = GetOwnChain(cboChain.SelectedIndex);
            List<ChainedBlow> ListBlow = EditedTechnique.GetChainedBlows(ArrayGrip[cboChain.SelectedIndex], GetDamageType());
            bool LacksGesture = false;
            Schedule = new ChainSchedule();
            float Speed = ActionMoveset.GetSpeed(AttackWeapon);
            for (int B = 0; B < ListBlow.Count; B++)
            {
                // The gesture is read again: it can have been changed in its own editor.
                GestureMotion WantedMotion = Gesture.Load(GetShownGestureName(ListBlow[B])).GetMotion(EditedTechnique.GetHandsName(AttackWeapon.HandType));
                Schedule.Add(ListBlow[B], Preview.GetKnownMotion(AttackWeapon, WantedMotion), Speed, B == ListBlow.Count - 1);
                if (ListBlow[B].GestureName.Length == 0)
                {
                    LacksGesture = true;
                }
            }

            ShownIndex = -1;
            Timeline.ShowSchedule(Schedule);
            SelectBlow(Math.Clamp(SelectedIndex, 0, ListBlow.Count - 1));
            bool HasOwnBlows = OwnChain.Count > 0;
            pgBlow.Enabled = HasOwnBlows;
            btnRemove.Enabled = HasOwnBlows;
            btnEarlier.Enabled = HasOwnBlows;
            btnLater.Enabled = HasOwnBlows;
            btnStart.Enabled = HasOwnBlows;
            string ChainText = AttackWeapon.Name + ": " + ListBlow.Count + " blow(s) in " + Schedule.GetLength().ToString("0.00") + " s, speed x" + Speed.ToString("0.00");
            if (!HasOwnBlows)
            {
                ChainText = "No chain of its own here, it makes this one. " + ChainText;
            }

            if (LacksGesture)
            {
                ChainText = "A blow has no gesture yet, another one stands for it. " + ChainText;
            }

            lblChainText.Text = ChainText;
        }

        // A blow that was just added can still be without a gesture, and so can a new technique.
        private string GetShownGestureName(ChainedBlow ShownBlow)
        {
            if (ShownBlow.GestureName.Length > 0)
            {
                return ShownBlow.GestureName;
            }

            string UsualGestureName = EditedTechnique.Blow.GetUsual(GetDamageType());
            if (UsualGestureName.Length > 0)
            {
                return UsualGestureName;
            }

            return GestureNames.Swing;
        }

        private void SelectBlow(int SelectedIndex)
        {
            this.SelectedIndex = SelectedIndex;
            Timeline.SelectBlow(SelectedIndex);
            // The grid can be in the middle of a change of this blow.
            if (pgBlow.SelectedObject != Schedule.ListBlow[SelectedIndex].Blow)
            {
                pgBlow.SelectedObject = Schedule.ListBlow[SelectedIndex].Blow;
            }
        }

        private void tmrFrame_Tick(object sender, EventArgs e)
        {
            double ElapsedSeconds = FrameWatch.Elapsed.TotalSeconds * ArraySpeed[cboSpeed.SelectedIndex];
            FrameWatch.Restart();
            if (IsPlaying)
            {
                PlayedSeconds += ElapsedSeconds;
                if (PlayedSeconds > Schedule.GetLength() + RestSeconds)
                {
                    PlayedSeconds = 0d;
                }
            }

            ShowPlayedMoment(ElapsedSeconds);
        }

        private void ShowPlayedMoment(double ElapsedSeconds)
        {
            int BlowIndex = Schedule.GetIndexAt(PlayedSeconds);
            ScheduledBlow PlayedBlow = Schedule.ListBlow[BlowIndex];
            if (BlowIndex != ShownIndex)
            {
                ShownIndex = BlowIndex;
                Preview.ShowMotion(PlayedBlow.Motion);
                Preview.ShowArc(PlayedBlow.Blow.ArcDegrees, AttackWeapon);
            }

            double ShownSeconds = Math.Min(PlayedSeconds, Schedule.GetLength());
            Timeline.ShowSeconds(ShownSeconds);
            Preview.ShowMoment(PlayedBlow.GetClipSeconds(PlayedSeconds), ElapsedSeconds);
            lblSeconds.Text = ShownSeconds.ToString("0.00") + " s";
        }

        private void SetPlaying(bool IsPlaying)
        {
            this.IsPlaying = IsPlaying;
            if (IsPlaying)
            {
                btnPlay.Text = "Pause";
                return;
            }

            btnPlay.Text = "Play";
            PlayedSeconds = Math.Min(PlayedSeconds, Schedule.GetLength());
        }

        private void btnPlay_Click(object sender, EventArgs e)
        {
            SetPlaying(!IsPlaying);
        }

        private void btnPreviousFrame_Click(object sender, EventArgs e)
        {
            MoveByFrames(-1);
        }

        private void btnNextFrame_Click(object sender, EventArgs e)
        {
            MoveByFrames(1);
        }

        private void MoveByFrames(int FrameCount)
        {
            SetPlaying(false);
            PlayedSeconds = Math.Clamp(PlayedSeconds + FrameCount * FrameSeconds, 0d, Schedule.GetLength());
        }

        private void Timeline_SecondsPicked(object sender, EventArgs e)
        {
            SetPlaying(false);
            PlayedSeconds = Timeline.ShownSeconds;
            int PickedIndex = Schedule.GetIndexAt(PlayedSeconds);
            if (PickedIndex != SelectedIndex)
            {
                SelectBlow(PickedIndex);
            }
        }

        // The blow starts where its animation is, and the chain gets shorter by what goes.
        private void btnStart_Click(object sender, EventArgs e)
        {
            ScheduledBlow PlayedBlow = Schedule.ListBlow[Schedule.GetIndexAt(PlayedSeconds)];
            double StartSeconds = Math.Min(PlayedBlow.GetClipSeconds(PlayedSeconds), PlayedBlow.Motion.ContactSeconds * ActionFighter.LatestStartShare);
            PlayedBlow.Blow.StartSeconds = Convert.ToSingle(Math.Round(StartSeconds, 2));
            PlayedSeconds = PlayedBlow.FirstSecond;
            SelectedIndex = Schedule.GetIndexAt(PlayedSeconds);
            pgTechnique.Refresh();
            ShowChain();
            pgBlow.Refresh();
        }

        // A copy of the blow that is shown, after it. A chain without any starts with those it was making.
        private void btnAdd_Click(object sender, EventArgs e)
        {
            BlowChain OwnChain = GetOwnChain(cboChain.SelectedIndex);
            if (OwnChain.Count == 0)
            {
                foreach (ScheduledBlow MadeBlow in Schedule.ListBlow)
                {
                    OwnChain.Add(CopyBlow(MadeBlow.Blow));
                }
            }
            else
            {
                OwnChain.Insert(SelectedIndex + 1, CopyBlow(OwnChain[SelectedIndex]));
                SelectedIndex++;
            }

            pgTechnique.Refresh();
            ShowChain();
        }

        private ChainedBlow CopyBlow(ChainedBlow CopiedBlow)
        {
            ChainedBlow NewBlow = new ChainedBlow(GetShownGestureName(CopiedBlow));
            NewBlow.StartSeconds = CopiedBlow.StartSeconds;
            NewBlow.RecoverySeconds = CopiedBlow.RecoverySeconds;
            NewBlow.ArcDegrees = CopiedBlow.ArcDegrees;
            return NewBlow;
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            GetOwnChain(cboChain.SelectedIndex).RemoveAt(SelectedIndex);
            pgTechnique.Refresh();
            ShowChain();
        }

        private void btnEarlier_Click(object sender, EventArgs e)
        {
            MoveBlow(-1);
        }

        private void btnLater_Click(object sender, EventArgs e)
        {
            MoveBlow(1);
        }

        private void MoveBlow(int Places)
        {
            BlowChain OwnChain = GetOwnChain(cboChain.SelectedIndex);
            int NewIndex = SelectedIndex + Places;
            if (NewIndex < 0 || NewIndex >= OwnChain.Count)
            {
                return;
            }

            ChainedBlow MovedBlow = OwnChain[SelectedIndex];
            OwnChain.RemoveAt(SelectedIndex);
            OwnChain.Insert(NewIndex, MovedBlow);
            SelectedIndex = NewIndex;
            pgTechnique.Refresh();
            ShowChain();
        }

        private void WeaponTechniqueEditor_FormClosing(object sender, FormClosingEventArgs e)
        {
            tmrFrame.Stop();
        }
    }
}
