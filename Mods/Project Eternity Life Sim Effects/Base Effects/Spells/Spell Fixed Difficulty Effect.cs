using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The saves against the spell are against a DC written here, such as the one of a creature's breath or of an item. Added at the Spell Cast moment.
    public sealed class SpellFixedDifficultyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Fixed Difficulty";

        private int _DifficultyClass = 15;
        private bool _LoweredByUserConditions = false;

        public SpellFixedDifficultyEffect()
            : base(Name, false)
        {
        }

        public SpellFixedDifficultyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DifficultyClass = BR.ReadInt32();
            _LoweredByUserConditions = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DifficultyClass);
            BW.Write(_LoweredByUserConditions);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            LastingSpell.FixedDifficulty = new FixedDifficulty(_DifficultyClass, _LoweredByUserConditions);
            LastingSpell.DifficultyClass = LastingSpell.FixedDifficulty.GetDifficultyClass(LastingSpell.SpellUser);
            SpellCastContext.DifficultyClass = LastingSpell.DifficultyClass;
            return "DC " + SpellCastContext.DifficultyClass;
        }

        protected override BaseEffect DoCopy()
        {
            SpellFixedDifficultyEffect NewEffect = new SpellFixedDifficultyEffect(Params);
            NewEffect._DifficultyClass = _DifficultyClass;
            NewEffect._LoweredByUserConditions = _LoweredByUserConditions;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellFixedDifficultyEffect CopyEffect = (SpellFixedDifficultyEffect)Copy;
            _DifficultyClass = CopyEffect._DifficultyClass;
            _LoweredByUserConditions = CopyEffect._LoweredByUserConditions;
        }

        #region Properties

        [Category("Difficulty")]
        [Description("The DC, for every save against the spell while it lasts. In a skill chain, place this effect before those that keep the DC, such as an affliction or a condition to escape.")]
        [DefaultValue(15)]
        public int DifficultyClass
        {
            get
            {
                return _DifficultyClass;
            }
            set
            {
                _DifficultyClass = value;
            }
        }

        [Category("Difficulty")]
        [Description("The conditions of the user that lower all its DCs, such as frightened, lower this one: on for what a creature does by itself, as a breath, off for an item.")]
        [DefaultValue(false)]
        public bool LoweredByUserConditions
        {
            get
            {
                return _LoweredByUserConditions;
            }
            set
            {
                _LoweredByUserConditions = value;
            }
        }

        #endregion
    }
}
