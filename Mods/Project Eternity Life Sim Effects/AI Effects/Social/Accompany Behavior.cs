using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Someone who agreed to come along stays near the person who asked, until the agreement ends or that person is too far away.
    /// </summary>
    public sealed class AccompanyBehavior : LifeSimBehavior
    {
        private const string AccompanyGoalName = "Accompany";
        private const string AccompanyBehaviorName = "Accompany";
        private const double StaySeconds = .5d;
        // Above a shift.
        private const int AgreementWeight = 300;

        private readonly PursuedPlace LeaderPlace;
        private float _Distance = 2.5f;
        private float _LongestDistance = 60f;
        private float _RunDistance = 5f;

        public AccompanyBehavior()
            : base(AccompanyGoalName, AccompanyBehaviorName)
        {
            LeaderPlace = new PursuedPlace();
        }

        public override AIBehavior Copy()
        {
            AccompanyBehavior Clone = new AccompanyBehavior();
            CopyTo(Clone);
            Clone._Distance = _Distance;
            Clone._LongestDistance = _LongestDistance;
            Clone._RunDistance = _RunDistance;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(_Distance);
            BW.Write(_LongestDistance);
            BW.Write(_RunDistance);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            _Distance = BR.ReadSingle();
            _LongestDistance = BR.ReadSingle();
            _RunDistance = BR.ReadSingle();
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Follower = Params.Owner;
            PlayerCharacter Leader = Follower.Agreement.Asker;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            // What was agreed can end while the way is planned again.
            if (Leader == null)
            {
                ListStep.Add(new WaitAction(Follower, StaySeconds));
                return ListStep;
            }

            if (GetFlatOffset(Leader).Length() <= PracticeMath.UnitsPerMeter * _Distance)
            {
                ListStep.Add(new StayBesideStep(Follower, Leader, _Distance));
                return ListStep;
            }

            if (!CharacterJourney.AppendTravelSteps(Follower, Leader.SharedMapContex.CurrentMapInfo, GetStandPoint(Leader), ListStep, null, null, false))
            {
                ListStep.Clear();
                ListStep.Add(new WaitAction(Follower, StaySeconds));
                return ListStep;
            }

            LeaderPlace.NotePlan(Leader);
            if (GetFlatOffset(Leader).Length() > PracticeMath.UnitsPerMeter * _RunDistance)
            {
                foreach (AutomatedAction TravelStep in ListStep)
                {
                    TravelStep.Hurry();
                }
            }

            ListStep.Add(new StayBesideStep(Follower, Leader, _Distance));
            return StanceSequence.Splice(Follower.Movement.CurrentPose, ListStep);
        }

        public override bool Tracks(out Vector3 Point)
        {
            Point = Vector3.Zero;
            PlayerCharacter Leader = Params.Owner.Agreement.Asker;
            if (Leader == null || GetFlatOffset(Leader).Length() <= PracticeMath.UnitsPerMeter * _Distance || !LeaderPlace.NeedsNewPlan(Params.Owner, Leader))
            {
                return false;
            }

            Point = ChunkOrigin.Rebase(GetStandPoint(Leader), Leader.SharedMapContex.CurrentMapInfo, Params.Owner.SharedMapContex.CurrentMapInfo);
            return true;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            CharacterAgreement Agreement = Params.Owner.Agreement;
            if (Agreement.IsBoundTo(BehaviorName) && Agreement.Asker.SharedMapContex.CurrentMapInfo != null
                && GetFlatOffset(Agreement.Asker).Length() <= PracticeMath.UnitsPerMeter * _LongestDistance)
            {
                EligibilityWeight = AgreementWeight;
            }
        }

        // From the leader to the follower, in the frame of the leader.
        private Vector3 GetFlatOffset(PlayerCharacter Leader)
        {
            PlayerCharacter Follower = Params.Owner;
            Vector3 Offset = ChunkOrigin.Rebase(Follower.Position, Follower.SharedMapContex.CurrentMapInfo, Leader.SharedMapContex.CurrentMapInfo) - Leader.Position;
            Offset.Z = 0f;
            return Offset;
        }

        // On the side the follower comes from, so it doesn't walk into the leader.
        private Vector3 GetStandPoint(PlayerCharacter Leader)
        {
            Vector3 Offset = GetFlatOffset(Leader);
            if (Offset.LengthSquared() < 1f)
            {
                return Leader.Position;
            }

            return Leader.Position + Vector3.Normalize(Offset) * PracticeMath.UnitsPerMeter * _Distance * .5f;
        }

        #region Properties

        [Category("Behavior")]
        [Description("How far, in meters, the leader can be before the person walks up to them again.")]
        [DefaultValue(2.5f)]
        public float Distance
        {
            get
            {
                return _Distance;
            }

            set
            {
                _Distance = value;
            }
        }

        [Category("Behavior")]
        [Description("Beyond this distance, in meters, the person gives up and goes back to their day.")]
        [DefaultValue(60f)]
        public float LongestDistance
        {
            get
            {
                return _LongestDistance;
            }

            set
            {
                _LongestDistance = value;
            }
        }

        [Category("Behavior")]
        [Description("Beyond this distance, in meters, the person runs.")]
        [DefaultValue(5f)]
        public float RunDistance
        {
            get
            {
                return _RunDistance;
            }

            set
            {
                _RunDistance = value;
            }
        }

        #endregion
    }
}
