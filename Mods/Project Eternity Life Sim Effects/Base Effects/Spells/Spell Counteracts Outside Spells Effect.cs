using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The zones of the spell attempt to counteract each spell cast from outside of them whose area or targets come in, once for each: the part that would have come in does
    // nothing. Added at the Spell Cast moment, with a zone.
    public sealed class SpellCounteractsOutsideSpellsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Counteracts Outside Spells";

        private int _RankOffset = -1;

        public SpellCounteractsOutsideSpellsEffect()
            : base(Name, false)
        {
        }

        public SpellCounteractsOutsideSpellsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RankOffset = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RankOffset);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.CounteractsOutsideSpells = true;
            LastingSpell.CounteractRankOffset = _RankOffset;
            return "Counteracts the spells from outside";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCounteractsOutsideSpellsEffect NewEffect = new SpellCounteractsOutsideSpellsEffect(Params);
            NewEffect._RankOffset = _RankOffset;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCounteractsOutsideSpellsEffect CopyEffect = (SpellCounteractsOutsideSpellsEffect)Copy;
            _RankOffset = CopyEffect._RankOffset;
        }

        #region Properties

        [Category("Counteract")]
        [Description("Added to the rank of the spell for its counteract rank, such as -1 for a spell that counteracts as one a rank lower.")]
        [DefaultValue(-1)]
        public int RankOffset
        {
            get
            {
                return _RankOffset;
            }

            set
            {
                _RankOffset = value;
            }
        }

        #endregion
    }
}
