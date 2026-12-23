using System.IO;
using System.ComponentModel;
using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Temporary Hit Points the creature the spell affects gains from the level of the spell user, kept while the spell lasts. Runs at the Spell Cast moment.
    public sealed class SpellTemporaryHitPointsPerLevelEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Temporary Hit Points Per Level";

        private int _AmountPerLevel = 1;

        public SpellTemporaryHitPointsPerLevelEffect()
            : base(Name, false)
        {
        }

        public SpellTemporaryHitPointsPerLevelEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AmountPerLevel = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AmountPerLevel);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int Amount = _AmountPerLevel * SpellCastContext.LastingSpell.SpellUser.Level;
            SpellCastContext.TemporaryHitPoints = Amount;
            // Temporary Hit Points do not add up: a lower amount of the same spell gives way.
            SpellCastContext.LastingSpell.TemporaryHitPoints = Math.Max(SpellCastContext.LastingSpell.TemporaryHitPoints, Amount);
            return Amount + " temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTemporaryHitPointsPerLevelEffect NewEffect = new SpellTemporaryHitPointsPerLevelEffect(Params);
            NewEffect._AmountPerLevel = _AmountPerLevel;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTemporaryHitPointsPerLevelEffect CopyEffect = (SpellTemporaryHitPointsPerLevelEffect)Copy;
            _AmountPerLevel = CopyEffect._AmountPerLevel;
        }

        #region Properties

        [Category("Temporary Hit Points")]
        [Description("Temporary Hit Points for each level of the spell user.")]
        [DefaultValue(1)]
        public int AmountPerLevel
        {
            get
            {
                return _AmountPerLevel;
            }
            set
            {
                _AmountPerLevel = value;
            }
        }

        #endregion
    }
}
