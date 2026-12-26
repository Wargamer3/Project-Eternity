using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a circumstance bonus to its own initiative rolls.
    public sealed class PassiveInitiativeBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Initiative Bonus";

        private int _Bonus = 2;

        public PassiveInitiativeBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveInitiativeBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.OwnInitiativeBonus = Math.Max(Combat.OwnInitiativeBonus, _Bonus);
            return "Initiative +" + _Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveInitiativeBonusEffect NewEffect = new PassiveInitiativeBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveInitiativeBonusEffect CopyEffect = (PassiveInitiativeBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Initiative")]
        [Description("The circumstance bonus. The highest one counts, with the warnings of its allies.")]
        [DefaultValue(2)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
