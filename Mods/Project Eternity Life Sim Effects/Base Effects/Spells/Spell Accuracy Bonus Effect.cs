using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell is harder to resist or hits more easily, as one cast by a gifted witch or at a creature its user has a link with. Runs at the Spell Cast or the Shapes Spell
    // moment.
    public sealed class SpellAccuracyBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Accuracy Bonus";

        private int _DifficultyBonus = 1;
        private int _AttackBonus = 1;

        public SpellAccuracyBonusEffect()
            : base(Name, false)
        {
        }

        public SpellAccuracyBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DifficultyBonus = BR.ReadInt32();
            _AttackBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DifficultyBonus);
            BW.Write(_AttackBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.DifficultyClass += _DifficultyBonus;
            SpellCastContext.AttackBonus += _AttackBonus;
            SpellCastContext.LastingSpell.DifficultyClass = SpellCastContext.DifficultyClass;
            return "DC " + SpellCastContext.DifficultyClass;
        }

        protected override BaseEffect DoCopy()
        {
            SpellAccuracyBonusEffect NewEffect = new SpellAccuracyBonusEffect(Params);
            NewEffect._DifficultyBonus = _DifficultyBonus;
            NewEffect._AttackBonus = _AttackBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAccuracyBonusEffect CopyEffect = (SpellAccuracyBonusEffect)Copy;
            _DifficultyBonus = CopyEffect._DifficultyBonus;
            _AttackBonus = CopyEffect._AttackBonus;
        }

        #region Properties

        [Category("Bonus")]
        [Description("Added to the DC of the spell.")]
        [DefaultValue(1)]
        public int DifficultyBonus
        {
            get
            {
                return _DifficultyBonus;
            }

            set
            {
                _DifficultyBonus = value;
            }
        }

        [Category("Bonus")]
        [Description("Added to the spell attack modifier.")]
        [DefaultValue(1)]
        public int AttackBonus
        {
            get
            {
                return _AttackBonus;
            }

            set
            {
                _AttackBonus = value;
            }
        }

        #endregion
    }
}
