using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent stands farther from the character than the distance, counted as a reach is, as one whose long arm strikes from beyond the adjacent squares.
    public sealed class OpponentBeyondDistanceRequirement : LifeSimRequirement
    {
        private int _DistanceFeet = 5;

        public OpponentBeyondDistanceRequirement()
            : this(null)
        {
        }

        public OpponentBeyondDistanceRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Beyond Distance", Params)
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
            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            return Opponent != null && CombatFrame.Distance(Self, Opponent) > OverworldEncounter.GetReachUnits(Self, Opponent, _DistanceFeet);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentBeyondDistanceRequirement NewRequirement = new OpponentBeyondDistanceRequirement(Params);
            NewRequirement._DistanceFeet = _DistanceFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentBeyondDistanceRequirement CopyRequirement = (OpponentBeyondDistanceRequirement)Copy;
            _DistanceFeet = CopyRequirement._DistanceFeet;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The distance the opponent must be beyond, in feet.")]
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
