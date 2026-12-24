using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a circumstance bonus to Armor Class until the character leaves its stance.
    public sealed class PassiveStanceArmorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Armor";

        private int _CircumstanceArmor = 2;

        public PassiveStanceArmorEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceArmorEffect(LifeSimCharacterParams Params)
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
            TraitOwner.Combat.StanceArmor = Math.Max(TraitOwner.Combat.StanceArmor, _CircumstanceArmor);

            return "AC +" + _CircumstanceArmor;
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceArmorEffect NewEffect = new PassiveStanceArmorEffect(Params);
            NewEffect._CircumstanceArmor = _CircumstanceArmor;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveStanceArmorEffect CopyEffect = (PassiveStanceArmorEffect)Copy;
            _CircumstanceArmor = CopyEffect._CircumstanceArmor;
        }

        #region Properties

        [Category("Armor")]
        [Description("Circumstance bonus to Armor Class while in the stance.")]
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
