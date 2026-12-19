using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a circumstance bonus to Armor Class against ranged attacks until the character leaves its stance.
    public sealed class PassiveStanceRangedArmorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Ranged Armor";

        private int _CircumstanceArmor = 2;

        public PassiveStanceRangedArmorEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceRangedArmorEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CircumstanceArmor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CircumstanceArmor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            TraitOwner.Combat.StanceRangedArmor = Math.Max(TraitOwner.Combat.StanceRangedArmor, _CircumstanceArmor);

            return "Armor Class +" + _CircumstanceArmor + " against ranged attacks";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceRangedArmorEffect NewEffect = new PassiveStanceRangedArmorEffect(Params);

            NewEffect._CircumstanceArmor = _CircumstanceArmor;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveStanceRangedArmorEffect CopyEffect = (PassiveStanceRangedArmorEffect)Copy;

            _CircumstanceArmor = CopyEffect._CircumstanceArmor;
        }

        #region Properties

        [Category("Armor Class")]
        [Description("Circumstance bonus to Armor Class against ranged attacks while in the stance.")]
        [DefaultValue(2)]
        public int CircumstanceArmor
        {
            get
            {
                return _CircumstanceArmor;
            }

            set
            {
                _CircumstanceArmor = value;
            }
        }

        #endregion
    }
}
