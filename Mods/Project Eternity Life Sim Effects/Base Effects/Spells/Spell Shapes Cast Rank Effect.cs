using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The focus spell or the cantrip its user casts next has other ranks, never fewer than its own, as a hex split between two creatures. Added at the Spell Cast moment of an
    // action that shapes a spell.
    public sealed class SpellShapesCastRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shapes Cast Rank";

        private int _Ranks = -2;

        public SpellShapesCastRankEffect()
            : base(Name, false)
        {
        }

        public SpellShapesCastRankEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Ranks = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Ranks);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.SourceCastableSpell.ShapedRanks = _Ranks;
            return "Ranks " + _Ranks;
        }

        protected override BaseEffect DoCopy()
        {
            SpellShapesCastRankEffect NewEffect = new SpellShapesCastRankEffect(Params);
            NewEffect._Ranks = _Ranks;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellShapesCastRankEffect CopyEffect = (SpellShapesCastRankEffect)Copy;
            _Ranks = CopyEffect._Ranks;
        }

        #region Properties

        [Category("Spell")]
        [Description("The ranks added to those of the spell. Negative for a weaker spell.")]
        [DefaultValue(-2)]
        public int Ranks
        {
            get
            {
                return _Ranks;
            }

            set
            {
                _Ranks = value;
            }
        }

        #endregion
    }
}
