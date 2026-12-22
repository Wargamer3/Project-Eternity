using System.IO;
using System;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The target of the attack takes less of its damage once its resistances applied, as a barrier of earth between it and the attacker. Added at a moment of
    // the reactions to an attack.
    public sealed class TargetedAttackDamageReductionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Damage Reduction";

        private int _Amount = 2;

        public TargetedAttackDamageReductionEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackDamageReductionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            TargetedAttackReaction UsedReaction = Params.TargetedAttackContext.UsedReaction;
            UsedReaction.DamageReduction = Math.Max(UsedReaction.DamageReduction, _Amount);

            return "Damage reduction";
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackDamageReductionEffect NewEffect = new TargetedAttackDamageReductionEffect(Params);

            NewEffect._Amount = _Amount;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TargetedAttackDamageReductionEffect CopyEffect = (TargetedAttackDamageReductionEffect)Copy;

            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Damage")]
        [Description("How much less damage the target takes.")]
        [DefaultValue(2)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        #endregion
    }
}
