using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage of the Strikes the spell has its user make is combined, for the weaknesses and the resistances of a creature that several of them hit. Runs at the Spell Cast
    // moment.
    public sealed class SpellStrikesCombineDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strikes Combine Damage";

        private bool _AddsPrecisionOnce = false;

        public SpellStrikesCombineDamageEffect()
            : base(Name, false)
        {
        }

        public SpellStrikesCombineDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AddsPrecisionOnce = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AddsPrecisionOnce);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.CombinesStrikeDamage = true;
            Params.SpellCastContext.AddsPrecisionOnce = _AddsPrecisionOnce;
            return "Combines the damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikesCombineDamageEffect NewEffect = new SpellStrikesCombineDamageEffect(Params);
            NewEffect._AddsPrecisionOnce = _AddsPrecisionOnce;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikesCombineDamageEffect CopyEffect = (SpellStrikesCombineDamageEffect)Copy;
            _AddsPrecisionOnce = CopyEffect._AddsPrecisionOnce;
        }

        #region Properties

        [Category("Damage")]
        [Description("The precision damage counts for one of the hits alone.")]
        [DefaultValue(false)]
        public bool AddsPrecisionOnce
        {
            get
            {
                return _AddsPrecisionOnce;
            }
            set
            {
                _AddsPrecisionOnce = value;
            }
        }

        #endregion
    }
}
