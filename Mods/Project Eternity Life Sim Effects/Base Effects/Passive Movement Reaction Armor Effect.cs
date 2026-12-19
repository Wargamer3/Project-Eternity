using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives a circumstance bonus to Armor Class against the reactions the movement of the character triggers.
    public sealed class PassiveMovementReactionArmorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Movement Reaction Armor";

        private int _CircumstanceArmor = 4;

        public PassiveMovementReactionArmorEffect()
            : base(Name, false)
        {
        }

        public PassiveMovementReactionArmorEffect(LifeSimCharacterParams Params)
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
            TraitOwner.Combat.MovementReactionArmor = Math.Max(TraitOwner.Combat.MovementReactionArmor, _CircumstanceArmor);

            return "Armor Class +" + _CircumstanceArmor + " against reactions to movement";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveMovementReactionArmorEffect NewEffect = new PassiveMovementReactionArmorEffect(Params);

            NewEffect._CircumstanceArmor = _CircumstanceArmor;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveMovementReactionArmorEffect CopyEffect = (PassiveMovementReactionArmorEffect)Copy;

            _CircumstanceArmor = CopyEffect._CircumstanceArmor;
        }

        #region Properties

        [Category("Armor Class")]
        [Description("Circumstance bonus to Armor Class against reactions triggered by the movement of the character.")]
        [DefaultValue(4)]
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
