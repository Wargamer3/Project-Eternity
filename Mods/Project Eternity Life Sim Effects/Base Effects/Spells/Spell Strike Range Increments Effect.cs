using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last Strike of the spell is only made against a target within some range increments of its ranged weapon. Runs at the Spell Cast moment, after the Strike.
    public sealed class SpellStrikeRangeIncrementsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Range Increments";

        private int _RangeIncrements = 1;

        public SpellStrikeRangeIncrementsEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeRangeIncrementsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeIncrements = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeIncrements);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<SpellStrikeRules> ListStrike = Params.SpellCastContext.ListStrike;
            if (ListStrike.Count > 0)
            {
                ListStrike[ListStrike.Count - 1].RangeIncrements = _RangeIncrements;
            }

            return "Within " + _RangeIncrements + " range increments";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeRangeIncrementsEffect NewEffect = new SpellStrikeRangeIncrementsEffect(Params);
            NewEffect._RangeIncrements = _RangeIncrements;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeRangeIncrementsEffect CopyEffect = (SpellStrikeRangeIncrementsEffect)Copy;
            _RangeIncrements = CopyEffect._RangeIncrements;
        }

        #region Properties

        [Category("Strike")]
        [Description("How many range increments away the target can be.")]
        [DefaultValue(1)]
        public int RangeIncrements
        {
            get
            {
                return _RangeIncrements;
            }
            set
            {
                _RangeIncrements = value;
            }
        }

        #endregion
    }
}
