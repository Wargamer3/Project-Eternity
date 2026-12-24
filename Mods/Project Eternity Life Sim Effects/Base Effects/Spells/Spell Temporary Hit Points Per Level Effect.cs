using System.IO;
using System.ComponentModel;
using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Temporary Hit Points the creature the spell affects gains from the level of the spell user, or from its own, kept while the spell lasts. Runs at the Spell Cast
    // moment.
    public sealed class SpellTemporaryHitPointsPerLevelEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Temporary Hit Points Per Level";

        private int _AmountPerLevel = 1;
        private int _LevelDivisor = 1;
        private bool _UsesTargetLevel = false;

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
            _LevelDivisor = BR.ReadInt32();
            _UsesTargetLevel = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AmountPerLevel);
            BW.Write(_LevelDivisor);
            BW.Write(_UsesTargetLevel);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            PlayerCharacter LevelOwner = SpellCastContext.LastingSpell.SpellUser;
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (_UsesTargetLevel && SpellCastContext.Target != null)
            {
                LevelOwner = SpellCastContext.Target;
            }

            int Amount = _AmountPerLevel * LevelOwner.Level / _LevelDivisor;
            SpellCastContext.TemporaryHitPoints = Amount;
            // Temporary Hit Points do not add up: a lower amount of the same spell gives way.
            SpellCastContext.LastingSpell.TemporaryHitPoints = Math.Max(SpellCastContext.LastingSpell.TemporaryHitPoints, Amount);
            return Amount + " temporary Hit Points";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTemporaryHitPointsPerLevelEffect NewEffect = new SpellTemporaryHitPointsPerLevelEffect(Params);
            NewEffect._AmountPerLevel = _AmountPerLevel;
            NewEffect._LevelDivisor = _LevelDivisor;
            NewEffect._UsesTargetLevel = _UsesTargetLevel;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTemporaryHitPointsPerLevelEffect CopyEffect = (SpellTemporaryHitPointsPerLevelEffect)Copy;
            _AmountPerLevel = CopyEffect._AmountPerLevel;
            _LevelDivisor = CopyEffect._LevelDivisor;
            _UsesTargetLevel = CopyEffect._UsesTargetLevel;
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

        [Category("Temporary Hit Points")]
        [Description("The amount is divided by this, rounded down: 2 for half the level.")]
        [DefaultValue(1)]
        public int LevelDivisor
        {
            get
            {
                return _LevelDivisor;
            }
            set
            {
                _LevelDivisor = value;
            }
        }

        [Category("Temporary Hit Points")]
        [Description("True to count the level of the creature the spell targets instead of the one of the spell user.")]
        [DefaultValue(false)]
        public bool UsesTargetLevel
        {
            get
            {
                return _UsesTargetLevel;
            }
            set
            {
                _UsesTargetLevel = value;
            }
        }

        #endregion
    }
}
