using System.ComponentModel;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The standing order of a companion or another minion in the world: it walks back beside its master once the master is farther than the follow distance.
    /// </summary>
    public sealed class FollowMasterBehavior : LifeSimBehavior
    {
        private const string FollowMasterBehaviorName = "Follow Master";

        private float _FollowDistance;

        public FollowMasterBehavior()
            : base(CharacterCompanion.FollowMasterGoal, FollowMasterBehaviorName)
        {
            _FollowDistance = 15f;
        }

        public override AIBehavior Copy()
        {
            FollowMasterBehavior Clone = new FollowMasterBehavior();
            CopyTo(Clone);
            Clone._FollowDistance = _FollowDistance;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(_FollowDistance);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            _FollowDistance = BR.ReadSingle();
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            PlayerCharacter Follower = Params.Owner;
            PlayerCharacter Master = Follower.Combat.Owner;
            MapInfo MasterChunk = Master.SharedMapContex.CurrentMapInfo;
            Vector3 FollowerInMasterFrame = ChunkOrigin.Rebase(Follower.Position, Follower.SharedMapContex.CurrentMapInfo, MasterChunk);
            if (IsWithinFollowDistance(FollowerInMasterFrame, Master))
            {
                return new List<AutomatedAction>();
            }

            return LifePlan.GoTo(Follower, MasterChunk, GetStandPoint(FollowerInMasterFrame, Master));
        }

        public override bool Tracks(out Vector3 Point)
        {
            Point = Vector3.Zero;
            PlayerCharacter Follower = Params.Owner;
            PlayerCharacter Master = Follower.Combat.Owner;
            MapInfo FollowerChunk = Follower.SharedMapContex.CurrentMapInfo;
            MapInfo MasterChunk = Master.SharedMapContex.CurrentMapInfo;
            Vector3 FollowerInMasterFrame = ChunkOrigin.Rebase(Follower.Position, FollowerChunk, MasterChunk);
            if (IsWithinFollowDistance(FollowerInMasterFrame, Master))
            {
                return false;
            }

            // A route into another chunk is taken to its end before the follower plans again, since its first leg does not end near the master.
            if (FollowerChunk != MasterChunk && Follower.Orders.TopObjective().ListRemainingStep.Count > 0)
            {
                return false;
            }

            Point = ChunkOrigin.Rebase(GetStandPoint(FollowerInMasterFrame, Master), MasterChunk, FollowerChunk);
            return true;
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            if (Params.Owner.Combat.Owner == null)
            {
                EligibilityWeight = 0;
            }
            else
            {
                EligibilityWeight = 1;
            }
        }

        private bool IsWithinFollowDistance(Vector3 FollowerInMasterFrame, PlayerCharacter Master)
        {
            Vector3 FromMaster = FollowerInMasterFrame - Master.Position;
            FromMaster.Z = 0f;
            return FromMaster.Length() <= PracticeMath.ToUnits(_FollowDistance);
        }

        // The point the follower walks to: on its side of the master, half the follow distance away, so that it does not walk into the master.
        private Vector3 GetStandPoint(Vector3 FollowerInMasterFrame, PlayerCharacter Master)
        {
            Vector3 FromMaster = FollowerInMasterFrame - Master.Position;
            FromMaster.Z = 0f;
            if (FromMaster.LengthSquared() < 0.0001f)
            {
                return Master.Position;
            }

            FromMaster.Normalize();
            return Master.Position + FromMaster * PracticeMath.ToUnits(_FollowDistance * 0.5f);
        }

        #region Properties

        [Category("Following")]
        [Description("Distance in feet past which the follower walks back beside its master. It stops half this distance away from the master.")]
        [DefaultValue(15f)]
        public float FollowDistance
        {
            get
            {
                return _FollowDistance;
            }

            set
            {
                _FollowDistance = value;
            }
        }

        #endregion
    }
}
