using System.IO;
using System;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the reaction reaches (SaveReaction) take less of the damage of the effect saved against once their resistances applied, as a barrier of earth
    // between them and its source. Added at the Before Save moment.
    public sealed class SaveReactionDamageReductionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Reaction Damage Reduction";

        private int _Amount = 2;

        public SaveReactionDamageReductionEffect()
            : base(Name, false)
        {
        }

        public SaveReactionDamageReductionEffect(LifeSimCharacterParams Params)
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
            SaveReaction UsedReaction = Params.SaveContext.UsedReaction;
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
            SaveReactionDamageReductionEffect NewEffect = new SaveReactionDamageReductionEffect(Params);

            NewEffect._Amount = _Amount;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveReactionDamageReductionEffect CopyEffect = (SaveReactionDamageReductionEffect)Copy;

            _Amount = CopyEffect._Amount;
        }

        #region Properties

        [Category("Damage")]
        [Description("How much less damage the creatures take.")]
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
