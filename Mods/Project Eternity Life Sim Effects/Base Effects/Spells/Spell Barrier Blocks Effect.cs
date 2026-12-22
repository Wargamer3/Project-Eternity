using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The barrier of the spell is made of blocks placed one by one, on the ground or in the air, which the spell user can move as it Sustains the spell. The side of a
    // block is the section length of the barrier. Added after the Spell Barrier effect.
    public sealed class SpellBarrierBlocksEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Barrier Blocks";

        private int _Blocks = 6;
        private int _MovedBlocks = 2;
        private int _MoveFeet = 10;
        private int _MoveFeetPerHeighten = 0;

        public SpellBarrierBlocksEffect()
            : base(Name, false)
        {
        }

        public SpellBarrierBlocksEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Blocks = BR.ReadInt32();
            _MovedBlocks = BR.ReadInt32();
            _MoveFeet = BR.ReadInt32();
            _MoveFeetPerHeighten = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Blocks);
            BW.Write(_MovedBlocks);
            BW.Write(_MoveFeet);
            BW.Write(_MoveFeetPerHeighten);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.Barrier.Shape = SpellBarrierForm.Shapes.Blocks;
            SpellCastContext.Barrier.MaxBlocks = _Blocks;
            SpellSustainRules Rules = SpellCastContext.LastingSpell.SustainRules;
            Rules.MovedBlockCount = _MovedBlocks;
            Rules.BlockMoveFeet = _MoveFeet + _MoveFeetPerHeighten * SpellCastContext.HeightenSteps;

            return "Barrier blocks";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBarrierBlocksEffect NewEffect = new SpellBarrierBlocksEffect(Params);

            NewEffect._Blocks = _Blocks;
            NewEffect._MovedBlocks = _MovedBlocks;
            NewEffect._MoveFeet = _MoveFeet;
            NewEffect._MoveFeetPerHeighten = _MoveFeetPerHeighten;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBarrierBlocksEffect CopyEffect = (SpellBarrierBlocksEffect)Copy;

            _Blocks = CopyEffect._Blocks;
            _MovedBlocks = CopyEffect._MovedBlocks;
            _MoveFeet = CopyEffect._MoveFeet;
            _MoveFeetPerHeighten = CopyEffect._MoveFeetPerHeighten;
        }

        #region Properties

        [Category("Blocks")]
        [Description("The most blocks the spell user places.")]
        [DefaultValue(6)]
        public int Blocks
        {
            get
            {
                return _Blocks;
            }
            set
            {
                _Blocks = value;
            }
        }

        [Category("Blocks")]
        [Description("How many blocks each Sustain moves. 0 for blocks that stay.")]
        [DefaultValue(2)]
        public int MovedBlocks
        {
            get
            {
                return _MovedBlocks;
            }
            set
            {
                _MovedBlocks = value;
            }
        }

        [Category("Blocks")]
        [Description("How far each moves, in feet, in any direction.")]
        [DefaultValue(10)]
        public int MoveFeet
        {
            get
            {
                return _MoveFeet;
            }
            set
            {
                _MoveFeet = value;
            }
        }

        [Category("Blocks")]
        [Description("Added to it for each heightening step of the spell.")]
        [DefaultValue(0)]
        public int MoveFeetPerHeighten
        {
            get
            {
                return _MoveFeetPerHeighten;
            }
            set
            {
                _MoveFeetPerHeighten = value;
            }
        }

        #endregion
    }
}
