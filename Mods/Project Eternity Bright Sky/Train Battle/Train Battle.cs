using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The shooting game of the train (pbuggy.cpp, _GOTO_SUBGAME 3): from the roof of the train Max throws bombs at the buggy that shoots at it. The
    /// characters are the story scene's own, which draws them.
    /// </summary>
    public class TrainBattle
    {
        public const int SubGameNumber = 3;

        /// <summary>
        /// The events of the tunnel that follow: the train is stopped, or it goes on.
        /// </summary>
        public const int DefeatEvent = 502;
        public const int VictoryEvent = 503;
        public const int NoEvent = -1;

        /// <summary>
        /// The scene's numbers of the characters (BuggySceneChara).
        /// </summary>
        public const int BuggyCharacter = 64;
        private const int DriverCharacter = 65;
        private const int GunnerCharacter = 66;
        public const int BombCharacter = 67;
        public const int BomberCharacter = 68;
        public const int GunFireCharacter = 69;
        public const int GunHitCharacter = 70;

        private const string DriverNode = "polcurse_chair";
        private const string GunnerNode = "macho_chair";

        /// <summary>
        /// Parts of the gun's flash the game never draws.
        /// </summary>
        private static readonly string[] ArrayHiddenFlashNode = { "cyl68", "obj290" };

        private const int VictoryFadeTicks = 30;
        private const int DefeatFadeTicks = 90;

        /// <summary>
        /// The help at the start, where the keys take the place of the pad's pictures: its message among the system's and its place at the bottom of
        /// the screen.
        /// </summary>
        public const int HelpMessage = 2000;
        private const int HelpPreset = 4;
        private const int HelpPlace = 8;

        /// <summary>
        /// Beside the bombs the eye looks from this angle and at this height.
        /// </summary>
        private const float StartAngle = 2.6415927f;
        private const float StartHeight = 20f;

        private readonly StoryEventScene Scene;
        private readonly StoryEventMessage Message;
        private readonly GridFloorCamera Camera;
        private readonly DungeonCollision CameraCollision;
        private readonly ActionSounds Sounds;
        private readonly ActionEffects Effects;
        private readonly StoryEventVoice Voice;
        public readonly TrainBattleTrain Train;
        public readonly TrainBattleBuggy Buggy;
        public readonly TrainBattleBomb Bomb;
        public readonly TrainBattleThrower Thrower;

        private bool IsHelpShown;
        private int EndEvent;

        public TrainBattle(StoryEventScene Scene, StoryEventMessage Message, string HelpText, GridFloorCamera Camera, DungeonCollision Collision, DungeonCollision CameraCollision,
            ActionSounds Sounds, ActionEffects Effects, IEffectOwner EffectOwner, Random GameRandom)
        {
            this.Scene = Scene;
            this.Message = Message;
            this.Camera = Camera;
            this.CameraCollision = CameraCollision;
            this.Sounds = Sounds;
            this.Effects = Effects;
            LoadCharacters();
            Voice = new StoryEventVoice(Sounds);
            Train = new TrainBattleTrain();
            Buggy = new TrainBattleBuggy(Scene, Train, Collision, Sounds, Voice, GameRandom, Effects, EffectOwner);
            Bomb = new TrainBattleBomb(Scene, Train, Collision, Sounds, Effects, EffectOwner);
            Thrower = new TrainBattleThrower(Scene, Bomb, Collision, Sounds);
            EndEvent = NoEvent;

            Message.SetPreset(HelpPreset);
            Message.Place = HelpPlace;
            Message.SetText(StoryEventMessage.NoticeMark + HelpText);
            IsHelpShown = true;

            Camera.Reset(Thrower.GetPosition(), 0f);
            Camera.RotateBack(StartAngle);
            FollowThrower(0f);
            Camera.Arrive();
        }

        private void LoadCharacters()
        {
            LoadCharacter(BuggyCharacter, TrainBattleContent.BuggyPack);
            LoadCharacter(DriverCharacter, TrainBattleContent.DriverPack);
            LoadCharacter(GunnerCharacter, TrainBattleContent.GunnerPack);
            LoadCharacter(BombCharacter, TrainBattleContent.BombPack);
            LoadCharacter(BomberCharacter, TrainBattleContent.BomberPack);
            LoadCharacter(GunFireCharacter, TrainBattleContent.GunFirePack);
            LoadCharacter(GunHitCharacter, TrainBattleContent.GunHitPack);
            Scene.AddMotionPack(StoryEventScene.PartyCharacter, TrainBattleContent.BattleFolder + TrainBattleContent.MaxPack);

            StoryEventObject BuggyModel = Scene.GetCharacter(BuggyCharacter);
            Scene.GetCharacter(DriverCharacter).SetParent(BuggyModel, DriverNode);
            Scene.GetCharacter(GunnerCharacter).SetParent(BuggyModel, GunnerNode);
            StoryEventObject GunFire = Scene.GetCharacter(GunFireCharacter);
            GunFire.SetShadow(false);
            Scene.GetCharacter(GunHitCharacter).SetShadow(false);
            foreach (string HiddenNode in ArrayHiddenFlashNode)
            {
                GunFire.SetNodeShown(HiddenNode, false);
            }
        }

        private void LoadCharacter(int CharacterNumber, string PackName)
        {
            Scene.LoadPack(CharacterNumber, TrainBattleContent.BattleFolder + PackName);
        }

        /// <summary>
        /// The event to go on with once the picture is dark, NoEvent before.
        /// </summary>
        public int GetEndEvent()
        {
            if (EndEvent != NoEvent && Scene.Fade.IsEnd)
            {
                return EndEvent;
            }

            return NoEvent;
        }

        /// <summary>
        /// sgLoopBuggy.
        /// </summary>
        public void Step(TrainBattlePad Pad)
        {
            Message.Step();
            if (IsHelpShown)
            {
                if (Pad.IsConfirmPressed)
                {
                    Message.Close();
                    IsHelpShown = false;
                }

                FollowThrower(0f);
                Camera.Arrive();
            }
            else
            {
                Thrower.Step(Pad, Camera.GetAngle());
                StepCamera(Pad);
                Bomb.CheckBuggy(Buggy);
                Buggy.Step();
                Bomb.Step();
            }

            Scene.StepCharacters(Sounds);
            if (EndEvent != NoEvent)
            {
                return;
            }

            if (Train.Life <= 0f)
            {
                EndEvent = DefeatEvent;
                Scene.Fade.FadeOut(DefeatFadeTicks, Vector3.Zero);
            }
            else if (Buggy.Life <= 0)
            {
                EndEvent = VictoryEvent;
                Scene.Fade.FadeOut(VictoryFadeTicks, Vector3.Zero);
            }
        }

        private void StepCamera(TrainBattlePad Pad)
        {
            Camera.IsAutoMoveCancelled = !Thrower.IsMoving;
            switch (Bomb.State)
            {
                case TrainBattleBomb.BombStates.ReloadStart:
                    Thrower.GoToStart();
                    Camera.SetFollowHeight(StartHeight);
                    Camera.RotateBack(StartAngle);
                    FollowThrower(0f);
                    Camera.SetFollowHeight(StartHeight);
                    Camera.Arrive();
                    break;

                case TrainBattleBomb.BombStates.Exploding:
                    Thrower.GoToStart();
                    FollowBomb();
                    break;

                case TrainBattleBomb.BombStates.Thrown:
                    FollowBomb();
                    break;

                default:
                    if (Thrower.State == TrainBattleThrower.ThrowerStates.Carrying)
                    {
                        Vector3 ToBuggy = Buggy.GetPosition() - Thrower.GetPosition();
                        Camera.RotateBack((float)Math.Atan2(ToBuggy.X, ToBuggy.Z) - MathHelper.Pi);
                    }
                    else if (Pad.IsCancelPressed)
                    {
                        Camera.FaceBehind(Thrower.GetFacing());
                    }

                    FollowThrower(Pad.CameraTurn);
                    break;
            }
        }

        private void FollowThrower(float Turn)
        {
            Camera.StepEvent(Thrower.GetPosition(), Turn, CameraCollision);
        }

        /// <summary>
        /// The bomb is seen from ahead of the train, where the buggy is behind it.
        /// </summary>
        private void FollowBomb()
        {
            Camera.RotateBack(0f);
            Camera.StepEvent(Bomb.GetPosition(), 0f, CameraCollision);
        }

        /// <summary>
        /// sgExitBuggy.
        /// </summary>
        public void End()
        {
            Voice.Stop();
            Message.Close();
            Effects.DeleteOwned(BuggyCharacter);
            Effects.DeleteOwned(BombCharacter);
            Scene.ClearCharacters();
            Camera.IsAutoMoveCancelled = false;
        }
    }
}
