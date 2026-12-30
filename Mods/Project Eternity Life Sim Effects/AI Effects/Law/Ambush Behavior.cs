using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// In a town that hates the household, residents who find one of its characters alone and badly hurt attack them.
    /// </summary>
    public sealed class AmbushBehavior : ReactionBehavior
    {
        private const string AmbushGoalName = "Ambush";
        private const string AmbushBehaviorName = "Ambush";
        private const double FeudHours = 2d;

        private int _HitPointPercent = 40;
        private int _LeastResidents = 2;

        public AmbushBehavior()
            : base(AmbushGoalName, AmbushBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            AmbushBehavior Clone = new AmbushBehavior();
            CopyReaction(Clone);
            Clone._HitPointPercent = _HitPointPercent;
            Clone._LeastResidents = _LeastResidents;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(_HitPointPercent);
            BW.Write(_LeastResidents);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            _HitPointPercent = BR.ReadInt32();
            _LeastResidents = BR.ReadInt32();
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            TownPerson Resident = WorkSchedule.GetPerson(Params.Owner);
            if (!Map.HasCrimes || Resident == null || Resident.Town < 0 || TownLife.Book.Towns[Resident.Town].Reputation.GetTier() > ReputationTier.Tiers.Hated)
            {
                return;
            }

            PlayerCharacter SeenPerson = GetSeenPerson();
            if (SeenPerson != null && SeenPerson.CurrentHP * 100 <= SeenPerson.MaxHP * _HitPointPercent && GetAccomplices(SeenPerson).Count >= _LeastResidents)
            {
                base.UpdatePrecondition(Event, Map);
            }
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            PlayerCharacter SeenPerson = GetSeenPerson();
            if (SeenPerson != null)
            {
                foreach (PlayerCharacter Accomplice in GetAccomplices(SeenPerson))
                {
                    Accomplice.RelationshipWith(SeenPerson).StartFeud(Accomplice.SimHour + FeudHours);
                }

                ListStep.Add(CreateReaction(SeenPerson));
            }

            return ListStep;
        }

        protected override bool ReactsTo(Attitudes Attitude)
        {
            return Attitude <= Attitudes.Unfriendly;
        }

        // The residents who see the character and feel the same, this one included.
        private static List<PlayerCharacter> GetAccomplices(PlayerCharacter SeenPerson)
        {
            List<PlayerCharacter> ListAccomplice = new List<PlayerCharacter>();
            foreach (PlayerCharacter Observer in WitnessSight.GetWitnesses(SeenPerson, null))
            {
                if (AttitudeRules.GetAttitude(Observer, SeenPerson) <= Attitudes.Unfriendly)
                {
                    ListAccomplice.Add(Observer);
                }
            }

            return ListAccomplice;
        }

        #region Properties

        [Category("Ambush")]
        [Description("The share of their Hit Points the character has left at the most.")]
        [DefaultValue(40)]
        public int HitPointPercent
        {
            get
            {
                return _HitPointPercent;
            }

            set
            {
                _HitPointPercent = value;
            }
        }

        [Category("Ambush")]
        [Description("How many residents must be there.")]
        [DefaultValue(2)]
        public int LeastResidents
        {
            get
            {
                return _LeastResidents;
            }

            set
            {
                _LeastResidents = value;
            }
        }

        #endregion
    }
}
