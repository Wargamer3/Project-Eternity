using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the opponent is in deep water, as one that hears the song of those who live there.
    public sealed class OpponentSwimmingRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentSwimmingRequirement()
            : this(null)
        {
        }

        public OpponentSwimmingRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Swimming", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return EncounterWater.IsInWater(Params.BattleContext.Opponent) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentSwimmingRequirement NewRequirement = new OpponentSwimmingRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentSwimmingRequirement CopyRequirement = (OpponentSwimmingRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Creature")]
        [Description("True for an opponent out of the water instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }

            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
