using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The status bonuses the spell gives become this one, when it is better. Added at the Shapes Spell moment, or at the Spell Cast moment after the effects that give the
    // bonuses.
    public sealed class SpellStatusBonusBecomesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Status Bonus Becomes";

        private int _Value = 2;

        public SpellStatusBonusBecomesEffect()
            : base(Name, false)
        {
        }

        public SpellStatusBonusBecomesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Value = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Value);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            for (int M = 0; M < LastingSpell.ListModifier.Count; M++)
            {
                ActiveSpellModifier OwnModifier = LastingSpell.ListModifier[M];
                if (OwnModifier.Kind == "Status" && OwnModifier.Value > 0 && OwnModifier.Value < _Value)
                {
                    LastingSpell.ListModifier[M] = new ActiveSpellModifier(OwnModifier.Kind, _Value, OwnModifier.Rolls);
                }
            }

            for (int S = 0; S < LastingSpell.ListSaveModifier.Count; S++)
            {
                ActiveSpellSaveModifier OwnModifier = LastingSpell.ListSaveModifier[S];
                if (OwnModifier.Modifier > 0 && OwnModifier.Modifier < _Value)
                {
                    LastingSpell.ListSaveModifier[S] = new ActiveSpellSaveModifier(OwnModifier.TraitPath, _Value);
                }
            }

            return "Status bonus " + _Value;
        }

        protected override BaseEffect DoCopy()
        {
            SpellStatusBonusBecomesEffect NewEffect = new SpellStatusBonusBecomesEffect(Params);
            NewEffect._Value = _Value;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStatusBonusBecomesEffect CopyEffect = (SpellStatusBonusBecomesEffect)Copy;
            _Value = CopyEffect._Value;
        }

        #region Properties

        [Category("Bonus")]
        [Description("The status bonus.")]
        [DefaultValue(2)]
        public int Value
        {
            get
            {
                return _Value;
            }

            set
            {
                _Value = value;
            }
        }

        #endregion
    }
}
