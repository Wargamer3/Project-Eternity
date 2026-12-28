using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterJumpStep : AutomatedAction
    {
        // How much lower than its start a jump can land, in feet. Farther down it would be a fall.
        private const float DropFeet = 3f;
        // In world units.
        private const float LandingClearance = .25f;
        // The sides on which the jumper looks for room beside the wall it aims at.
        private const int WallSides = 8;

        private readonly OverworldEncounter Encounter;
        private readonly EncounterJump Jump;
        private readonly FollowPath RunUp;
        // The chunk whose frame Target, Start, Landing and the arc are in: the jumper's when it chose the jump. A run-up may carry it into another chunk.
        private readonly MapInfo Frame;
        private readonly Vector3 Target;
        private readonly float RunUpFeet;
        private readonly EncounterJumpStrike JumpStrike;
        private readonly bool ChooseStrike;
        private readonly bool CanEndInAir;
        private readonly PlayerOverseer StrikeChooser;
        private readonly JumpLandingProtection LandingProtection;
        // It jumps off a wall: it can come down to the ground far below, which is a fall.
        private readonly bool LeavesWall;
        private bool Walking;
        private bool Crouching;
        private bool Flying;
        private bool AirEndpoint;
        // The jump ends beside a wall, which the jumper holds onto until its next jump.
        private bool HoldsWall;
        // The creature it holds onto as if it were a wall. Null for a wall.
        private PlayerCharacter HeldCreature;
        private bool StrikeDeclined;
        // For a jump with several Strikes, asked about as foes come within reach (EncounterJumpStrikes): those left, and those made that don't count toward the multiple
        // attack penalty yet.
        private int StrikesLeft;
        private int HeldStrikeCount;
        // The foes the jumper was already asked about on its way. It can still Strike them where the jump ends.
        private readonly List<PlayerCharacter> ListPassedFoe;
        private bool AskedAtLanding;
        private Vector3 Start;
        private Vector3 Landing;
        private Vector3 PreviousPosition;
        private float Arc;
        private float Duration;
        private float CrouchSeconds;
        private float Elapsed;
        private float StalledFor;
        private JumpOutcome Outcome;
        public bool WaitingForStrike { get; private set; }

        public EncounterJumpStep(PlayerCharacter Owner, OverworldEncounter Encounter, string Name, EncounterJump Jump, FollowPath RunUp, float RunUpFeet, Vector3 Target,
            EncounterJumpStrike JumpStrike, bool ChooseStrike, JumpLandingProtection LandingProtection)
            : base(Name, Owner)
        {
            this.Encounter = Encounter;
            this.Jump = Jump;
            this.RunUp = RunUp;
            this.RunUpFeet = RunUpFeet;
            this.Target = Target;
            Frame = CombatFrame.FrameOf(Owner);
            this.JumpStrike = JumpStrike;
            this.ChooseStrike = ChooseStrike;
            CanEndInAir = JumpStrike != null && JumpStrike.CanEndInAir;
            if (JumpStrike != null && JumpStrike.StrikeCount > 1)
            {
                StrikesLeft = JumpStrike.StrikeCount;
            }

            ListPassedFoe = new List<PlayerCharacter>();
            StrikeChooser = Owner.SharedMapContex.User;
            this.LandingProtection = LandingProtection;
            LeavesWall = Encounter.IsHoldingWall(Owner);
        }

        public bool CheckStandingLanding()
        {
            Start = CombatFrame.PositionIn(Owner, Frame);
            int PreviewNatural = 0;
            if (Jump.RequiresCheck)
            {
                PreviewNatural = 20;
            }
            Outcome = Jump.GetOutcome(Owner, IsVertical(), 0f, PreviewNatural);
            return FindLanding(Jump.RequiresCheck);
        }

        public override void OnStarted()
        {
            Walking = RunUp != null && RunUp.Segments.Count > 0;
            if (Walking)
            {
                PreviousPosition = CombatFrame.PositionIn(Owner, Frame);
                RunUp.OnStarted();
                return;
            }

            Vector3 Here = CombatFrame.PositionIn(Owner, Frame);
            FaceJump(Target - Here);
            if (LeavesWall)
            {
                Owner.Combat.WallHolds.SpringOff();
            }

            Crouching = true;
            Owner.Animation.Leap.Crouch(EndsWithStrike());
        }

        public override bool Update(GameTime Time)
        {
            if (!Owner.Movement.PhysicsDriven)
            {
                OnCancel();
                return false;
            }

            float Seconds = Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds);
            if (Walking)
            {
                if (!AdvanceRunUp(Time, Seconds))
                {
                    return Flying;
                }
                return true;
            }

            if (Crouching)
            {
                CrouchSeconds += Seconds;
                if (CrouchSeconds < LeapMotion.TakeoffSeconds)
                {
                    return true;
                }

                Crouching = false;
                BeginJump(0f);
                return Flying;
            }

            if (!Flying)
            {
                return false;
            }

            if (WaitingForStrike)
            {
                if (StrikeChooser != null && Owner.SharedMapContex.User != StrikeChooser)
                {
                    DeclineStrike();
                    return false;
                }
                HoldLanding();
                if (GetStrikeTargets().Count > 0)
                {
                    return true;
                }
                CompleteStrike(null);
                return false;
            }

            Elapsed = Math.Min(Elapsed + Seconds, Duration);
            Owner.Animation.Leap.Fly(Elapsed / Duration);
            Vector3 Point = CombatFrame.PointForCreature(Owner, ArcPoint(Elapsed / Duration), Frame);
            PhysicsManager Physics = Owner.Movement.Physics;
            if (!Physics.IsTraversalStepClear(Owner, Owner.Position, Point))
            {
                Encounter.Fight.Report(new CombatLogLine().AddAction(ActionName).AddText(" was blocked."));
                OnCancel();
                return false;
            }

            Physics.MoveTraversalBody(Owner, Point);
            Owner.Combat.Fall.NotePosition(Owner, Point.Z);
            if (Elapsed < Duration)
            {
                Owner.Movement.CurrentPose = Pose.MidAir;
                if (StrikesLeft > 0 && ReachesNewFoe())
                {
                    Encounter.Fight.StartSequence(new EncounterJumpStrikes(this, Encounter.Fight, CombatFrame.PositionIn(Owner, Frame)), Owner);
                }
                return true;
            }

            if (StrikesLeft > 0 && !AskedAtLanding && !Outcome.FallProne)
            {
                AskedAtLanding = true;
                Encounter.Fight.StartSequence(new EncounterJumpStrikes(this, Encounter.Fight, Landing), Owner);
                return true;
            }

            if (JumpStrike != null && JumpStrike.StrikeCount == 1 && !StrikeDeclined && !Outcome.FallProne && (StrikeChooser == null || Owner.SharedMapContex.User == StrikeChooser))
            {
                WaitingForStrike = true;
                List<PlayerCharacter> ListTarget = GetStrikeTargets();
                if (ListTarget.Count > 0)
                {
                    if (ChooseStrike)
                    {
                        Encounter.Fight.Report(new CombatLogLine().AddCombatant(Owner).AddText(" used ").AddAction(ActionName).AddText(": " + Outcome.Result + " Choose a foe to Strike."));
                        return true;
                    }
                    CompleteStrike(ListTarget[0]);
                    return false;
                }
            }
            FinishJump();
            return false;
        }

        public List<PlayerCharacter> GetStrikeTargets()
        {
            if (WaitingForStrike)
            {
                return GetReachedFoes();
            }

            return new List<PlayerCharacter>();
        }

        // The foes the jumper can Strike from where it is.
        private List<PlayerCharacter> GetReachedFoes()
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (JumpStrike.GetAttack(Encounter, Owner, Combatant) != null)
                {
                    ListTarget.Add(Combatant);
                }
            }

            return ListTarget;
        }

        private bool ReachesNewFoe()
        {
            bool HasNewFoe = false;
            foreach (PlayerCharacter ReachedFoe in GetReachedFoes())
            {
                if (!ListPassedFoe.Contains(ReachedFoe))
                {
                    ListPassedFoe.Add(ReachedFoe);
                    HasNewFoe = true;
                }
            }

            return HasNewFoe;
        }

        // The jumper is asked for the foe of its next Strike. Null when no Strike is left, or no foe is within reach.
        public SpellTargetChoice AskNextStrike()
        {
            List<PlayerCharacter> ListTarget = GetReachedFoes();
            if (StrikesLeft == 0 || ListTarget.Count == 0)
            {
                return null;
            }

            return Encounter.Fight.AskTarget(new SpellTargetChoice(Owner, ActionName + ": Strike from here?", ListTarget));
        }

        // Null when the Strike can't be made: it is lost.
        public EncounterStrike StartNextStrike(PlayerCharacter Foe)
        {
            StrikesLeft--;
            HeldStrikeCount++;
            return Encounter.Fight.Strikes.StartHeldStrike(Owner, Foe, JumpStrike.GetAttack(Encounter, Owner, Foe), RandomHelper.Next(20) + 1, ActionName);
        }

        public bool CompleteStrike(PlayerCharacter Target)
        {
            if (!WaitingForStrike)
            {
                return false;
            }
            if (Target != null)
            {
                Weapon Attack = JumpStrike.GetAttack(Encounter, Owner, Target);
                if (Attack == null)
                {
                    return false;
                }
                WaitingForStrike = false;
                EncounterStrike LandingStrike = Encounter.Fight.Strikes.StartSubordinateStrike(Owner, Target, Attack, RandomHelper.Next(20) + 1, ActionName, null, false);
                if (LandingStrike == null)
                {
                    FinishJump(false);
                }
                else
                {
                    Encounter.Fight.StartSequence(new EncounterJumpStrikeLanding(this, LandingStrike), Owner);
                }
            }
            else
            {
                FinishJump();
            }
            return true;
        }

        // Keeps the body where the jump ended while its Strike is chosen and made, as one that ended in the air.
        public void HoldLanding()
        {
            HoldBody(Landing);
        }

        // Keeps the body at a point of the jump, in the frame of its chunk.
        public void HoldBody(Vector3 Point)
        {
            Owner.Movement.Physics.MoveTraversalBody(Owner, CombatFrame.PointForCreature(Owner, Point, Frame));
        }

        /// <summary>Ends the jump once the Strike made at its landing is over.</summary>
        public void FinishJumpAfterStrike()
        {
            FinishJump(false);
        }

        public void DeclineStrike()
        {
            StrikeDeclined = true;
            if (WaitingForStrike)
            {
                CompleteStrike(null);
            }
        }

        private bool AdvanceRunUp(GameTime Time, float Seconds)
        {
            if (!RunUp.Update(Time))
            {
                Walking = false;
                float Distance = RunUpFeet;
                if (RunUp.Failed)
                {
                    Distance = 0f;
                }
                BeginJump(Distance);
                return false;
            }

            Vector3 RunUpPosition = CombatFrame.PositionIn(Owner, Frame);
            if (Vector3.DistanceSquared(RunUpPosition, PreviousPosition) > .01f)
            {
                PreviousPosition = RunUpPosition;
                StalledFor = 0f;
            }
            else
            {
                StalledFor += Seconds;
                if (StalledFor >= 1f)
                {
                    RunUp.OnCancel();
                    Walking = false;
                    BeginJump(0f);
                    return false;
                }
            }
            return true;
        }

        // The jump's Athletics check. Its outcome is read again once a misfortune twists the roll: the outcome also previews the landing, so it rolls nothing itself.
        private void RollJumpCheck(float RunUpFeet)
        {
            bool Vertical = IsVertical();
            int Natural = RandomHelper.Next(20) + 1;
            Outcome = Jump.GetOutcome(Owner, Vertical, RunUpFeet, Natural);
            if (!Outcome.IsChecked)
            {
                return;
            }

            // An ally beside it can help with the jump, which changes the check and how far it goes.
            Owner.Combat.JumpHelper = JumpBoost.SpendHelp(Encounter.Fight, Owner);
            bool IsAssured = Owner.Combat.AssuredChecks.IsChosen("Athletics");
            int KeptNatural = Natural;
            if (!IsAssured)
            {
                KeptNatural = FightRoll.RollCheckNatural(Owner, "Athletics", Natural);
            }

            Outcome = Jump.GetOutcome(Owner, Vertical, RunUpFeet, KeptNatural);
            Owner.Combat.JumpHelper = null;
            if (IsAssured)
            {
                Owner.Combat.AssuredChecks.Take("Athletics");
            }

            FightRoll.OfferCheckResult(new CheckEvent(Owner, CheckEvent.CheckKinds.Skill, "Athletics", Outcome.CheckDegree));
        }

        private void BeginJump(float Distance)
        {
            if (Jump.RequiresCheck)
            {
                Start = CombatFrame.PositionIn(Owner, Frame);
                RollJumpCheck(Distance);
            }
            if (!FindLanding(Jump.RequiresCheck))
            {
                FinishJump();
                return;
            }

            Duration = Math.Clamp(Vector3.Distance(Start, Landing) / 200f, .45f, .9f);
            FaceJump(Landing - Start);
            Flying = true;
            Encounter.LeaveAirEndpoint(Owner);
            Owner.Animation.Leap.TakeOff(EndsWithStrike());
            Owner.Combat.Fall.BeginTraversal(Owner, Start.Z, LandingProtection);
            Owner.Movement.CurrentPose = Pose.MidAir;
            Owner.Combat.GetActiveStance();
        }

        // The jump is made to Strike where it ends. Several Strikes are made on the way instead.
        private bool EndsWithStrike()
        {
            return JumpStrike != null && JumpStrike.StrikeCount == 1;
        }

        private void FaceJump(Vector3 Direction)
        {
            if (Direction.X * Direction.X + Direction.Y * Direction.Y > .01f)
            {
                Owner.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(Direction.X, Direction.Y));
            }
        }

        // A jump to a place higher than a step.
        private bool IsVertical()
        {
            return Target.Z - Start.Z > PhysicsManager.CharacterStepHeight;
        }

        private bool FindLanding(bool AllowShorter)
        {
            Vector3 Offset = Target - Start;
            float FlatDistance = new Vector2(Offset.X, Offset.Y).Length();
            float Reach = PracticeMath.ToUnits(Outcome.HorizontalFeet);
            float Rise = Math.Max(PracticeMath.ToUnits(Outcome.VerticalFeet), PhysicsManager.CharacterStepHeight);
            if (Outcome.HorizontalFeet == 0 && Outcome.VerticalFeet == 0)
            {
                return false;
            }
            if (!AllowShorter && (FlatDistance > Reach + .01f || Offset.Z > Rise + .01f || Target.Z < GetLowestLanding()))
            {
                return false;
            }

            float Scale = 1f;
            if (FlatDistance > Reach)
            {
                Scale = Reach / FlatDistance;
            }
            PhysicsManager Physics = Owner.Movement.Physics;
            Vector3 Desired = Start + Offset * Scale;
            if (CanEndInAir)
            {
                Desired.Z = Math.Min(Desired.Z, Start.Z + Rise);
            }
            if ((FindSurface(Physics, Desired, Rise) && IsArcClear(Physics)) || FindWallHold(Physics, Desired, Rise))
            {
                return true;
            }

            if (!AllowShorter)
            {
                return false;
            }
            // A lesser roll may leave the selected surface beyond reach.
            // Search back along the jump direction for the farthest supported landing.
            Vector3 Ahead = new Vector3(Desired.X - Start.X, Desired.Y - Start.Y, 0f);
            float Distance = Ahead.Length();
            for (float D = Distance; D > 1f; D -= 4f)
            {
                Vector3 Point = Start + Ahead * (D / Distance);
                if (FindSurface(Physics, Point, Rise) && IsArcClear(Physics))
                {
                    return true;
                }
            }
            return false;
        }

        private float GetLowestLanding()
        {
            if (LeavesWall)
            {
                return float.MinValue;
            }

            return Start.Z - PracticeMath.ToUnits(DropFeet);
        }

        // The place in the air beside the wall the jump reaches, for a jumper that can hold onto it: as close to the wall as its body fits.
        private bool FindWallHold(PhysicsManager Physics, Vector3 Point, float Rise)
        {
            bool IsInReach = Point.Z <= Start.Z + Rise + .01f && Point.Z >= GetLowestLanding();
            // Nobody waits on a wall for its next action in a fight without turns.
            if (JumpStrike != null || !IsInReach || Encounter.RealTime || !Owner.Combat.WallHolds.CanHold())
            {
                return false;
            }

            Arc = PracticeMath.ToUnits(2f);
            for (float G = 0f; G <= PhysicsManager.WallReach; G += 1f)
            {
                for (int S = 0; S < WallSides; S++)
                {
                    float Angle = S * MathHelper.TwoPi / WallSides;
                    Landing = Point + new Vector3(MathF.Cos(Angle), MathF.Sin(Angle), 0f) * G;
                    Vector3 OwnerLanding = CombatFrame.PointForCreature(Owner, Landing, Frame);
                    PlayerCharacter BesideCreature = null;
                    if (Owner.Combat.WallHolds.HoldsOntoCreatures)
                    {
                        BesideCreature = CreatureHold.GetHeldCreature(Encounter.Fight, Owner, OwnerLanding);
                    }

                    bool IsBesideWall = BesideCreature != null || Physics.IsBesideWall(Owner, OwnerLanding);
                    if (IsBesideWall && Vector3.DistanceSquared(Start, Landing) > 1f && IsArcClear(Physics))
                    {
                        HeldCreature = BesideCreature;
                        AirEndpoint = true;
                        HoldsWall = true;
                        return true;
                    }
                }
            }

            return false;
        }

        private bool FindSurface(PhysicsManager Physics, Vector3 Point, float Rise)
        {
            AirEndpoint = false;
            HoldsWall = false;
            float LowestLanding = GetLowestLanding();
            Vector3 OwnerPoint = CombatFrame.PointForCreature(Owner, Point, Frame);
            bool HasGround = Physics.GetRestingPoint(Owner, OwnerPoint, out Vector3 Ground);
            if (!HasGround && LeavesWall)
            {
                HasGround = LandingSpace.GetGround(Owner, OwnerPoint, out Ground);
            }

            // Just over the ground, for what the body touches there not to stop the jump.
            Landing = CombatFrame.PointFromCreature(Owner, Ground, Frame) + Vector3.UnitZ * LandingClearance;
            if (!HasGround || Landing.Z > Start.Z + Rise + .01f || Landing.Z < LowestLanding)
            {
                if (!CanEndInAir || Point.Z > Start.Z + Rise + .01f || Point.Z < LowestLanding)
                {
                    return false;
                }
                Landing = Point;
                AirEndpoint = true;
            }

            Arc = PracticeMath.ToUnits(2f);
            return Vector3.DistanceSquared(Start, Landing) > 1f;
        }

        private bool IsArcClear(PhysicsManager Physics)
        {
            Vector3 From = Start;
            for (int S = 1; S <= 12; S++)
            {
                Vector3 To = ArcPoint(S / 12f);
                if (!Physics.IsTraversalStepClear(Owner, CombatFrame.PointForCreature(Owner, From, Frame), CombatFrame.PointForCreature(Owner, To, Frame)))
                {
                    return false;
                }
                From = To;
            }
            return true;
        }

        private Vector3 ArcPoint(float Progress)
        {
            Vector3 Point = Vector3.Lerp(Start, Landing, Progress);
            float Apex = Math.Max(Start.Z, Landing.Z) + Arc;
            if (Progress < .5f)
            {
                float Rise = 1f - 2f * Progress;
                Point.Z = MathHelper.Lerp(Apex, Start.Z, Rise * Rise);
            }
            else
            {
                float Fall = 2f * Progress - 1f;
                Point.Z = MathHelper.Lerp(Apex, Landing.Z, Fall * Fall);
            }
            return Point;
        }

        // The Strikes of a jump that gives several count toward the multiple attack penalty once all are made.
        private void CountHeldStrikes()
        {
            Owner.Combat.StrikesThisTurn += HeldStrikeCount;
            HeldStrikeCount = 0;
        }

        private void FinishJump(bool ReportOutcome = true)
        {
            CountHeldStrikes();
            if (Flying)
            {
                Owner.Combat.Fall.EndTraversal();
            }
            if (!Flying || !AirEndpoint)
            {
                Owner.Movement.CurrentPose = Pose.Stand;
            }

            if (Flying && !AirEndpoint)
            {
                Owner.Animation.Leap.Land();
            }
            else
            {
                Owner.Animation.Leap.End();
            }
            if (Outcome.FallProne)
            {
                Owner.Combat.Prone = true;
            }
            else if (Flying && HoldsWall)
            {
                Owner.Combat.WallHolds.NoteHold(HeldCreature);
                Encounter.HoldAirEndpoint(Owner, new EncounterWallHold());
            }

            if (ReportOutcome)
            {
                Encounter.Fight.Report(new CombatLogLine().AddCombatant(Owner).AddText(" used ").AddAction(ActionName).AddText(": " + Outcome.Result));
                if (!Flying && !Outcome.FallProne)
                {
                    Encounter.Fight.ReportOutcome(new CombatLogLine().AddText("No clear landing within reach."));
                }
            }
            if (Flying)
            {
                foreach (PlayerCharacter PassedCreature in SpaceCrossing.GetCreaturesLeaptOver(Encounter.Fight, Owner, Frame, Start, Landing))
                {
                    Owner.ActiveSpells.PlayPassingMoments(Encounter.Fight, PassedCreature);
                }
            }

            Flying = false;
            WaitingForStrike = false;
        }

        internal override void PrepareClips()
        {
            Owner.Animation.Leap.PrepareClips();
        }

        public override void OnCancel()
        {
            if (Walking)
            {
                RunUp.OnCancel();
            }
            Walking = false;
            Crouching = false;
            if (Flying)
            {
                Owner.Combat.Fall.EndTraversal();
            }
            CountHeldStrikes();
            Flying = false;
            WaitingForStrike = false;
            Owner.Animation.Leap.End();
        }

        protected override AutomatedAction Copy()
        {
            return new EncounterJumpStep(Owner, Encounter, ActionName, Jump, RunUp, RunUpFeet, Target, JumpStrike, ChooseStrike, LandingProtection);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DrawIcon(CustomSpriteBatch g, Vector2 Position)
        {
        }
    }
}
