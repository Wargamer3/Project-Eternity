using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction of the character gives it a circumstance bonus to its Armor Class against the attack.
    // The skills that follow this effect are activated when that attack has missed.
    public sealed class TargetedAttackCircumstanceArmorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Circumstance Armor";

        private int _CircumstanceArmor = 0;

        public TargetedAttackCircumstanceArmorEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackCircumstanceArmorEffect(LifeSimCharacterParams Params)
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
            TargetedAttackReaction UsedReaction = Params.TargetedAttackContext.UsedReaction;
            UsedReaction.CircumstanceArmor = Math.Max(UsedReaction.CircumstanceArmor, _CircumstanceArmor);
            UsedReaction.ListActiveSkill.AddRange(ListFollowingSkill);

            return "+" + _CircumstanceArmor + " circumstance Armor Class";
        }

        // The AI raises its Armor Class whenever the reaction's trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackCircumstanceArmorEffect NewEffect = new TargetedAttackCircumstanceArmorEffect(Params);

            NewEffect._CircumstanceArmor = _CircumstanceArmor;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TargetedAttackCircumstanceArmorEffect CopyEffect = (TargetedAttackCircumstanceArmorEffect)Copy;

            _CircumstanceArmor = CopyEffect._CircumstanceArmor;
        }

        #region Properties

        [Category("Reaction")]
        [Description("Circumstance bonus to the Armor Class of the character against the attack.")]
        [DefaultValue(0)]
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
