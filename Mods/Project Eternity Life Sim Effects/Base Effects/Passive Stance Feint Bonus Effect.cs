using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a circumstance bonus to Feint checks until the character leaves its stance.
    public sealed class PassiveStanceFeintBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Feint Bonus";

        private int _Bonus;

        public PassiveStanceFeintBonusEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceFeintBonusEffect(LifeSimCharacterParams Params)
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
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            TraitOwner.Combat.StanceFeintBonus = Math.Max(TraitOwner.Combat.StanceFeintBonus, _Bonus);

            return "Feint +" + _Bonus;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceFeintBonusEffect NewEffect = new PassiveStanceFeintBonusEffect(Params);

            NewEffect._Bonus = _Bonus;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveStanceFeintBonusEffect CopyEffect = (PassiveStanceFeintBonusEffect)Copy;

            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Feint")]
        [Description("Circumstance bonus to Feint checks while in the stance.")]
        [DefaultValue(0)]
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
