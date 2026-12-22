using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Toan fishing (the fishing part of movechara): he walks along the water, casts, waits and turns, reels in, and strikes when a fish bites,
    /// which then fights, comes out of the water and is shown to the camera. The line, the fish and the rings on the water follow him each tick.
    /// </summary>
    public class FishingAngler
    {
        public enum States { Init, Stand, CastStart, Casting, WaitBite, ReelIn, BiteCheck, Hooked, Battle, Landed, Result, Finish, Sink }
        public enum ResultSteps { Evaluate, Wait, Done }

        public const int PadCast = 1;
        public const int PadQuit = 2;
        public const int PadBait = 4;

        /// <summary>
        /// The town's programs that ask whether to stop (0x85) and to choose a bait (0x86).
        /// </summary>
        public const int QuitProgram = 0x85;
        public const int BaitProgram = 0x86;
        public const int NoProgram = -1;

        public const int CastSound = 400;
        public const int SplashSound = 401;
        public const int SinkSound = 402;
        public const int BiteSound = 403;
        public const int PutAwaySound = 404;
        public const int CatchSpecial = 0x2F;

        public const int StandMotion = 0;
        public const int WalkMotion = 2;
        private const int CastMotion = 4;
        private const int WaitMotion = 5;
        private const int LiftMotion = 6;
        private const int ReelMotion = 7;
        private const int ShowMotion = 8;
        private const int PutAwayMotion = 9;
        private const int CatchMotion = 10;
        private const int StrikeMotion = 12;
        private const int TurnMotion = 13;
        private const int RestMotion = 14;
        private const int YawnMotion = 15;
        private const float WalkMotionSpeed = 0.85f;

        private const int HelpDelay = 120;
        private const int CastSoundTick = 90;
        private const int RestStart = 600;
        private const int YawnStart = 1200;
        private const int YawnCheck = 1250;
        private const float TurnStep = 0.01f;
        private const int LineCheckDelay = 30;
        private const int ReelSoundTick = 40;
        private const int ReelStart = 30;
        private const int SinkStart = 40;
        private const float ReelRate = 0.02f;
        private const int LostToNibblePercent = 20;
        private const int LostToBitePercent = 30;
        private const int PercentScale = 100;
        private const float NibblePull = 0.15f;
        private const float NibbleRipplePull = -0.1f;
        private const float NibbleRippleSize = 10f;
        private const float BitePull = 0.1f;
        private const float BitePullRange = 0.05f;
        private const int BattleTicks = 120;
        private const int PutAwayTick = 120;
        private const float LetGo = -1f;
        private const float SplashFall = 0.8f;
        private const float RippleRise = 0.1f;
        private const float MusicStep = 1f / 60f;

        /// <summary>
        /// camera->SetHeight and SetDistance: over the angler as he fishes, in front of him as he shows his catch, then nearer as he puts it away.
        /// </summary>
        public const float FishingCameraHeight = 40f;
        public const float FrontCameraHeight = 10f;
        private const float ResultCameraDistance = 40f;
        private const float FinishCameraDistance = 30f;
        public const float NoFrontCamera = 0f;

        private static readonly float[] ArraySplashRipple = { 15f, 20f, 25f, 30f };
        private static readonly float[] ArrayRiseRipple = { 10f, 15f, 20f };

        public readonly DungeonEventCharacter Character;
        public readonly FishingSpot Spot;
        public readonly FishingLine Line;
        public readonly FishingRipples Ripples;
        public States State;

        /// <summary>
        /// What the tick asks of the town: a program to run, the message that the bait is lost, the walking help shown, the camera's place, a fish
        /// whose own model is needed, or a catch to tell.
        /// </summary>
        public int EventProgram;
        public bool IsBaitLost;
        public bool IsHelpShown;
        public bool IsLineFollowed;
        public float FrontCameraDistance;
        public Fish CaughtFish;
        public bool IsCatchTold;

        /// <summary>
        /// The fish at the end of the line (BattleFish), then the one on the hook out of the water (AngleFish).
        /// </summary>
        public Fish BattleFish;
        public Fish LandedFish;

        /// <summary>
        /// The fish's own character, loaded while it fights.
        /// </summary>
        public DungeonEventCharacter LandedCharacter;

        /// <summary>
        /// SndBgmFadeOut and SndBgmFadeIn over 60 ticks: a share of the music's volume.
        /// </summary>
        public float MusicLevel;

        private readonly Random Randomizer;
        private ResultSteps ResultStep;
        private int StateTicks;
        private int WaitTicks;
        private bool IsMusicSilent;
        private float HookShare;
        private float FloatShare;

        public FishingAngler(DungeonEventCharacter Character, FishingSpot Spot, Random Randomizer)
        {
            this.Character = Character;
            this.Spot = Spot;
            this.Randomizer = Randomizer;
            Line = new FishingLine();
            Ripples = new FishingRipples();
            State = States.Init;
            MusicLevel = 1f;
            IsMusicSilent = false;
            BattleFish = null;
            LandedFish = null;
            LandedCharacter = null;
            CaughtFish = null;
            IsCatchTold = false;
            StateTicks = 0;
            WaitTicks = 0;
            ResultStep = ResultSteps.Evaluate;
            ClearRequests();
            foreach (string HiddenNode in new string[] { FishingContent.FloatMeshNode, FishingContent.HookMeshNode })
            {
                Character.ListHiddenNode.Add(HiddenNode);
            }
        }

        /// <summary>
        /// The stick moves him only while he has not cast.
        /// </summary>
        public bool CanWalk
        {
            get
            {
                return State == States.Init || State == States.Stand;
            }
        }

        /// <summary>
        /// The fight has started and the fish's own model is not there yet.
        /// </summary>
        public bool IsCharacterNeeded
        {
            get
            {
                return State == States.Battle && BattleFish != null && LandedCharacter == null;
            }
        }

        /// <summary>
        /// _GOTO_FISHING: the line hangs from the rod's tip again.
        /// </summary>
        public void ResetLine()
        {
            Line.Reset(GetNodePosition(FishingContent.RodTipNode));
        }

        /// <summary>
        /// The catch's message is closed: he puts the fish away.
        /// </summary>
        public void EndCatchMessage()
        {
            IsCatchTold = false;
            ResultStep = ResultSteps.Done;
        }

        /// <summary>
        /// A tick: PadDown the buttons just pressed, StickX the stick's left and right, IsWalking whether it moves him. Facing turns with him as
        /// he waits. Character stands where the town's player does.
        /// </summary>
        public void Step(int PadDown, float StickX, bool IsWalking, ref float Facing, DungeonSounds Sounds, DungeonCollision Collision)
        {
            ClearRequests();
            HookShare = LetGo;
            FloatShare = LetGo;
            if (CanWalk)
            {
                Character.MotionSpeed = DungeonEventCharacter.NoMotionSpeed;
                if (IsWalking)
                {
                    Character.SetMotion(WalkMotion, false, false);
                    Character.MotionSpeed = WalkMotionSpeed;
                }
                else
                {
                    Character.SetMotion(StandMotion, false, false);
                }
            }

            StepState(PadDown, StickX, ref Facing, Sounds);
            ++StateTicks;
            StepMusic();
            Character.Rotation = new Vector3(0f, Facing, 0f);
            Character.Step();
            StepLine(Sounds, Collision);
            Ripples.Step();
        }

        private void ClearRequests()
        {
            EventProgram = NoProgram;
            IsBaitLost = false;
            IsHelpShown = false;
            IsLineFollowed = false;
            FrontCameraDistance = NoFrontCamera;
        }

        private void StepMusic()
        {
            if (IsMusicSilent)
            {
                MusicLevel = Math.Max(0f, MusicLevel - MusicStep);
            }
            else
            {
                MusicLevel = Math.Min(1f, MusicLevel + MusicStep);
            }
        }

        private void SetState(States NewState)
        {
            State = NewState;
            StateTicks = 0;
        }

        private void StepState(int PadDown, float StickX, ref float Facing, DungeonSounds Sounds)
        {
            Fish FishAtHook = Spot.FindFishAtHook();
            Fish.Actions HookAction = Fish.Actions.None;
            if (FishAtHook != null)
            {
                HookAction = FishAtHook.Action;
            }

            bool IsCastPressed = (PadDown & PadCast) != 0;
            switch (State)
            {
                case States.Init:
                    Spot.ReleaseFish();
                    LandedFish = null;
                    WaitTicks = 0;
                    SetState(States.Stand);
                    break;

                case States.Stand:
                    UpdateStand(PadDown);
                    break;

                case States.CastStart:
                    Character.SetMotion(CastMotion, true, true);
                    SetState(States.Casting);
                    break;

                case States.Casting:
                    if (StateTicks == CastSoundTick)
                    {
                        Sounds.Play(CastSound);
                    }

                    if (Character.IsMotionDone)
                    {
                        Character.SetMotion(WaitMotion, false, false);
                        WaitTicks = 0;
                        SetState(States.WaitBite);
                    }
                    break;

                case States.WaitBite:
                    UpdateWait(IsCastPressed, StickX, HookAction, ref Facing);
                    break;

                case States.ReelIn:
                    if (StateTicks == ReelSoundTick && Spot.IsShallow(Line.HookPosition))
                    {
                        Sounds.Play(SinkSound);
                    }

                    if (Character.IsMotionDone)
                    {
                        Character.SetMotion(StandMotion, false, false);
                        State = States.Stand;
                        WaitTicks = 0;
                    }

                    PullFloat(ReelStart);
                    break;

                case States.BiteCheck:
                    UpdateNibble(IsCastPressed, HookAction, Sounds);
                    break;

                case States.Hooked:
                    UpdateBite(IsCastPressed, FishAtHook, HookAction, Sounds);
                    break;

                case States.Battle:
                    Spot.Bait = FishingBait.NoBait;
                    if (StateTicks > BattleTicks)
                    {
                        Character.SetMotion(LiftMotion, true, true);
                        LandedFish = BattleFish;
                        BattleFish = null;
                        LandedFish.Land(LandedCharacter);
                        Sounds.Play(BiteSound);
                        State = States.Landed;
                    }

                    IsLineFollowed = true;
                    break;

                case States.Landed:
                    Character.SetMotion(CatchMotion, true, true);
                    ResultStep = ResultSteps.Evaluate;
                    IsLineFollowed = true;
                    IsMusicSilent = true;
                    State = States.Result;
                    break;

                case States.Sink:
                    if (Character.IsMotionDone)
                    {
                        Character.SetMotion(StandMotion, false, false);
                        State = States.Stand;
                        Spot.ReleaseFish();
                        WaitTicks = 0;
                    }

                    PullFloat(SinkStart);
                    break;

                case States.Result:
                    UpdateResult(Sounds);
                    break;

                case States.Finish:
                    UpdateFinish(Sounds);
                    break;
            }
        }

        private void UpdateStand(int PadDown)
        {
            IsHelpShown = StateTicks > HelpDelay;
            LandedFish = null;
            if ((PadDown & PadCast) != 0)
            {
                SetState(States.CastStart);
            }

            if ((PadDown & PadQuit) != 0)
            {
                EventProgram = QuitProgram;
                Character.SetMotion(StandMotion, false, false);
            }

            if ((PadDown & PadBait) != 0)
            {
                EventProgram = BaitProgram;
                Character.SetMotion(StandMotion, false, false);
            }

            FloatShare = 1f;
        }

        /// <summary>
        /// Waiting for a bite: after ten seconds he rests, after twenty he yawns and starts over; the stick turns him with his line. Cross reels
        /// in, and so does a line that left the spot.
        /// </summary>
        private void UpdateWait(bool IsCastPressed, float StickX, Fish.Actions HookAction, ref float Facing)
        {
            if (WaitTicks < RestStart)
            {
                Character.SetMotion(WaitMotion, false, false);
            }
            else if (WaitTicks < YawnStart)
            {
                Character.SetMotion(RestMotion, false, false);
            }
            else
            {
                if (WaitTicks == YawnStart)
                {
                    Character.SetMotion(YawnMotion, true, true);
                }

                if (WaitTicks > YawnCheck && Character.IsMotionDone)
                {
                    Character.SetMotion(WaitMotion, false, true);
                    WaitTicks = 0;
                }
            }

            if (StickX != 0f)
            {
                Facing = Fish.GetTurnedAngle(Facing, Facing - RippleRise * StickX, TurnStep);
                WaitTicks = 0;
                Character.SetMotion(TurnMotion, false, false);
            }

            if (IsCastPressed || (StateTicks > LineCheckDelay && Spot.IsLineOut(Line.FloatPosition, Line.HookPosition)))
            {
                Character.SetMotion(ReelMotion, true, true);
                SetState(States.ReelIn);
            }
            else if (HookAction == Fish.Actions.EatFood)
            {
                State = States.BiteCheck;
            }
            else if (HookAction == Fish.Actions.BiteHook)
            {
                State = States.Hooked;
            }

            ++WaitTicks;
            IsLineFollowed = true;
        }

        /// <summary>
        /// A fish nibbles: striking now frightens it, and may lose the bait.
        /// </summary>
        private void UpdateNibble(bool IsCastPressed, Fish.Actions HookAction, DungeonSounds Sounds)
        {
            if (HookAction == Fish.Actions.BiteHook)
            {
                State = States.Hooked;
            }
            else if (HookAction != Fish.Actions.EatFood)
            {
                WaitTicks = 0;
                SetState(States.WaitBite);
            }

            if (IsCastPressed)
            {
                Character.SetMotion(LiftMotion, true, true);
                Sounds.Play(SinkSound);
                SetState(States.Sink);
                LoseBait(LostToNibblePercent);
            }

            float Pull = -NibblePull * (float)Randomizer.NextDouble();
            if (Pull < NibbleRipplePull)
            {
                Ripples.Add(GetWaterPlace(Line.FloatPosition), NibbleRippleSize);
            }

            Line.PullHook(Pull);
            IsLineFollowed = true;
        }

        /// <summary>
        /// A fish holds the hook: Cross strikes and the fight starts, else it leaves, sometimes with the bait.
        /// </summary>
        private void UpdateBite(bool IsCastPressed, Fish FishAtHook, Fish.Actions HookAction, DungeonSounds Sounds)
        {
            if (HookAction != Fish.Actions.BiteHook)
            {
                WaitTicks = 0;
                SetState(States.WaitBite);
                LoseBait(LostToBitePercent);
                return;
            }

            if (IsCastPressed)
            {
                Sounds.Play(CastSound);
                Character.SetMotion(StrikeMotion, true, false);
                BattleFish = FishAtHook;
                BattleFish.StartBattle();
                LandedCharacter = null;
                SetState(States.Battle);
            }

            Line.PullHook(-(BitePull + BitePullRange * (float)Randomizer.NextDouble()));
            IsLineFollowed = true;
        }

        private void UpdateResult(DungeonSounds Sounds)
        {
            FrontCameraDistance = ResultCameraDistance;
            HookShare = 1f;
            if (Character.PlayingMotionNumber == CatchMotion)
            {
                if (Character.IsMotionDone)
                {
                    Character.SetMotion(ShowMotion, false, false);
                    Sounds.PlaySpecial(CatchSpecial);
                }

                return;
            }

            if (ResultStep == ResultSteps.Evaluate)
            {
                CaughtFish = LandedFish;
                IsCatchTold = true;
                ResultStep = ResultSteps.Wait;
            }
            else if (ResultStep == ResultSteps.Done)
            {
                IsMusicSilent = false;
                Character.SetMotion(PutAwayMotion, true, true);
                SetState(States.Finish);
            }
        }

        private void UpdateFinish(DungeonSounds Sounds)
        {
            FrontCameraDistance = FinishCameraDistance;
            HookShare = 1f;
            FloatShare = 1f;
            if (StateTicks == PutAwayTick)
            {
                TakeFishAway();
                Sounds.Play(PutAwaySound);
            }

            if (Character.IsMotionDone)
            {
                Character.SetMotion(StandMotion, false, false);
                TakeFishAway();
                LandedFish = null;
                Spot.ReleaseFish();
                State = States.Init;
            }
        }

        private void TakeFishAway()
        {
            if (LandedFish != null)
            {
                LandedFish.IsGone = true;
            }
        }

        private void LoseBait(int Percent)
        {
            if (Randomizer.Next(PercentScale) < Percent)
            {
                IsBaitLost = true;
                Spot.Bait = FishingBait.NoBait;
            }
        }

        private void PullFloat(int FirstTick)
        {
            if (StateTicks > FirstTick)
            {
                FloatShare = Math.Min(ReelRate * (StateTicks - FirstTick), 1f);
            }
        }

        private Vector3 GetNodePosition(string NodeName)
        {
            Character.Pose();
            return Character.GetNodeWorld(NodeName).Translation;
        }

        private Vector3 GetWaterPlace(Vector3 Position)
        {
            return new Vector3(Position.X, Spot.WaterLevel, Position.Z);
        }

        /// <summary>
        /// The line after the angler: held where his hands hold it, by the fish that fights, then the fish and the rings where the float crosses
        /// the water.
        /// </summary>
        private void StepLine(DungeonSounds Sounds, DungeonCollision Collision)
        {
            Vector3 RodTip = GetNodePosition(FishingContent.RodTipNode);
            Line.HoldFloat(Character.GetNodeWorld(FishingContent.HeldFloatNode).Translation, FloatShare);
            Line.HoldHook(Character.GetNodeWorld(FishingContent.HeldHookNode).Translation, HookShare);
            if (BattleFish != null)
            {
                Line.HoldHook(BattleFish.Position, 1f);
            }

            float OldHeight = Line.FloatPosition.Y;
            Line.Step(RodTip, Spot.WaterLevel, Spot.GroundLevel, Collision);
            Spot.Step(LandedFish, Line.ArrayHook[0], Collision);
            float NewHeight = Line.FloatPosition.Y;
            if (NewHeight < Spot.WaterLevel && OldHeight >= Spot.WaterLevel && OldHeight - NewHeight > SplashFall)
            {
                Sounds.Play(SplashSound);
                AddRipples(ArraySplashRipple);
            }

            if (NewHeight > Spot.WaterLevel && OldHeight <= Spot.WaterLevel && NewHeight - OldHeight > RippleRise)
            {
                AddRipples(ArrayRiseRipple);
            }
        }

        private void AddRipples(float[] ArraySize)
        {
            foreach (float RippleSize in ArraySize)
            {
                Ripples.Add(GetWaterPlace(Line.FloatPosition), RippleSize);
            }
        }
    }
}
