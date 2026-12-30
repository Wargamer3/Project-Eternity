using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a person does when someone of the household comes near, once in a while for each of them.
    /// </summary>
    public abstract class ReactionBehavior : LifeSimBehavior
    {
        // Above a shift: it takes a moment only.
        private const int ReactionWeight = 250;

        private float _Distance = 6f;
        private double _HoursBetween = 8d;
        private string _Lines = string.Empty;

        protected ReactionBehavior(string GoalName, string BehaviorName)
            : base(GoalName, BehaviorName)
        {
        }

        protected void CopyReaction(ReactionBehavior Clone)
        {
            CopyTo(Clone);
            Clone._Distance = _Distance;
            Clone._HoursBetween = _HoursBetween;
            Clone._Lines = _Lines;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(_Distance);
            BW.Write(_HoursBetween);
            BW.Write(_Lines);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            _Distance = BR.ReadSingle();
            _HoursBetween = BR.ReadDouble();
            _Lines = BR.ReadString();
        }

        // Whether the person reacts this way to someone they feel so about.
        protected abstract bool ReactsTo(Attitudes Attitude);

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            if (GetSeenPerson() != null)
            {
                EligibilityWeight = ReactionWeight;
            }
        }

        // The one of the household in sight, near enough, that the person didn't react to lately, or null.
        protected PlayerCharacter GetSeenPerson()
        {
            PlayerCharacter Owner = Params.Owner;
            if (Owner.Movement.BedRest.Active || Owner.Agreement.IsBoundToAnything() || AttitudeRules.IsOfHousehold(Owner))
            {
                return null;
            }

            // The people someone pays attention to are too near for that.
            foreach (PlayerCharacter SeenPerson in AttitudeRules.GetHousehold())
            {
                if (IsNear(SeenPerson) && SocialStep.CanMeet(Owner, SeenPerson)
                    && !Owner.Combat.RememberedCreatures.Remembers(BehaviorName, SeenPerson, Owner.SimHour) && ReactsTo(AttitudeRules.GetAttitude(Owner, SeenPerson))
                    && ConditionRules.SeesCreature(Owner, SeenPerson))
                {
                    return SeenPerson;
                }
            }

            return null;
        }

        private bool IsNear(PlayerCharacter SeenPerson)
        {
            PlayerCharacter Owner = Params.Owner;
            Vector3 Place = ChunkOrigin.Rebase(SeenPerson.Position, SeenPerson.SharedMapContex.CurrentMapInfo, Owner.SharedMapContex.CurrentMapInfo);
            return Vector3.Distance(Owner.Position, Place) <= PracticeMath.UnitsPerMeter * _Distance;
        }

        protected ReactionStep CreateReaction(PlayerCharacter SeenPerson)
        {
            return new ReactionStep(Params.Owner, SeenPerson, BehaviorName, _HoursBetween, _Lines);
        }

        #region Properties

        [Category("Reaction")]
        [Description("How near, in meters, someone of the household must be.")]
        [DefaultValue(6f)]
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

        [Category("Reaction")]
        [Description("How many hours pass before the person reacts to the same character again.")]
        [DefaultValue(8d)]
        public double HoursBetween
        {
            get
            {
                return _HoursBetween;
            }

            set
            {
                _HoursBetween = value;
            }
        }

        [Category("Reaction")]
        [Description("What the person says, one of the lines separated by |. Empty for nothing.")]
        [DefaultValue("")]
        public string Lines
        {
            get
            {
                return _Lines;
            }

            set
            {
                _Lines = value;
            }
        }

        #endregion
    }
}
