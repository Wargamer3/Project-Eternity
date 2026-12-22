using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent has a weakness to the damage type, as a creature sanctified rain burns.
    public sealed class OpponentWeaknessRequirement : LifeSimRequirement
    {
        private string _DamageType = "Spirit";
        private bool _Excluded = false;

        public OpponentWeaknessRequirement()
            : this(null)
        {
        }

        public OpponentWeaknessRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Weakness", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return (Params.BattleContext.Opponent.Combat.Weakness(_DamageType) > 0) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentWeaknessRequirement NewRequirement = new OpponentWeaknessRequirement(Params);

            NewRequirement._DamageType = _DamageType;
            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentWeaknessRequirement CopyRequirement = (OpponentWeaknessRequirement)Copy;

            _DamageType = CopyRequirement._DamageType;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The damage type, as Spirit.")]
        [DefaultValue("Spirit")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        [Category("Opponent")]
        [Description("True when the opponent must have no such weakness.")]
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
