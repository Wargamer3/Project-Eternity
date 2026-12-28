using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body that hides behind a wall: it leans its back on it, as low as the wall is, goes along it, and looks past its end or over its top. A creature takes cover this way in a
    // fight (TakenCover) when it stands right beside a wall, and one farther from it only crouches (SneakMotion); outside of one, the player moves its character there (CoverMoves).
    // Its clips are in Tools/Blender/create_cover_clips.py.
    public sealed class CoverMotion
    {
        // How far from the middle of the body the wall of a fighter can be. The body is drawn against it, as its clips have it.
        private const float LongestWay = .75f * PracticeMath.UnitsPerMeter;
        // How long it takes to get to the wall and back.
        private const float MoveSeconds = .5f;
        // How fast the body gets as low, or as tall, as the wall is.
        private const float HeightRate = 7f;
        private const float LeaveEaseSeconds = .35f;
        // The looks hold between these moments of their clips.
        private const float LookOutSeconds = .36f;
        private const float LookBackSeconds = 1.10f;
        private const float LookOverSeconds = .56f;
        private const float LookDownSeconds = 1.22f;
        private const float LookEaseSeconds = .15f;
        // A step along the wall cuts what is left of a look, or of its way to the wall, from there on.
        private const float LookCutSeconds = .2f;
        private const float EnterCutSeconds = .35f;
        private const float CutEaseSeconds = .25f;
        // How fast the head goes to and fro as it looks.
        private const float LookRate = .9f;

        private const string EnterName = "Enter";
        private const string ExitName = "Exit";
        private const string IdleName = "Idle";

        private readonly PlayerCharacter Character;
        private readonly CoverPose Pose;
        // Null for a body that doesn't lean on a wall.
        private CoverWall Wall;
        // What the body does there: the name of its clips without the posture and the hands.
        private string ActionName;
        private string ActionHands;
        private string ActionClip;
        private float ShownHeight;
        // How far through a cycle its walk along the wall is, from 0 to 1.
        private float WalkShare;
        private CoverMoves.Looks ShownLook;
        private float LookHeldSeconds;
        private bool ComesBack;
        // The wall of a fighter is looked for once, as the cover is taken: the creature loses it when it moves.
        private bool HasLookedForWall;
        // From where the creature stands to where it leans on the wall, in the world, and how much of that way its body is drawn at.
        private Vector3 WallOffset;
        private float WayShare;

        public CoverMotion(PlayerCharacter Character)
        {
            this.Character = Character;
            Pose = new CoverPose(Character);
        }

        public bool OwnsPose()
        {
            return Wall != null && ActionClip != null && Character.Animation.BodyModel != null && Character.Animation.BodyModel.ActiveAnimationName == ActionClip;
        }

        // From where the creature stands to where its body is drawn.
        public Vector3 GetOffset()
        {
            return WallOffset * MathHelper.SmoothStep(0f, 1f, WayShare);
        }

        // How far a cycle of its walk along the wall takes the body, in units.
        public float GetStrideUnits()
        {
            return Pose.GetStrideMeters() * PracticeMath.UnitsPerMeter;
        }

        // Starts reading the clips in the background.
        public void PrepareClips(string HandsName)
        {
            foreach (string ReadName in new List<string> { EnterName, ExitName, IdleName, "Walk Left", "Walk Right", "Look Left", "Look Right", "Look Over" })
            {
                Pose.PrepareClips(ReadName, HandsName);
            }
        }

        // The body goes to its wall, or comes back from it, and follows its height.
        public void Advance(float Seconds)
        {
            float Change = -Seconds / MoveSeconds;
            if (Wall != null)
            {
                Change = Seconds / MoveSeconds;
                ShownHeight += (GetWantedHeight() - ShownHeight) * (1f - MathF.Exp(-HeightRate * Seconds));
            }

            WayShare = MathHelper.Clamp(WayShare + Change, 0f, 1f);
        }

        // Follows the cover the creature took. True while this motion picks the clip of the body.
        public bool PlayClip(string HandsName, bool IsMoving)
        {
            if (Character.Movement.GroundMoves.Cover.IsBesideWall())
            {
                return PlayMovedClip(HandsName);
            }

            if (!TakenCover.IsTaken(Character) || Character.Combat.Prone)
            {
                HasLookedForWall = false;
                return Leave(HandsName, IsMoving);
            }

            if (!HasLookedForWall)
            {
                HasLookedForWall = true;
                // It may already lean on it, as the character of a player that hid there before the fight.
                if (Wall == null)
                {
                    CoverWall FoundWall = CoverWall.FindNearest(Character, LongestWay);
                    if (FoundWall == null)
                    {
                        return false;
                    }

                    float Gap = Math.Max(0f, FoundWall.Distance - PhysicsManager.CharacterRadius);
                    WallOffset = new Vector3(-FoundWall.Normal.X, 0f, -FoundWall.Normal.Y) * Gap;
                    Enter(FoundWall, HandsName);
                    Character.RotationMatrix = Matrix.CreateRotationY(FoundWall.GetBackYaw());
                    return true;
                }
            }

            if (Wall == null)
            {
                return false;
            }

            Character.RotationMatrix = Matrix.CreateRotationY(Wall.GetBackYaw());
            HoldClip(IdleName, HandsName);
            return true;
        }

        // The character the player moves along a wall.
        private bool PlayMovedClip(string HandsName)
        {
            CoverMoves Moves = Character.Movement.GroundMoves.Cover;
            if (Wall == null)
            {
                // The player moves the character itself to the wall.
                WallOffset = Vector3.Zero;
                Enter(Moves.GetWall(), HandsName);
                return true;
            }

            Wall = Moves.GetWall();
            if (Moves.Look != CoverMoves.Looks.None)
            {
                StartLook(Moves.Look, HandsName);
            }
            else if (Moves.WalkingSide > 0)
            {
                HoldClip("Walk Left", HandsName);
            }
            else if (Moves.WalkingSide < 0)
            {
                HoldClip("Walk Right", HandsName);
            }
            else
            {
                HoldClip(IdleName, HandsName);
            }

            return true;
        }

        private void Enter(CoverWall NewWall, string HandsName)
        {
            Wall = NewWall;
            ShownHeight = GetWantedHeight();
            Pose.SetHeight(ShownHeight, false);
            StartAction(EnterName, HandsName);
        }

        private float GetWantedHeight()
        {
            if (Character.Movement.GroundMoves.Cover.IsBesideWall())
            {
                return Character.Movement.GroundMoves.Cover.GetHiddenHeight();
            }

            return Wall.Height;
        }

        private void HoldClip(string NewActionName, string HandsName)
        {
            Pose.SetHeight(ShownHeight, false);
            SetAction(NewActionName, HandsName);
            if (ActionClip != null)
            {
                Character.Animation.HoldFightClip(ActionClip);
            }
        }

        private void StartLook(CoverMoves.Looks NewLook, string HandsName)
        {
            ShownLook = NewLook;
            LookHeldSeconds = 0f;
            ComesBack = false;
            string LookName = "Look Over";
            if (NewLook == CoverMoves.Looks.Left)
            {
                LookName = "Look Left";
            }
            else if (NewLook == CoverMoves.Looks.Right)
            {
                LookName = "Look Right";
            }

            Pose.SetHeight(ShownHeight, NewLook == CoverMoves.Looks.Over);
            StartAction(LookName, HandsName);
        }

        private void StartAction(string NewActionName, string HandsName)
        {
            SetAction(NewActionName, HandsName);
            if (ActionClip != null)
            {
                Character.Animation.PlayCombatMotion(ActionClip);
            }
        }

        private void SetAction(string NewActionName, string HandsName)
        {
            ActionName = NewActionName;
            ActionHands = HandsName;
            ActionClip = Pose.GetClip(NewActionName, HandsName);
        }

        // Another motion takes the body, which was in the middle of a look or on its way to the wall.
        public void End()
        {
            if (Wall != null && Character.Animation.IsPlayingCombatClip(ActionClip))
            {
                Character.Animation.EndCombatMotion(ActionClip, LeaveEaseSeconds);
            }
        }

        // The body goes over its wall: another layer poses it at once.
        public void Release()
        {
            if (Wall != null)
            {
                Character.Animation.StartCombatTransition(LeaveEaseSeconds);
                End();
                Wall = null;
            }
        }

        // A creature that walks away leaves the wall with its first step.
        private bool Leave(string HandsName, bool IsMoving)
        {
            if (Wall == null)
            {
                return false;
            }

            bool LeansOnWall = OwnsPose();
            Wall = null;
            if (!LeansOnWall)
            {
                return false;
            }

            if (IsMoving)
            {
                Character.Animation.StartCombatTransition(LeaveEaseSeconds);
                return false;
            }

            Pose.SetHeight(ShownHeight, false);
            StartAction(ExitName, HandsName);
            return true;
        }

        // Before the body advances its clip: it leaves the whole pose it showed. The player doesn't look anymore, or already goes on.
        public void CutClip()
        {
            if (ActionClip == null || !Character.Animation.IsPlayingCombatClip(ActionClip))
            {
                return;
            }

            double ClipSeconds = Character.Animation.BodyModel.AnimationSeconds;
            bool Walks = Character.Movement.GroundMoves.Cover.WalkingSide != 0;
            if (IsLooking())
            {
                if (!ComesBack && ClipSeconds >= GetOutSeconds() && Character.Movement.GroundMoves.Cover.Look != ShownLook)
                {
                    ComesBack = true;
                    Character.Animation.StartCombatTransition(LookEaseSeconds);
                    Character.Animation.BodyModel.SetAnimationSeconds(GetBackSeconds());
                }
                else if (ComesBack && Walks && ClipSeconds >= GetBackSeconds() + LookCutSeconds)
                {
                    Character.Animation.EndCombatMotion(ActionClip, CutEaseSeconds);
                }
            }
            else if (ActionName == EnterName && Walks && ClipSeconds >= EnterCutSeconds)
            {
                Character.Animation.EndCombatMotion(ActionClip, CutEaseSeconds);
            }
        }

        private bool IsLooking()
        {
            return ActionName.StartsWith("Look ", StringComparison.Ordinal);
        }

        private float GetOutSeconds()
        {
            if (ShownLook == CoverMoves.Looks.Over)
            {
                return LookOverSeconds;
            }

            return LookOutSeconds;
        }

        private float GetBackSeconds()
        {
            if (ShownLook == CoverMoves.Looks.Over)
            {
                return LookDownSeconds;
            }

            return LookBackSeconds;
        }

        // After the body advanced its clip: its walk follows the ground it covers, its look waits as long as the player looks, and its pose is the one for the height of the wall.
        public void PoseClip(float Seconds)
        {
            if (ActionClip == null || Character.Animation.BodyModel.ActiveAnimationName != ActionClip)
            {
                return;
            }

            if (ActionName.StartsWith("Walk ", StringComparison.Ordinal))
            {
                WalkShare = (WalkShare + Character.Animation.GroundSpeed * Seconds / GetStrideUnits()) % 1f;
                Character.Animation.BodyModel.SetAnimationSeconds(WalkShare * Character.Animation.BodyModel.AnimationDuration(ActionClip));
            }
            else if (IsLooking() && !ComesBack && Character.Animation.BodyModel.AnimationSeconds >= GetOutSeconds())
            {
                LookHeldSeconds += Seconds;
                float HeldShare = .5f - .5f * MathF.Cos(LookHeldSeconds * LookRate);
                Character.Animation.BodyModel.SetAnimationSeconds(MathHelper.Lerp(GetOutSeconds(), GetBackSeconds(), HeldShare));
            }

            Pose.PoseBody(ActionName, ActionHands);
        }
    }
}
