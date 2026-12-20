using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attacks of a range against the creatures the spell affects ask a flat check for its duration, as a cloak of mist that has the creature treated as hidden
    // from ranged attacks: DC 5 as concealed or DC 11 as hidden. Added at the Spell Cast moment.
    public sealed class SpellAttackFlatCheckEffect : LifeSimEffect
    {
        public enum AttackRanges : byte { Any, Melee, Ranged }

        public enum Difficulties : byte { Concealed, Hidden }

        public const string Name = "Life Sim Spell Attack Flat Check";

        private AttackRanges _AttackRange = AttackRanges.Ranged;
        private Difficulties _Difficulty = Difficulties.Hidden;

        public SpellAttackFlatCheckEffect()
            : base(Name, false)
        {
        }

        public SpellAttackFlatCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackRange = (AttackRanges)BR.ReadByte();
            _Difficulty = (Difficulties)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_AttackRange);
            BW.Write((byte)_Difficulty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            int DC = EncounterSight.ConcealedDifficulty;
            if (_Difficulty == Difficulties.Hidden)
            {
                DC = EncounterSight.HiddenDifficulty;
            }

            if (_AttackRange != AttackRanges.Ranged)
            {
                LastingSpell.MeleeAttackFlatCheck = Math.Max(LastingSpell.MeleeAttackFlatCheck, DC);
            }

            if (_AttackRange != AttackRanges.Melee)
            {
                LastingSpell.RangedAttackFlatCheck = Math.Max(LastingSpell.RangedAttackFlatCheck, DC);
            }

            return "Attack flat check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAttackFlatCheckEffect NewEffect = new SpellAttackFlatCheckEffect(Params);

            NewEffect._AttackRange = _AttackRange;
            NewEffect._Difficulty = _Difficulty;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAttackFlatCheckEffect CopyEffect = (SpellAttackFlatCheckEffect)Copy;

            _AttackRange = CopyEffect._AttackRange;
            _Difficulty = CopyEffect._Difficulty;
        }

        #region Properties

        [Category("Flat Check")]
        [Description("The attacks that ask the flat check: every attack, melee attacks or ranged attacks.")]
        [DefaultValue(AttackRanges.Ranged)]
        public AttackRanges AttackRange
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

        [Category("Flat Check")]
        [Description("The flat check the attacks ask: DC 5 as against a concealed creature, or DC 11 as against a hidden one.")]
        [DefaultValue(Difficulties.Hidden)]
        public Difficulties Difficulty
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

        #endregion
    }
}
