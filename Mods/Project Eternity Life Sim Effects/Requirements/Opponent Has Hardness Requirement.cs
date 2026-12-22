using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent has Hardness, as a golem, or none when excluded.
    public sealed class OpponentHasHardnessRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public OpponentHasHardnessRequirement()
            : this(null)
        {
        }

        public OpponentHasHardnessRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Has Hardness", Params)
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

            return (Params.BattleContext.Opponent.Combat.Hardness > 0) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHasHardnessRequirement NewRequirement = new OpponentHasHardnessRequirement(Params);

            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentHasHardnessRequirement CopyRequirement = (OpponentHasHardnessRequirement)Copy;

            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("True when the opponent must have no Hardness.")]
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
