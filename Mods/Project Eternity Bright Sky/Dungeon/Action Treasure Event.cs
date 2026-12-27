using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// DNG_EVENT_TREASURE_BOX, program 1100 of d01_1.stb: a treasure box used by the character, told in the script's frames (30 a second) with the
    /// floor paused. A mimic comes out as a monster; a lock asks for the key or gives way with its trap, a trap asks which it is; then the box
    /// opens before the camera and gives its item, or the clown comes out with two boxes to choose from. The screen does what the event asks
    /// (Request) to the character, the bag and the floor.
    /// </summary>
    public class ActionTreasureEvent
    {
        public enum Steps
        {
            None, MimicText, MimicAsk, LockedAsk, HelperText, ChooseKey, TrapAsk, DisarmText, TrapText, OpenWait, Mimic, Box, BoxText, Clown, ClownGreeting,
            ClownOffer, ClownChoice, ClownReveal, EndWait
        }

        public enum Requests { None, ChooseKey, Poison, BreakWeapons, WearWeapons, Explosion, SpawnMimic, GiveItem, End }

        /// <summary>
        /// The script's messages of d01_1.mes; the window's places (func_870c's 5 and 8).
        /// </summary>
        private const int TrapAskMessage = 2200;
        private const int ExplosionMessage = 2211;
        private const int WeaponMessage = 2212;
        private const int DisarmMessage = 2213;
        private const int PoisonMaxMessage = 2215;
        private const int PoisonMonicaMessage = 2216;
        private const int LockedMessage = 2220;
        private const int ClownGreetingMessage = 2230;
        private const int ClownOfferMessage = 2231;
        private const int ClownChoiceMessage = 2232;
        private const int EmptyMessage = 2240;
        private static readonly Vector2 MiddleAnchor = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 BottomAnchor = new Vector2(0.5f, 0.83f);

        /// <summary>
        /// The texts the script holds itself (_MES_MAKE): the helpers Donny (4) opens locks and Erik (9) smells mimics.
        /// </summary>
        private const int AllyLockOpener = 4;
        private const string MimicWarningText = "Huh? Hold on! I smell something funny!\n　　　Be careful! I think it's a Mimic.";
        private const string MimicAskText = "You still wanna open it?\nYes.\nNo.";
        private const string LockedHelperText = "The treasure chest seems to be locked.\nHave Donny open it.\nForce it open.\nGive up on it.";
        private const string HelperOpenText = "Alright! Leave it to me!";
        private const string FullBagText = "You found [\u0001],\nbut you didn't have any room left.";
        private const string ClownFullBagText = "You received [\u0001],\nbut you didn't have any room left.";

        /// <summary>
        /// sysmes.mes: the item got, one or several (func_cc8c).
        /// </summary>
        private const int ItemGotMessage = 10;
        private const int ItemsGotMessage = 11;

        /// <summary>
        /// The choices counted from 0 and the one the cursor starts on.
        /// </summary>
        private const int LockedChoiceCount = 3;
        private const int LockedKeyChoice = 0;
        private const int LockedForceChoice = 1;
        private const int LockedNeverChoice = 2;
        private const int TrapChoiceCount = 4;
        private const int TrapNeverChoice = 3;
        private const int MimicChoiceCount = 2;
        private const int MimicYesChoice = 0;
        private const int MimicNoChoice = 1;
        private const int ClownChoiceCount = 2;

        private const int SystemSoundDecide = 1;
        private const int SystemSoundCancel = 5;
        private const int SystemSoundCursor = 0;
        private const int SystemSoundItem = 18;
        private const int SystemSoundTrap = 24;

        private const int OpenCrossfade = 30;
        private const int MimicCrossfade = 15;
        private const int EndCrossfade = 10;
        private const float StatusBarSpeed = 1f / 6f;

        /// <summary>
        /// The camera before the box (_CMRS_SET_POS, _CMRS_SET_REF and _CMRS_MOVE), then before the clown (_CMRS_MOVE2).
        /// </summary>
        private static readonly Vector3 CameraStart = new Vector3(0f, 29f, 57f);
        private static readonly Vector3 CameraStartTarget = new Vector3(0f, 10f, 0f);
        private static readonly Vector3 CameraEnd = new Vector3(0f, 22.27f, 41f);
        private static readonly Vector3 CameraEndTarget = new Vector3(0f, 14.27f, 0f);
        private static readonly Vector3 ClownRiseCamera = new Vector3(0.14f, 22.84f, 83.75f);
        private static readonly Vector3 ClownRiseTarget = new Vector3(0f, 60f, 0f);
        private static readonly Vector3 ClownCamera = new Vector3(0.21f, 18.87f, 93f);
        private static readonly Vector3 ClownTarget = new Vector3(0f, 36f, 0f);
        private const int CameraFrames = 80;
        private const int ClownCameraDelay = 4;
        private const int ClownRiseFrames = 16;
        private const int ClownFallFrames = 20;

        /// <summary>
        /// The mimic: 出現 from the 16th frame, a monster of the floor 37 frames later.
        /// </summary>
        private const string MimicShutMotion = "閉め";
        private const string MimicOutMotion = "出現";
        private const int MimicOutFrame = 16;
        private const int MimicEndFrame = 53;

        /// <summary>
        /// func_14768: the lid lifts by 0.01 a frame for 6 frames, creaks and falls from 0.06 by 0.004 for 5.
        /// </summary>
        private const int ShakeFrame = 16;
        private const int ShakeFallFrame = 22;
        private const int ShakeEndFrame = 27;
        private const float ShakeRise = 0.01f;
        private const float ShakeTop = 0.06f;
        private const float ShakeFall = 0.004f;

        /// <summary>
        /// func_14b0c opens the lid from 0.04 by 0.13 for 11 frames, then func_14d0c bounces it: frames, first step and what each step adds.
        /// </summary>
        private const int LidFrames = 11;
        private const float LidStart = 0.04f;
        private const float LidSpeed = 0.13f;
        private const int LidBounceFrames = 38;
        private static readonly int[] ArrayBounceFrames = { 10, 7, 9, 7, 5 };
        private static readonly float[] ArrayBounceStep = { 0.18f, -0.06f, 0.005f, -0.03f, 0.01f };
        private static readonly float[] ArrayBounceStepChange = { 0f, 0.008f, 0.01f, 0.005f, 0.01f };

        /// <summary>
        /// func_15650: the light from the 33rd frame, the lid from the 39th, the item from the 50th; the item fades in by a tenth a frame and after
        /// 4 frames jumps to 17 over the box three times.
        /// </summary>
        private const string ItemGetMotion = "ゲット";
        private const int LightFrame = 33;
        private const int BoxLidFrame = 39;
        private const int ItemFrame = BoxLidFrame + LidFrames;
        private const int BoxTextFrame = ItemFrame + LidBounceFrames;
        private const float ItemFade = 0.1f;
        private const int ItemJumpDelay = 4;
        private const float ItemStartHeight = -2.5f;
        private const float ItemEndHeight = 17f;
        private static readonly float[] ArrayJumpGravity = { -0.3f, -0.4f, -0.2f };
        private static readonly int[] ArrayJumpFrames = { 20, 8, 5 };

        /// <summary>
        /// func_140d8 and func_14368: MenuAdjustPolygonScale's size of the item over the box, halved unless it is a melee weapon, and of the clown's.
        /// </summary>
        private const float ItemSize = 6f;
        private const float ClownItemSize = 4f;
        private const float SmallItemRate = 0.5f;

        /// <summary>
        /// func_16b8c: the lid from the 33rd frame, the clown and its smoke from the 44th, its hands' smoke 11 frames after the lid's bounce, their
        /// boxes 9 frames later (0.08 a frame) and the greeting 11 frames after.
        /// </summary>
        private const string ClownOutMotion = "出現";
        private const string ClownStandMotion = "立ち";
        private const string ClownShowMotion = "中身公開";
        private const string ClownBigMotion = "大きい宝箱";
        private const string ClownBigLoopMotion = "大きい宝箱Ｌ";
        private const string ClownSmallMotion = "小さい宝箱";
        private const string ClownSmallLoopMotion = "小さい宝箱Ｌ";
        private const string ClownSmokeMotion = "宝箱ピエロ出現";
        private const string ClownRightSmokeMotion = "宝箱発生（右手）";
        private const string ClownLeftSmokeMotion = "宝箱出現（左手）";
        private const string ClownRightHand = "s_pre";
        private const string ClownLeftHand = "b_pre";
        private const float ClownScale = 1.35f;
        private const int ClownLidFrame = 33;
        private const int ClownFrame = ClownLidFrame + LidFrames;
        private const int HandSmokeFrame = ClownFrame + LidBounceFrames + 11;
        private const int HandBoxFrame = HandSmokeFrame + 9;
        private const int GreetingFrame = HandBoxFrame + 11;
        private const float HandBoxFadeIn = 0.08f;

        /// <summary>
        /// The clown shows what the boxes held: they fade by 0.04 a frame from the 11th frame.
        /// </summary>
        private const int RevealFrame = 11;
        private const int RevealSecondSoundFrame = 72;
        private const int RevealLastSoundFrame = 79;
        private const float HandBoxFadeOut = 0.04f;

        private const int ClownSoundPop = 0;
        private const int ClownSoundSmoke = 1;
        private const int ClownSoundHands = 2;
        private const int ClownSoundOffer = 3;
        private const int ClownSoundReveal = 4;
        private const int ClownSoundRevealBoxes = 5;
        private const int ClownSoundEnd = 6;
        private const int ClownSoundChosen = 7;

        private readonly ActionTreasureBoxes Boxes;
        private readonly ActionSounds Sounds;
        private readonly Random TreasureRandom;
        private readonly ActionEventCamera SceneCamera;
        private readonly List<string> ListClownMotion;
        private readonly List<int> ListClownMotionFlags;

        private ActionCommandWindow Window;
        private ActionStatusBoard StatusBoard;
        private MenuMessageBank Messages;
        private MenuMessageBank SystemMessages;
        private DarkCloud2ItemTable ItemTable;
        private string SystemBank;
        public string BaseBank;
        private int OpenSound;

        private CharacterModel LightModel;
        private CharacterModel ClownModel;
        private CharacterModel ClownSmokeModel;
        private CharacterModel LeftSmokeModel;
        private CharacterModel RightSmokeModel;
        private CharacterModel LeftBoxModel;
        private CharacterModel RightBoxModel;
        private ActionMotion LightMotion;
        private ActionMotion ClownMotion;
        private ActionMotion ClownSmoke;
        private ActionMotion LeftSmoke;
        private ActionMotion RightSmoke;

        private int Frame;
        private int AllyNumber;
        private bool IsMaxPoisoned;
        private bool IsOpenAfterText;
        private Requests TrapRequest;
        private float ItemAlpha;
        private float ItemHeight;
        private float HandBoxAlpha;
        private bool IsLeftChosen;
        private float LidStep;

        public Steps Step;
        public ActionTreasureBox Box;

        /// <summary>
        /// The models of the box's items, or null: the first one's of a plain box, both of the clown's; the mimic's with its motions.
        /// </summary>
        public CharacterModel FirstItemModel;
        public CharacterModel SecondItemModel;
        public CharacterModel MimicModel;
        public ActionMotion MimicMotion;

        /// <summary>
        /// What the screen must do now, and the item and count of GiveItem.
        /// </summary>
        public Requests Request;
        public int GivenItem;
        public int GivenCount;

        /// <summary>
        /// _SET_CROSSFADE: the frames of the crossfade the event asks for (the screen sets it back to 0), which needs the screen as it was drawn
        /// last without the event's window: the event waits while IsPictureNeeded.
        /// </summary>
        public int CrossfadeFrames;
        public bool IsPictureNeeded;

        /// <summary>
        /// The box before the event's camera: the characters are out of sight.
        /// </summary>
        public bool IsScene
        {
            get
            {
                return Step == Steps.Mimic || Step == Steps.Box || Step == Steps.BoxText || Step == Steps.Clown || Step == Steps.ClownGreeting
                    || Step == Steps.ClownOffer || Step == Steps.ClownChoice || Step == Steps.ClownReveal || Step == Steps.EndWait;
            }
        }

        public ActionTreasureEvent(ActionTreasureBoxes Boxes, ActionSounds Sounds, Random TreasureRandom)
        {
            this.Boxes = Boxes;
            this.Sounds = Sounds;
            this.TreasureRandom = TreasureRandom;
            SceneCamera = new ActionEventCamera();
            ListClownMotion = new List<string>();
            ListClownMotionFlags = new List<int>();
            Step = Steps.None;
        }

        /// <summary>
        /// The window and the gauges of the player who opens the box.
        /// </summary>
        public void SetSeat(ActionCommandWindow NewWindow, ActionStatusBoard NewStatusBoard)
        {
            Window = NewWindow;
            StatusBoard = NewStatusBoard;
        }

        /// <summary>
        /// What the event shows and plays through, once the screen loaded it. OpenSound is the dungeon's sound of its base bank (func_1446c).
        /// </summary>
        public void SetInterface(ActionCommandWindow Window, ActionStatusBoard StatusBoard, MenuMessageBank Messages, MenuMessageBank SystemMessages,
            DarkCloud2ItemTable ItemTable, string SystemBank, int OpenSound)
        {
            this.Window = Window;
            this.StatusBoard = StatusBoard;
            this.Messages = Messages;
            this.SystemMessages = SystemMessages;
            this.ItemTable = ItemTable;
            this.SystemBank = SystemBank;
            this.OpenSound = OpenSound;
        }

        public void SetLight(CharacterModel LightModel, ActionMotion LightMotion)
        {
            this.LightModel = LightModel;
            this.LightMotion = LightMotion;
        }

        public void SetClown(CharacterModel ClownModel, ActionMotion ClownMotion, CharacterModel ClownSmokeModel, ActionMotion ClownSmoke)
        {
            this.ClownModel = ClownModel;
            this.ClownMotion = ClownMotion;
            this.ClownSmokeModel = ClownSmokeModel;
            this.ClownSmoke = ClownSmoke;
        }

        public void SetClownHands(CharacterModel LeftBoxModel, CharacterModel LeftSmokeModel, ActionMotion LeftSmoke, CharacterModel RightBoxModel,
            CharacterModel RightSmokeModel, ActionMotion RightSmoke)
        {
            this.LeftBoxModel = LeftBoxModel;
            this.LeftSmokeModel = LeftSmokeModel;
            this.LeftSmoke = LeftSmoke;
            this.RightBoxModel = RightBoxModel;
            this.RightSmokeModel = RightSmokeModel;
            this.RightSmoke = RightSmoke;
        }

        /// <summary>
        /// The event starts on a box. The helper on the floor is AllyNumber; IsMaxActive tells Max and his ridepod from Monica.
        /// </summary>
        public void Start(ActionTreasureBox Box, int AllyNumber, bool IsMaxActive)
        {
            this.Box = Box;
            this.AllyNumber = AllyNumber;
            IsMaxPoisoned = IsMaxActive;
            IsOpenAfterText = false;
            TrapRequest = Requests.None;
            Request = Requests.None;
            CrossfadeFrames = 0;
            Frame = 0;

            if ((Box.Flags & ActionTreasureBox.FlagMimic) != 0)
            {
                if (AllyNumber == PartyBag.AllyGateKeySeeker)
                {
                    ShowText(Steps.MimicText, MimicWarningText, MiddleAnchor);
                }
                else
                {
                    WaitPicture(Steps.OpenWait);
                }
            }
            else if ((Box.Flags & ActionTreasureBox.FlagLocked) != 0)
            {
                Step = Steps.LockedAsk;
                string AskText = Messages.GetText(LockedMessage);
                if (AllyNumber == AllyLockOpener)
                {
                    AskText = LockedHelperText;
                }

                Window.OpenChoice(AskText, 1, LockedChoiceCount, LockedNeverChoice, MiddleAnchor, true);
            }
            else if ((Box.Flags & ActionTreasureBox.FlagTrapped) != 0)
            {
                Step = Steps.TrapAsk;
                Window.OpenChoice(Messages.GetText(TrapAskMessage), 1, TrapChoiceCount, TrapNeverChoice, MiddleAnchor, true);
            }
            else
            {
                WaitPicture(Steps.OpenWait);
            }
        }

        private void ShowText(Steps TextStep, string Text, Vector2 Anchor)
        {
            Step = TextStep;
            Window.OpenNotice(Text, Anchor);
        }

        private void WaitPicture(Steps WaitStep)
        {
            Step = WaitStep;
            IsPictureNeeded = true;
        }

        /// <summary>
        /// What the button did to the event's window this update.
        /// </summary>
        public void UseWindow(ActionCommandWindow.WindowResults Result)
        {
            if (Result == ActionCommandWindow.WindowResults.None)
            {
                return;
            }

            if (Result == ActionCommandWindow.WindowResults.Cursor)
            {
                Sounds.Play(SystemBank, SystemSoundCursor);
                return;
            }

            bool IsCancelled = Result == ActionCommandWindow.WindowResults.Cancelled;
            if (IsCancelled)
            {
                Sounds.Play(SystemBank, SystemSoundCancel);
            }
            else if (Result == ActionCommandWindow.WindowResults.Chosen)
            {
                Sounds.Play(SystemBank, SystemSoundDecide);
            }

            switch (Step)
            {
                case Steps.MimicText:
                    Step = Steps.MimicAsk;
                    Window.OpenChoice(MimicAskText, 1, MimicChoiceCount, MimicNoChoice, MiddleAnchor, true);
                    break;

                case Steps.MimicAsk:
                    if (!IsCancelled && Window.Cursor == MimicYesChoice)
                    {
                        WaitPicture(Steps.OpenWait);
                    }
                    else
                    {
                        End();
                    }

                    break;

                case Steps.LockedAsk:
                    ChooseLocked(IsCancelled);
                    break;

                case Steps.TrapAsk:
                    ChooseTrap(IsCancelled);
                    break;

                case Steps.HelperText:
                case Steps.DisarmText:
                    WaitPicture(Steps.OpenWait);
                    break;

                case Steps.TrapText:
                    EndTrapText();
                    break;

                case Steps.BoxText:
                    WaitPicture(Steps.EndWait);
                    break;

                case Steps.ClownGreeting:
                    ShowText(Steps.ClownOffer, Messages.GetText(ClownOfferMessage), MiddleAnchor);
                    break;

                case Steps.ClownOffer:
                    Sounds.Play(BrightSky2Content.ClownSoundBank, ClownSoundOffer);
                    Step = Steps.ClownChoice;
                    Window.OpenChoice(Messages.GetText(ClownChoiceMessage), 0, ClownChoiceCount, 0, BottomAnchor, false);
                    break;

                case Steps.ClownChoice:
                    StartReveal();
                    break;
            }
        }

        /// <summary>
        /// func_19574: the helper or the key opens the lock; forced, the box opens with its trap, or explodes.
        /// </summary>
        private void ChooseLocked(bool IsCancelled)
        {
            if (IsCancelled || Window.Cursor == LockedNeverChoice)
            {
                End();
                return;
            }

            if (Window.Cursor == LockedKeyChoice)
            {
                if (AllyNumber == AllyLockOpener)
                {
                    ShowText(Steps.HelperText, HelperOpenText, MiddleAnchor);
                }
                else
                {
                    Step = Steps.ChooseKey;
                    Request = Requests.ChooseKey;
                }

                return;
            }

            StartTrap(Requests.BreakWeapons);
            IsOpenAfterText = TrapRequest != Requests.Explosion;
        }

        /// <summary>
        /// The item board closed: the key opens the box, anything else leaves it.
        /// </summary>
        public void EndKeyChoice(bool IsKeyUsed)
        {
            if (IsKeyUsed)
            {
                WaitPicture(Steps.OpenWait);
            }
            else
            {
                End();
            }
        }

        /// <summary>
        /// func_1a40c: the trap named right is taken off and the box opens; named wrong it goes off and the box stays shut.
        /// </summary>
        private void ChooseTrap(bool IsCancelled)
        {
            if (IsCancelled || Window.Cursor == TrapNeverChoice)
            {
                End();
                return;
            }

            if ((Box.Flags & (ActionTreasureBox.FlagPoison << Window.Cursor)) != 0)
            {
                ShowText(Steps.DisarmText, Messages.GetText(DisarmMessage), MiddleAnchor);
                return;
            }

            StartTrap(Requests.WearWeapons);
            IsOpenAfterText = false;
            if (TrapRequest == Requests.WearWeapons)
            {
                Request = TrapRequest;
                TrapRequest = Requests.None;
            }
        }

        /// <summary>
        /// The box's trap goes off: its text, then what it does once the text is read.
        /// </summary>
        private void StartTrap(Requests WeaponRequest)
        {
            Sounds.Play(SystemBank, SystemSoundTrap);
            int TrapMessage = WeaponMessage;
            TrapRequest = WeaponRequest;
            if ((Box.Flags & ActionTreasureBox.FlagPoison) != 0)
            {
                TrapRequest = Requests.Poison;
                TrapMessage = PoisonMonicaMessage;
                if (IsMaxPoisoned)
                {
                    TrapMessage = PoisonMaxMessage;
                }
            }
            else if ((Box.Flags & ActionTreasureBox.FlagExplosion) != 0)
            {
                TrapRequest = Requests.Explosion;
                TrapMessage = ExplosionMessage;
            }

            ShowText(Steps.TrapText, Messages.GetText(TrapMessage), MiddleAnchor);
        }

        private void EndTrapText()
        {
            Request = TrapRequest;
            TrapRequest = Requests.None;
            if (IsOpenAfterText)
            {
                WaitPicture(Steps.OpenWait);
                return;
            }

            Step = Steps.None;
        }

        private void End()
        {
            Step = Steps.None;
            Request = Requests.End;
        }

        /// <summary>
        /// One tick of the event's models.
        /// </summary>
        public void StepMotions()
        {
            if (!IsScene)
            {
                return;
            }

            DriveMotion(MimicMotion);
            DriveMotion(LightMotion);
            DriveMotion(ClownMotion);
            DriveMotion(ClownSmoke);
            DriveMotion(LeftSmoke);
            DriveMotion(RightSmoke);
            if (ClownMotion != null && ListClownMotion.Count > 0 && ClownMotion.Status != ActionMotion.StatusBlend && ClownMotion.CheckMotionEnd())
            {
                ClownMotion.SetMotion(ListClownMotion[0], ListClownMotionFlags[0]);
                ListClownMotion.RemoveAt(0);
                ListClownMotionFlags.RemoveAt(0);
            }
        }

        private static void DriveMotion(ActionMotion ActiveMotion)
        {
            if (ActiveMotion != null)
            {
                ActiveMotion.NormalDrive();
            }
        }

        private static void StartMotion(ActionMotion ActiveMotion, string MotionName, int Flags)
        {
            if (ActiveMotion != null)
            {
                ActiveMotion.SetMotion(MotionName, Flags);
            }
        }

        /// <summary>
        /// One of the script's frames (WAIT).
        /// </summary>
        public void StepFrame()
        {
            switch (Step)
            {
                case Steps.OpenWait:
                    if (!IsPictureNeeded)
                    {
                        StartScene();
                    }

                    break;

                case Steps.EndWait:
                    if (!IsPictureNeeded)
                    {
                        Box.LidOpen = 1f;
                        CrossfadeFrames = EndCrossfade;
                        StatusBoard.SetStatusBar(true, StatusBarSpeed);
                        End();
                    }

                    break;

                case Steps.Mimic:
                    StepMimic();
                    break;

                case Steps.Box:
                    StepBox();
                    break;

                case Steps.Clown:
                    StepClown();
                    break;

                case Steps.ClownReveal:
                    StepReveal();
                    break;
            }

            if (IsScene)
            {
                SceneCamera.Step();
            }
        }

        private void StartScene()
        {
            Frame = 0;
            SceneCamera.Clear();
            SceneCamera.Position = CameraStart;
            SceneCamera.Target = CameraStartTarget;
            SceneCamera.AddMove(new ActionEventCameraMove(ActionEventCameraMove.Kinds.Linear, CameraEnd, CameraEndTarget, CameraFrames));
            ListClownMotion.Clear();
            ListClownMotionFlags.Clear();
            if ((Box.Flags & ActionTreasureBox.FlagMimic) != 0)
            {
                Step = Steps.Mimic;
                CrossfadeFrames = MimicCrossfade;
                Boxes.Remove(Box);
                StartMotion(MimicMotion, MimicShutMotion, ActionMotion.Restart);
                return;
            }

            CrossfadeFrames = OpenCrossfade;
            StatusBoard.SetStatusBar(false, StatusBarSpeed);
            Box.State = ActionTreasureBox.States.Opened;
            Box.LidOpen = 0f;
            ItemAlpha = 0f;
            ItemHeight = ItemStartHeight;
            HandBoxAlpha = 0f;
            if ((Box.Flags & ActionTreasureBox.FlagTwoItems) != 0)
            {
                Step = Steps.Clown;
            }
            else
            {
                Step = Steps.Box;
            }
        }

        private void StepMimic()
        {
            if (Frame == MimicOutFrame)
            {
                StartMotion(MimicMotion, MimicOutMotion, ActionMotion.Restart | ActionMotion.Hold);
            }

            ++Frame;
            if (Frame > MimicEndFrame)
            {
                Step = Steps.None;
                Request = Requests.SpawnMimic;
            }
        }

        /// <summary>
        /// func_14768's shake, then the lid opening from FirstFrame and its bounce.
        /// </summary>
        private void StepLid(int FirstFrame)
        {
            if (Frame >= ShakeFrame && Frame < ShakeFallFrame)
            {
                Box.LidOpen = ShakeRise * (Frame - ShakeFrame);
            }
            else if (Frame >= ShakeFallFrame && Frame < ShakeEndFrame)
            {
                if (Frame == ShakeFallFrame)
                {
                    Sounds.Play(BaseBank, OpenSound);
                }

                Box.LidOpen = ShakeTop - ShakeFall * (Frame - ShakeFallFrame);
            }
            else if (Frame >= FirstFrame && Frame < FirstFrame + LidFrames)
            {
                Box.LidOpen = LidStart + LidSpeed * (Frame - FirstFrame);
                LidStep = LidSpeed;
            }
            else if (Frame >= FirstFrame + LidFrames && Frame < FirstFrame + LidFrames + LidBounceFrames)
            {
                Box.LidOpen += LidStep;
                int BounceFrame = Frame - FirstFrame - LidFrames;
                int Bounce = 0;
                while (BounceFrame >= ArrayBounceFrames[Bounce])
                {
                    BounceFrame -= ArrayBounceFrames[Bounce];
                    ++Bounce;
                }

                LidStep = ArrayBounceStep[Bounce] + ArrayBounceStepChange[Bounce] * BounceFrame;
            }
        }

        private void StepBox()
        {
            StepLid(BoxLidFrame);
            bool HasItem = (Box.Flags & ActionTreasureBox.FlagEmpty) == 0;
            if (Frame == LightFrame)
            {
                StartMotion(LightMotion, ItemGetMotion, ActionMotion.Restart | ActionMotion.Hold);
            }

            if (Frame >= ItemFrame)
            {
                ItemAlpha = Math.Min(1f, ItemAlpha + ItemFade);
                ItemHeight = GetItemHeight(Frame - ItemFrame - ItemJumpDelay);
            }

            ++Frame;
            if (Frame > BoxTextFrame)
            {
                if (HasItem)
                {
                    AskItem(Box.FirstItem, Box.FirstCount);
                }
                else
                {
                    ShowText(Steps.BoxText, Messages.GetText(EmptyMessage), BottomAnchor);
                }
            }
        }

        /// <summary>
        /// _OBJS_JUMP through CalcPosParabolicJump: the item's height JumpFrame frames after its delay, on the place each jump lands once it is over.
        /// </summary>
        private static float GetItemHeight(int JumpFrame)
        {
            float Start = ItemStartHeight;
            for (int J = 0; J < ArrayJumpFrames.Length; ++J)
            {
                if (JumpFrame < ArrayJumpFrames[J])
                {
                    float Height = Start;
                    float FlightFrames = 1f + ArrayJumpFrames[J];
                    float Speed = (2f * (ItemEndHeight - Start) - FlightFrames * ArrayJumpGravity[J] * FlightFrames) / (2f * FlightFrames);
                    for (int F = 0; F < JumpFrame; ++F)
                    {
                        Speed += ArrayJumpGravity[J];
                        Height += Speed;
                    }

                    return Height;
                }

                JumpFrame -= ArrayJumpFrames[J];
                Start = ItemEndHeight;
            }

            return ItemEndHeight;
        }

        private void AskItem(int ItemNumber, int Count)
        {
            Step = Steps.BoxText;
            GivenItem = ItemNumber;
            GivenCount = Count;
            Request = Requests.GiveItem;
        }

        /// <summary>
        /// The screen put GivenCount of the item in the bag (0 when it has no room): the text says so.
        /// </summary>
        public void ShowItemText()
        {
            string Name = ItemTable.GetName(GivenItem);
            string Text = FullBagText;
            if (GivenCount > 0)
            {
                Sounds.Play(SystemBank, SystemSoundItem);
                int MessageNumber = ItemsGotMessage;
                if (GivenCount == 1)
                {
                    MessageNumber = ItemGotMessage;
                }

                Text = SystemMessages.GetText(MessageNumber);
            }
            else if ((Box.Flags & ActionTreasureBox.FlagTwoItems) != 0)
            {
                Text = ClownFullBagText;
            }

            ShowText(Steps.BoxText, ActionCommandWindow.Fill(Text, Name, GivenCount), BottomAnchor);
        }

        private void StepClown()
        {
            StepLid(ClownLidFrame);
            switch (Frame)
            {
                case ClownFrame:
                    Sounds.Play(BrightSky2Content.ClownSoundBank, ClownSoundPop);
                    Sounds.Play(BrightSky2Content.ClownSoundBank, ClownSoundSmoke);
                    StartMotion(ClownSmoke, ClownSmokeMotion, ActionMotion.Restart | ActionMotion.Hold);
                    StartMotion(ClownMotion, ClownOutMotion, ActionMotion.Restart | ActionMotion.Hold);
                    ListClownMotion.Add(ClownStandMotion);
                    ListClownMotionFlags.Add(ActionMotion.Restart);
                    SceneCamera.Clear();
                    SceneCamera.AddMove(new ActionEventCameraMove(ActionEventCameraMove.Kinds.Delay, Vector3.Zero, Vector3.Zero, ClownCameraDelay));
                    SceneCamera.AddMove(new ActionEventCameraMove(ActionEventCameraMove.Kinds.EaseOut, ClownRiseCamera, ClownRiseTarget, ClownRiseFrames));
                    SceneCamera.AddMove(new ActionEventCameraMove(ActionEventCameraMove.Kinds.EaseInOut, ClownCamera, ClownTarget, ClownFallFrames));
                    break;

                case HandSmokeFrame:
                    StartMotion(RightSmoke, ClownRightSmokeMotion, ActionMotion.Restart | ActionMotion.Hold);
                    StartMotion(LeftSmoke, ClownLeftSmokeMotion, ActionMotion.Restart | ActionMotion.Hold);
                    Sounds.Play(BrightSky2Content.ClownSoundBank, ClownSoundHands);
                    break;
            }

            if (Frame >= HandBoxFrame)
            {
                HandBoxAlpha = Math.Min(1f, HandBoxAlpha + HandBoxFadeIn);
            }

            ++Frame;
            if (Frame > GreetingFrame)
            {
                HandBoxAlpha = 1f;
                ShowText(Steps.ClownGreeting, Messages.GetText(ClownGreetingMessage), MiddleAnchor);
            }
        }

        /// <summary>
        /// The box chosen: the first line is the big one of the left hand. Half the time the two items change hands first; then the clown opens its
        /// boxes and holds out the one chosen.
        /// </summary>
        private void StartReveal()
        {
            Frame = 0;
            Step = Steps.ClownReveal;
            IsLeftChosen = Window.Cursor == 0;
            if (TreasureRandom.Next(100) % 2 == 0)
            {
                int SwappedItem = Box.FirstItem;
                int SwappedCount = Box.FirstCount;
                CharacterModel SwappedModel = FirstItemModel;
                Box.FirstItem = Box.SecondItem;
                Box.FirstCount = Box.SecondCount;
                FirstItemModel = SecondItemModel;
                Box.SecondItem = SwappedItem;
                Box.SecondCount = SwappedCount;
                SecondItemModel = SwappedModel;
            }

            ListClownMotion.Clear();
            ListClownMotionFlags.Clear();
            StartMotion(ClownMotion, ClownShowMotion, ActionMotion.Hold);
            if (IsLeftChosen)
            {
                ListClownMotion.Add(ClownBigMotion);
                ListClownMotion.Add(ClownBigLoopMotion);
            }
            else
            {
                ListClownMotion.Add(ClownSmallMotion);
                ListClownMotion.Add(ClownSmallLoopMotion);
            }

            ListClownMotionFlags.Add(ActionMotion.Hold);
            ListClownMotionFlags.Add(ActionMotion.Restart);
        }

        private void StepReveal()
        {
            if (Frame >= RevealFrame)
            {
                HandBoxAlpha = Math.Max(0f, HandBoxAlpha - HandBoxFadeOut);
            }

            switch (Frame)
            {
                case RevealFrame:
                    Sounds.Play(BrightSky2Content.ClownSoundBank, ClownSoundReveal);
                    Sounds.Play(BrightSky2Content.ClownSoundBank, ClownSoundRevealBoxes);
                    break;

                case RevealSecondSoundFrame:
                    Sounds.Play(BrightSky2Content.ClownSoundBank, ClownSoundChosen);
                    break;

                case RevealLastSoundFrame:
                    Sounds.Play(BrightSky2Content.ClownSoundBank, ClownSoundEnd);
                    break;
            }

            ++Frame;
            if (Frame > RevealLastSoundFrame && ListClownMotion.Count == 0)
            {
                if (IsLeftChosen)
                {
                    AskItem(Box.SecondItem, Box.SecondCount);
                }
                else
                {
                    AskItem(Box.FirstItem, Box.FirstCount);
                }
            }
        }

        /// <summary>
        /// The event's camera in the world: its script counts from the box's place and turn (_SET_WORLD_COORD).
        /// </summary>
        public void GetCamera(out Vector3 Position, out Vector3 Target)
        {
            Matrix BoxWorld = Box.World;
            Position = Vector3.Transform(SceneCamera.Position, BoxWorld);
            Target = Vector3.Transform(SceneCamera.Target, BoxWorld);
        }

        /// <summary>
        /// MenuAdjustPolygonScale: the scale that gives the model's box the size of one Size each way, by their diagonals (their w of 1 counts in).
        /// </summary>
        private static float GetItemScale(CharacterModel ItemModel, float Size)
        {
            Vector3 Half = (ItemModel.RestBox.Max - ItemModel.RestBox.Min) * 0.5f;
            return new Vector4(Size, Size, Size, 1f).Length() / new Vector4(Half, 1f).Length();
        }

        private float GetItemRate(int ItemNumber)
        {
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(ItemNumber);
            if (Info != null && (Info.Type == DarkCloud2ItemInfo.TypeMaxWeapon || Info.Type == DarkCloud2ItemInfo.TypeMonicaWeapon))
            {
                return 1f;
            }

            return SmallItemRate;
        }

        /// <summary>
        /// The event's models at the box: the mimic, the light and the item over it, or the clown with what its hands hold.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            if (!IsScene)
            {
                return;
            }

            Matrix BoxWorld = Box.World;
            if ((Box.Flags & ActionTreasureBox.FlagMimic) != 0)
            {
                DrawLit(g, gameTime, ModelEffect, View, Projection, Lighting, MimicModel, MimicMotion, BoxWorld, 1f);
                return;
            }

            if ((Box.Flags & ActionTreasureBox.FlagTwoItems) != 0)
            {
                DrawClown(g, gameTime, ModelEffect, View, Projection, Lighting, BoxWorld);
                return;
            }

            if (FirstItemModel != null && ItemAlpha > 0f && (Box.Flags & ActionTreasureBox.FlagEmpty) == 0)
            {
                Matrix ItemWorld = Matrix.CreateScale(GetItemScale(FirstItemModel, ItemSize) * GetItemRate(Box.FirstItem)) * Matrix.CreateTranslation(0f, ItemHeight, 0f)
                    * BoxWorld;
                DrawLit(g, gameTime, ModelEffect, View, Projection, Lighting, FirstItemModel, null, ItemWorld, ItemAlpha);
            }

            if (Frame > LightFrame)
            {
                DrawUnlit(g, gameTime, ModelEffect, View, Projection, LightModel, LightMotion, BoxWorld);
            }
        }

        private void DrawClown(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting, Matrix BoxWorld)
        {
            bool IsOut = Step != Steps.Clown;
            if (ClownModel == null || ClownMotion == null || (!IsOut && Frame <= ClownFrame))
            {
                return;
            }

            Matrix ClownWorld = Matrix.CreateScale(ClownScale) * BoxWorld;
            DrawLit(g, gameTime, ModelEffect, View, Projection, Lighting, ClownModel, ClownMotion, ClownWorld, 1f);
            Matrix RightWorld = ClownModel.GetNodeMatrix(ClownRightHand) * ClownWorld;
            Matrix LeftWorld = ClownModel.GetNodeMatrix(ClownLeftHand) * ClownWorld;
            if (Step == Steps.ClownReveal || Step == Steps.BoxText || Step == Steps.EndWait)
            {
                DrawHandItem(g, gameTime, ModelEffect, View, Projection, Lighting, FirstItemModel, RightWorld);
                DrawHandItem(g, gameTime, ModelEffect, View, Projection, Lighting, SecondItemModel, LeftWorld);
            }

            if (HandBoxAlpha > 0f)
            {
                DrawLit(g, gameTime, ModelEffect, View, Projection, Lighting, RightBoxModel, null, RightWorld, HandBoxAlpha);
                DrawLit(g, gameTime, ModelEffect, View, Projection, Lighting, LeftBoxModel, null, LeftWorld, HandBoxAlpha);
            }

            if (!IsOut && Frame <= HandSmokeFrame)
            {
                DrawUnlit(g, gameTime, ModelEffect, View, Projection, ClownSmokeModel, ClownSmoke, BoxWorld);
            }
            else if (!IsOut)
            {
                DrawUnlit(g, gameTime, ModelEffect, View, Projection, RightSmokeModel, RightSmoke, RightWorld);
                DrawUnlit(g, gameTime, ModelEffect, View, Projection, LeftSmokeModel, LeftSmoke, LeftWorld);
            }
        }

        private static void DrawHandItem(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting,
            CharacterModel ItemModel, Matrix HandWorld)
        {
            if (ItemModel != null)
            {
                Matrix ItemWorld = Matrix.CreateScale(GetItemScale(ItemModel, ClownItemSize)) * HandWorld;
                DrawLit(g, gameTime, ModelEffect, View, Projection, Lighting, ItemModel, null, ItemWorld, 1f);
            }
        }

        private static void DrawLit(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting,
            CharacterModel DrawnModel, ActionMotion ActiveMotion, Matrix World, float Alpha)
        {
            if (DrawnModel == null)
            {
                return;
            }

            if (ActiveMotion != null)
            {
                ActiveMotion.Pose(DrawnModel);
            }

            DrawnModel.SetLighting(Lighting, Lighting.Ambient, World);
            DrawnModel.SetColor(new Vector3(CharacterModel.FullIntensity));
            DrawnModel.Draw(g, gameTime, ModelEffect, View, Projection, World, Alpha);
        }

        private static void DrawUnlit(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, CharacterModel DrawnModel,
            ActionMotion ActiveMotion, Matrix World)
        {
            if (DrawnModel == null || ActiveMotion == null)
            {
                return;
            }

            ActiveMotion.Pose(DrawnModel);
            DrawnModel.SetUnlit();
            DrawnModel.SetColor(new Vector3(CharacterModel.FullIntensity));
            DrawnModel.Draw(g, gameTime, ModelEffect, View, Projection, World, 1f);
        }
    }
}
