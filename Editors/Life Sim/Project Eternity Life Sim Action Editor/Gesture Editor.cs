using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class GestureEditor : BaseEditor
    {
        private const string UsualBodyName = "Vampire Slayer";
        private const string WeaponFolder = "Content/Life Sim/Weapons";
        private const string BaseWeaponFolder = "Base - ";
        private const float FrameSeconds = 1f / 60f;
        // How long the last pose stays before the motion starts again.
        private const float RestSeconds = .4f;

        // In the order of the list of hands.
        private static readonly string[] ArrayHandsName = new string[] { "Unarmed", "One Handed", "Two Handed" };
        private static readonly string[] ArrayUsualWeaponPath = new string[]
        {
            string.Empty, "Pathfinder 2e/Base - Martial/Longsword [AoN 386]", "Pathfinder 2e/Base - Martial/Greataxe [AoN 376]",
        };
        private static readonly float[] ArraySpeed = new float[] { 1f, .5f, .25f, .1f };

        private readonly Stopwatch FrameWatch;
        private Gesture EditedGesture;
        private bool IsPlaying;
        private float PlayedSeconds;

        public GestureEditor()
        {
            InitializeComponent();
            FrameWatch = new Stopwatch();
        }

        public GestureEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            string GestureName = Path.ChangeExtension(Path.GetRelativePath(Gesture.ContentFolder, FilePath), null);
            if (!File.Exists(FilePath))
            {
                EditedGesture = new Gesture(GestureName);
                SaveItem(FilePath, GestureName);
            }
            else
            {
                EditedGesture = Gesture.Load(GestureName);
            }

            Text = GestureName + " - Gesture Editor";
            pgGesture.SelectedObject = EditedGesture;
            pgGesture.ExpandAllGridItems();
            cboSpeed.SelectedIndex = 0;
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimGestures }, "Life Sim/Gestures/", new string[] { Gesture.FileExtension }, typeof(GestureEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS);
            EditedGesture.Write(BW);
            Text = ItemName + " - Gesture Editor";
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }

        // The preview needs its window, and the rules of the game for its characters.
        private void GestureEditor_Shown(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            LifeSimCharacterParams.Init();
            foreach (string BodyName in GesturePreviewControl.GetBodyNames())
            {
                cboBody.Items.Add(BodyName);
            }

            cboBody.SelectedItem = UsualBodyName;
            cboHands.SelectedIndex = GetFirstHands();
            cboTarget.SelectedIndex = 1;
            IsPlaying = true;
            FrameWatch.Restart();
            tmrFrame.Start();
        }

        // The first hands the gesture has an animation for.
        private int GetFirstHands()
        {
            GestureMotion[] ArrayMotion = new GestureMotion[] { EditedGesture.Unarmed, EditedGesture.OneHanded, EditedGesture.TwoHanded };
            for (int M = 0; M < ArrayMotion.Length; M++)
            {
                if (ArrayMotion[M].HasClip())
                {
                    return M;
                }
            }

            return 0;
        }

        private GestureMotion GetShownMotion()
        {
            return EditedGesture.GetMotion(ArrayHandsName[cboHands.SelectedIndex]);
        }

        private void cboBody_SelectedIndexChanged(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            Preview.ShowBody(cboBody.Text);
            if (cboHands.SelectedIndex >= 0)
            {
                ShowMotion();
            }
        }

        private void cboHands_SelectedIndexChanged(object sender, EventArgs e)
        {
            Cursor.Current = Cursors.WaitCursor;
            Preview.ShowWeapon(GetUsualWeapon());
            PlayedSeconds = GetShownMotion().StartSeconds;
            ShowMotion();
        }

        // A weapon that is shot or reloaded with the gesture, when there is one. Null for empty hands.
        private Weapon GetUsualWeapon()
        {
            string HandsName = ArrayHandsName[cboHands.SelectedIndex];
            if (IsUsedToShoot())
            {
                foreach (string WeaponPath in Directory.EnumerateFiles(WeaponFolder, "*.pew", SearchOption.AllDirectories))
                {
                    // The others are made from these.
                    if (!WeaponPath.Contains(BaseWeaponFolder))
                    {
                        continue;
                    }

                    Weapon ShotWeapon = new Weapon(GetWeaponName(WeaponPath), null);
                    WeaponTechnique Technique = ShotWeapon.GetShotTechnique();
                    if (ShotWeapon.WeaponType == Weapon.WeaponTypes.Range && Shoots(Technique) && Technique.GetShotHandsName(ShotWeapon) == HandsName)
                    {
                        return ShotWeapon;
                    }
                }
            }

            string UsualWeaponPath = ArrayUsualWeaponPath[cboHands.SelectedIndex];
            if (UsualWeaponPath.Length == 0)
            {
                return null;
            }

            return new Weapon(UsualWeaponPath, null);
        }

        private bool IsUsedToShoot()
        {
            foreach (string TechniqueName in WeaponTechniqueNameConverter.GetNames())
            {
                if (Shoots(WeaponTechnique.Get(TechniqueName)))
                {
                    return true;
                }
            }

            return false;
        }

        // Standing or on the ground.
        private bool Shoots(WeaponTechnique Technique)
        {
            if (Technique.Shot.ThrowsWeapon)
            {
                return false;
            }

            foreach (bool IsOnGround in new bool[] { false, true })
            {
                if (Technique.Shot.GetGestureName(IsOnGround) == EditedGesture.Name || Technique.Shot.GetReloadGestureName(IsOnGround) == EditedGesture.Name)
                {
                    return true;
                }
            }

            return false;
        }

        private void btnWeapon_Click(object sender, EventArgs e)
        {
            List<string> ListWeaponPath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimWeapons, "Weapon to show", false);
            if (ListWeaponPath != null && ListWeaponPath.Count > 0 && ListWeaponPath[0] != null)
            {
                Preview.ShowWeapon(new Weapon(GetWeaponName(ListWeaponPath[0]), null));
            }
        }

        private static string GetWeaponName(string WeaponPath)
        {
            return Path.ChangeExtension(Path.GetRelativePath(WeaponFolder, WeaponPath), null);
        }

        private void cboTarget_SelectedIndexChanged(object sender, EventArgs e)
        {
            Preview.TargetPose = Enum.GetValues<GesturePreviewControl.TargetPoses>()[cboTarget.SelectedIndex];
        }

        private void pgGesture_PropertyValueChanged(object sender, PropertyValueChangedEventArgs e)
        {
            ShowMotion();
        }

        private void ShowMotion()
        {
            GestureMotion ShownMotion = GetShownMotion();
            Preview.ShowMotion(ShownMotion);
            Timeline.ShowMoments(Preview.GetMotionSeconds(), ShownMotion.StartSeconds, ShownMotion.ContactSeconds, ShownMotion.EndSeconds);
            bool KnowsMotion = Preview.KnowsMotion();
            gbMoments.Enabled = KnowsMotion;
            if (!ShownMotion.HasClip())
            {
                lblMotion.Text = "Choose an animation on the left.";
            }
            else if (!KnowsMotion)
            {
                lblMotion.Text = "This body doesn't have " + ShownMotion.ClipName + ".";
            }
            else
            {
                lblMotion.Text = ShownMotion.ClipName;
            }
        }

        private void tmrFrame_Tick(object sender, EventArgs e)
        {
            double ElapsedSeconds = FrameWatch.Elapsed.TotalSeconds;
            FrameWatch.Restart();
            if (IsPlaying)
            {
                PlayedSeconds += Convert.ToSingle(ElapsedSeconds) * ArraySpeed[cboSpeed.SelectedIndex];
                if (PlayedSeconds > Timeline.GetShownEnd() + RestSeconds * ArraySpeed[cboSpeed.SelectedIndex])
                {
                    PlayedSeconds = Timeline.StartSeconds;
                }
            }

            ShowPlayedMoment(ElapsedSeconds);
        }

        private void ShowPlayedMoment(double ElapsedSeconds)
        {
            float ShownSeconds = Math.Min(PlayedSeconds, Timeline.GetShownEnd());
            if (!IsPlaying)
            {
                // Out of the gesture, the animation can still be looked at.
                ShownSeconds = PlayedSeconds;
            }

            Timeline.ShowSeconds(ShownSeconds);
            Preview.ShowMoment(ShownSeconds, ElapsedSeconds);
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
            PlayedSeconds = Math.Min(PlayedSeconds, Preview.GetMotionSeconds());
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
            PlayedSeconds = Math.Clamp(PlayedSeconds + FrameCount * FrameSeconds, 0f, Preview.GetMotionSeconds());
        }

        private void Timeline_SecondsPicked(object sender, EventArgs e)
        {
            SetPlaying(false);
            PlayedSeconds = Timeline.ShownSeconds;
        }

        private void Timeline_MomentMoved(object sender, EventArgs e)
        {
            GestureMotion ShownMotion = GetShownMotion();
            ShownMotion.StartSeconds = Timeline.StartSeconds;
            ShownMotion.ContactSeconds = Timeline.ContactSeconds;
            ShownMotion.EndSeconds = Timeline.EndSeconds;
            pgGesture.Refresh();
            Timeline.ShowMoments(Preview.GetMotionSeconds(), ShownMotion.StartSeconds, ShownMotion.ContactSeconds, ShownMotion.EndSeconds);
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            Timeline.MarkStart();
        }

        private void btnContact_Click(object sender, EventArgs e)
        {
            Timeline.MarkContact();
        }

        private void btnEnd_Click(object sender, EventArgs e)
        {
            Timeline.MarkEnd();
        }

        private void GestureEditor_FormClosing(object sender, FormClosingEventArgs e)
        {
            tmrFrame.Stop();
        }
    }
}
