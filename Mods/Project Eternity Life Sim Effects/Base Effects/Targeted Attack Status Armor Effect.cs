using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction of the character gives it a status bonus to its Armor Class against the spell attack.
    public sealed class TargetedAttackStatusArmorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Status Armor";

        private int _StatusArmor = 1;

        public TargetedAttackStatusArmorEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackStatusArmorEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StatusArmor = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_StatusArmor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            TargetedAttackReaction UsedReaction = Params.TargetedAttackContext.UsedReaction;
            UsedReaction.StatusArmor = Math.Max(UsedReaction.StatusArmor, _StatusArmor);
            return "+" + _StatusArmor + " status Armor Class";
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackStatusArmorEffect NewEffect = new TargetedAttackStatusArmorEffect(Params);
            NewEffect._StatusArmor = _StatusArmor;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TargetedAttackStatusArmorEffect CopyEffect = (TargetedAttackStatusArmorEffect)Copy;
            _StatusArmor = CopyEffect._StatusArmor;
        }

        #region Properties

        [Category("Armor")]
        [Description("The bonus.")]
        [DefaultValue(1)]
        public int StatusArmor
        {
            get
            {
                return _StatusArmor;
            }

            set
            {
                _StatusArmor = value;
            }
        }

        #endregion
    }
}
