using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class EncounterPairedMovement
    {
        private readonly PlayerCharacter Mover;
        private readonly PlayerCharacter Partner;
        private readonly PhysicsManager Physics;
        // The creatures without a body of their own in the physics of the world, which have one for the time of the movement.
        private readonly List<PlayerCharacter> ListLentBody;
        // The chunks whose frames the mover's and the partner's positions are in: where each stood as the movement began. Either may cross into another chunk.
        private readonly MapInfo MoverFrame;
        private readonly MapInfo PartnerFrame;
        private readonly Vector3 StartMover;
        private readonly Vector3 StartPartner;
        private Vector3 MoverPosition;
        private Vector3 PartnerPosition;
        private Vector3 MoverSegmentStart;
        private Vector3 PartnerSegmentStart;
        private Vector3 MoverSegmentOffset;
        private Vector3 PartnerSegmentOffset;
        private float TravelTime;
        private float Elapsed;
        private bool Released;

        // A segment is one move of both bodies. SegmentReachedDestination is read once SegmentInProgress is cleared.
        public bool SegmentInProgress;
        public bool SegmentReachedDestination;
        // Landed is read once LandingInProgress is cleared: false when the movement was released before both bodies came to rest.
        public bool LandingInProgress;
        public bool Landed;

        internal EncounterPairedMovement(PlayerCharacter Mover, PlayerCharacter Partner)
        {
            this.Mover = Mover;
            this.Partner = Partner;
            Physics = Mover.Movement.Physics;
            ListLentBody = new List<PlayerCharacter>();
            LendBody(Mover);
            LendBody(Partner);
            MoverFrame = CombatFrame.FrameOf(Mover);
            PartnerFrame = CombatFrame.FrameOf(Partner);
            StartMover = Mover.Position;
            StartPartner = Partner.Position;
            MoverPosition = StartMover;
            PartnerPosition = StartPartner;
            Mover.Combat.Fall.BeginTraversal(Mover, StartMover.Z, null);
            Partner.Combat.Fall.BeginTraversal(Partner, StartPartner.Z, null);
            Mover.Movement.CurrentPose = Pose.MidAir;
            Partner.Movement.CurrentPose = Pose.MidAir;
        }

        public bool IsMoving(PlayerCharacter Character)
        {
            return Character == Mover || Character == Partner;
        }

        internal static bool HasClearPath(PlayerCharacter Mover, PlayerCharacter Partner, Vector3 Offset)
        {
            return HasClearPath(Mover, Partner, Offset, Offset);
        }

        private static bool HasClearPath(PlayerCharacter Mover, PlayerCharacter Partner, Vector3 MoverOffset, Vector3 PartnerOffset)
        {
            // The world moves bodies only once one of them is there, as that of a player's character.
            bool HasBody = Mover.Movement.PhysicsDriven || Partner.Movement.PhysicsDriven;
            return HasBody && !Mover.Movement.IgnoreTownSolids && !Partner.Movement.IgnoreTownSolids && Mover.Movement.Physics == Partner.Movement.Physics
                && Mover.Movement.Physics.IsTraversalStepClear(Mover, Mover.Position, Mover.Position + MoverOffset, Partner)
                && Partner.Movement.Physics.IsTraversalStepClear(Partner, Partner.Position, Partner.Position + PartnerOffset, Mover);
        }

        private void LendBody(PlayerCharacter Character)
        {
            if (!Character.Movement.PhysicsDriven)
            {
                Physics.Adopt(Character);
                ListLentBody.Add(Character);
            }
        }

        private void TakeBodiesBack()
        {
            foreach (PlayerCharacter LentCreature in ListLentBody)
            {
                Physics.Release(LentCreature);
            }

            ListLentBody.Clear();
        }

        public bool CanMoveBy(Vector3 Offset)
        {
            return !Released && !SegmentInProgress && HasClearPath(Mover, Partner, Offset);
        }

        /// <summary>Starts moving both bodies by the offset. False when the segment cannot start.</summary>
        public bool MoveBy(Vector3 Offset, float Seconds)
        {
            return MoveBy(Offset, Offset, Seconds);
        }

        private bool MoveBy(Vector3 MoverOffset, Vector3 PartnerOffset, float Seconds)
        {
            if (Released || SegmentInProgress || !HasClearPath(Mover, Partner, MoverOffset, PartnerOffset))
            {
                return false;
            }

            MoverSegmentStart = MoverPosition;
            PartnerSegmentStart = PartnerPosition;
            MoverSegmentOffset = MoverOffset;
            PartnerSegmentOffset = PartnerOffset;
            TravelTime = Seconds;
            Elapsed = 0f;
            SegmentInProgress = true;
            SegmentReachedDestination = false;
            return true;
        }

        /// <summary>Starts moving both bodies back to where the movement began. False when the segment cannot start.</summary>
        public bool ReturnToStart(float Seconds)
        {
            return MoveBy(StartMover - MoverPosition, StartPartner - PartnerPosition, Seconds);
        }

        /// <summary>Starts moving the partner back to its start and the mover within reach of it. False when the segment cannot start.</summary>
        public bool ReturnBesidePartner(float Seconds, float Reach)
        {
            if (Released)
            {
                return false;
            }
            Vector3 AwayFromPartner = StartMover - ChunkOrigin.Rebase(StartPartner, PartnerFrame, MoverFrame);
            AwayFromPartner.Z = 0f;
            float Distance = AwayFromPartner.Length();
            if (Distance > Reach)
            {
                Vector3 Landing = ChunkOrigin.Rebase(StartPartner, PartnerFrame, MoverFrame) + AwayFromPartner * (Reach / Distance);
                Landing.Z = StartMover.Z;
                if (Physics.GetJumpGround(Mover, CombatFrame.PointForCreature(Mover, Landing, MoverFrame), out Vector3 Ground))
                {
                    Landing = CombatFrame.PointFromCreature(Mover, Ground, MoverFrame);
                }
                Vector3 MoverOffset = Landing - MoverPosition;
                Vector3 PartnerOffset = StartPartner - PartnerPosition;
                if (HasClearPath(Mover, Partner, MoverOffset, PartnerOffset))
                {
                    return MoveBy(MoverOffset, PartnerOffset, Seconds);
                }
            }
            return ReturnToStart(Seconds);
        }

        internal bool IsComplete => Released && !LandingInProgress;

        internal void Update(GameTime Time)
        {
            if (Released)
            {
                if (LandingInProgress)
                {
                    RebaseGrappleAnchors();
                    if (!IsFalling(Mover) && !IsFalling(Partner))
                    {
                        CompleteLanding(true);
                    }
                }
                return;
            }
            if (Mover.Combat.CombatEncounter == null || Partner.Combat.CombatEncounter != Mover.Combat.CombatEncounter
                || !Mover.Movement.PhysicsDriven || !Partner.Movement.PhysicsDriven || Mover.Movement.Physics != Physics || Partner.Movement.Physics != Physics)
            {
                Release();
                return;
            }
            if (!SegmentInProgress)
            {
                return;
            }

            Elapsed = Math.Min(TravelTime, Elapsed + Convert.ToSingle(Time.ElapsedGameTime.TotalSeconds));
            float Progress = Elapsed / TravelTime;
            Vector3 NextMoverPosition = MoverSegmentStart + MoverSegmentOffset * Progress;
            Vector3 NextPartnerPosition = PartnerSegmentStart + PartnerSegmentOffset * Progress;
            if (!HasClearPath(Mover, Partner, NextMoverPosition - MoverPosition, NextPartnerPosition - PartnerPosition))
            {
                CompleteSegment(false);
                return;
            }

            Physics.MoveTraversalBody(Mover, CombatFrame.PointForCreature(Mover, NextMoverPosition, MoverFrame));
            Physics.MoveTraversalBody(Partner, CombatFrame.PointForCreature(Partner, NextPartnerPosition, PartnerFrame));
            RebaseGrappleAnchors();
            Mover.Combat.Fall.NotePosition(Mover, MoverPosition.Z);
            Partner.Combat.Fall.NotePosition(Partner, PartnerPosition.Z);
            if (Elapsed >= TravelTime)
            {
                CompleteSegment(true);
            }
        }

        // A grapple hold anchors where its grappler stood, in the grappler's frame: the anchors follow the bodies, which keep their positions in their starting frames.
        private void RebaseGrappleAnchors()
        {
            Partner.Combat.MoveGrappleAnchor(Mover, CombatFrame.PointForCreature(Mover, MoverPosition, MoverFrame));
            Mover.Combat.MoveGrappleAnchor(Partner, CombatFrame.PointForCreature(Partner, PartnerPosition, PartnerFrame));
            MoverPosition = CombatFrame.PositionIn(Mover, MoverFrame);
            PartnerPosition = CombatFrame.PositionIn(Partner, PartnerFrame);
        }

        internal bool HoldForPhysics(PlayerCharacter Character, PhysicsManager CurrentPhysics)
        {
            if (Released || CurrentPhysics != Physics)
            {
                return false;
            }
            if (Character == Mover)
            {
                Physics.MoveTraversalBody(Mover, CombatFrame.PointForCreature(Mover, MoverPosition, MoverFrame));
                return true;
            }
            if (Character == Partner)
            {
                Physics.MoveTraversalBody(Partner, CombatFrame.PointForCreature(Partner, PartnerPosition, PartnerFrame));
                return true;
            }
            return false;
        }

        /// <summary>Lets both bodies fall and waits for them to come to rest. False when the movement was already released.</summary>
        public bool Land(JumpLandingProtection MoverProtection = null)
        {
            if (Released)
            {
                return false;
            }

            LandingInProgress = true;
            Landed = false;
            ReleaseBodies(MoverProtection);
            return true;
        }

        public void Release()
        {
            ReleaseBodies(null);
            if (LandingInProgress)
            {
                CompleteLanding(false);
            }
            else
            {
                TakeBodiesBack();
            }
        }

        private void ReleaseBodies(JumpLandingProtection MoverProtection)
        {
            if (!Released)
            {
                Released = true;
                Mover.Combat.Fall.EndTraversal(MoverProtection);
                Partner.Combat.Fall.EndTraversal();
                StandIfSupported(Mover);
                StandIfSupported(Partner);
                if (SegmentInProgress)
                {
                    CompleteSegment(false);
                }
            }
        }

        private bool IsFalling(PlayerCharacter Character)
        {
            return Character.Combat.CombatEncounter != null && Character.Movement.PhysicsDriven && Character.Movement.Physics == Physics && Character.Combat.Fall.IsFalling;
        }

        private void CompleteLanding(bool BodiesCameToRest)
        {
            LandingInProgress = false;
            Landed = BodiesCameToRest;
            TakeBodiesBack();
        }

        private void StandIfSupported(PlayerCharacter Character)
        {
            if (Character.CurrentHP > 0 && Character.Movement.PhysicsDriven && Character.Movement.Physics == Physics && Physics.HasGroundSupport(Character))
            {
                Character.Movement.CurrentPose = Pose.Stand;
            }
        }

        private void CompleteSegment(bool ReachedDestination)
        {
            SegmentInProgress = false;
            SegmentReachedDestination = ReachedDestination;
        }
    }
}
