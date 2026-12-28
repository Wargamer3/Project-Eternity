using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell its user casts now deals more damage, as one cast from a circle of power. Goes with the Spell User Casts Spell moment, and only for a spell whose damage is
    // dealt at once.
    public sealed class SpellAddsCastDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Adds Cast Damage";

        private int _Bonus = 2;
        private int _BonusPerHeighten = 0;
        private int _BonusPerCastRank = 0;

        public SpellAddsCastDamageEffect()
            : base(Name, false)
        {
        }

        public SpellAddsCastDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
            _BonusPerHeighten = BR.ReadInt32();
            _BonusPerCastRank = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
            BW.Write(_BonusPerHeighten);
            BW.Write(_BonusPerCastRank);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            LifeSimSpellCastContext CastingSpellContext = SpellCastContext.CastingSpellContext;
            bool IsInstant = CastingSpellContext.LastingSpell.CastSpell.Duration == Spell.Durations.Instant;
            if (IsInstant && CastingSpellContext.ListDamage.Count > 0)
            {
                CastingSpellContext.ListDamage[0].Flat += _Bonus + _BonusPerHeighten * SpellCastContext.HeightenSteps + _BonusPerCastRank * CastingSpellContext.CastRank;
            }

            return "More damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAddsCastDamageEffect NewEffect = new SpellAddsCastDamageEffect(Params);
            NewEffect._Bonus = _Bonus;
            NewEffect._BonusPerHeighten = _BonusPerHeighten;
            NewEffect._BonusPerCastRank = _BonusPerCastRank;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAddsCastDamageEffect CopyEffect = (SpellAddsCastDamageEffect)Copy;
            _Bonus = CopyEffect._Bonus;
            _BonusPerHeighten = CopyEffect._BonusPerHeighten;
            _BonusPerCastRank = CopyEffect._BonusPerCastRank;
        }

        #region Properties

        [Category("Damage")]
        [Description("The damage added.")]
        [DefaultValue(2)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        [Category("Damage")]
        [Description("The damage added for each step this spell is heightened.")]
        [DefaultValue(0)]
        public int BonusPerHeighten
        {
            get
            {
                return _BonusPerHeighten;
            }

            set
            {
                _BonusPerHeighten = value;
            }
        }

        [Category("Damage")]
        [Description("The damage added for each rank of the spell being cast.")]
        [DefaultValue(0)]
        public int BonusPerCastRank
        {
            get
            {
                return _BonusPerCastRank;
            }

            set
            {
                _BonusPerCastRank = value;
            }
        }

        #endregion
    }
}
