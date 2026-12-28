using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacks of a range against the creatures the spell affects ask a flat check with this DC while it lasts, as scarves that whirl around them. Added at the Spell
    // Cast moment.
    public sealed class SpellAttackFlatCheckNumberEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Attack Flat Check Number";

        private SpellAttackFlatCheckEffect.AttackRanges _AttackRange = SpellAttackFlatCheckEffect.AttackRanges.Any;
        private int _Difficulty = 5;
        private int _DifficultyPerHeighten = 0;

        public SpellAttackFlatCheckNumberEffect()
            : base(Name, false)
        {
        }

        public SpellAttackFlatCheckNumberEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackRange = (SpellAttackFlatCheckEffect.AttackRanges)BR.ReadByte();
            _Difficulty = BR.ReadInt32();
            _DifficultyPerHeighten = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_AttackRange);
            BW.Write(_Difficulty);
            BW.Write(_DifficultyPerHeighten);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            int DC = _Difficulty + _DifficultyPerHeighten * SpellCastContext.HeightenSteps;
            if (_AttackRange != SpellAttackFlatCheckEffect.AttackRanges.Ranged)
            {
                LastingSpell.MeleeAttackFlatCheck = Math.Max(LastingSpell.MeleeAttackFlatCheck, DC);
            }

            if (_AttackRange != SpellAttackFlatCheckEffect.AttackRanges.Melee)
            {
                LastingSpell.RangedAttackFlatCheck = Math.Max(LastingSpell.RangedAttackFlatCheck, DC);
            }

            return "Flat check DC " + DC;
        }

        protected override BaseEffect DoCopy()
        {
            SpellAttackFlatCheckNumberEffect NewEffect = new SpellAttackFlatCheckNumberEffect(Params);
            NewEffect._AttackRange = _AttackRange;
            NewEffect._Difficulty = _Difficulty;
            NewEffect._DifficultyPerHeighten = _DifficultyPerHeighten;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAttackFlatCheckNumberEffect CopyEffect = (SpellAttackFlatCheckNumberEffect)Copy;
            _AttackRange = CopyEffect._AttackRange;
            _Difficulty = CopyEffect._Difficulty;
            _DifficultyPerHeighten = CopyEffect._DifficultyPerHeighten;
        }

        #region Properties

        [Category("Effects")]
        [Description("The attacks that ask it.")]
        [DefaultValue(SpellAttackFlatCheckEffect.AttackRanges.Any)]
        public SpellAttackFlatCheckEffect.AttackRanges AttackRange
        {
            get
            {
                return _AttackRange;
            }

            set
            {
                _AttackRange = value;
            }
        }

        [Category("Effects")]
        [Description("The DC of the flat check.")]
        [DefaultValue(5)]
        public int Difficulty
        {
            get
            {
                return _Difficulty;
            }

            set
            {
                _Difficulty = value;
            }
        }

        [Category("Effects")]
        [Description("Added to the DC for each heightening of the spell.")]
        [DefaultValue(0)]
        public int DifficultyPerHeighten
        {
            get
            {
                return _DifficultyPerHeighten;
            }

            set
            {
                _DifficultyPerHeighten = value;
            }
        }

        #endregion
    }
}
