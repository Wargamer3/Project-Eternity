using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The dice of the Hit Points the spell restores, or of the damage its healing deals to those it harms, become as large as these, as the hands of a healer make them.
    public sealed class SpellHealingDieEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Healing Die";

        private int _DiceFaces = 10;

        public SpellHealingDieEffect()
            : base(Name, false)
        {
        }

        public SpellHealingDieEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<DamageExpression> ListHealing = Params.SpellCastContext.ListHealing;
            for (int H = 0; H < ListHealing.Count; H++)
            {
                DamageExpression LargerHealing = ListHealing[H];
                LargerHealing.Faces = Math.Max(LargerHealing.Faces, _DiceFaces);
                ListHealing[H] = LargerHealing;
            }

            return "Heals with d" + _DiceFaces;
        }

        protected override BaseEffect DoCopy()
        {
            SpellHealingDieEffect NewEffect = new SpellHealingDieEffect(Params);
            NewEffect._DiceFaces = _DiceFaces;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHealingDieEffect CopyEffect = (SpellHealingDieEffect)Copy;
            _DiceFaces = CopyEffect._DiceFaces;
        }

        #region Properties

        [Category("Healing")]
        [Description("Faces of each die of the healing. Dice that are already larger stay as they are.")]
        [DefaultValue(10)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }

            set
            {
                _DiceFaces = value;
            }
        }

        #endregion
    }
}
