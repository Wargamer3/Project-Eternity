using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent stands within the distance of the character, counted as a reach is (a diagonal neighbor is within 5 feet), as a creature
    // that enters a space within 5 feet.
    public sealed class OpponentWithinDistanceRequirement : LifeSimRequirement
    {
        private int _DistanceFeet = 5;

        public OpponentWithinDistanceRequirement()
            : this(null)
        {
        }

        public OpponentWithinDistanceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Within Distance", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return CombatFrame.Distance(Self, Opponent) <= OverworldEncounter.GetReachUnits(Self, Opponent, _DistanceFeet);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentWithinDistanceRequirement NewRequirement = new OpponentWithinDistanceRequirement(Params);

            NewRequirement._DistanceFeet = _DistanceFeet;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentWithinDistanceRequirement CopyRequirement = (OpponentWithinDistanceRequirement)Copy;

            _DistanceFeet = CopyRequirement._DistanceFeet;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The farthest the opponent can stand from the character, in feet.")]
        [DefaultValue(5)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }
            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
