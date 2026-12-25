using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives its user back a slot it spent today, the one it chooses among them. Runs at the Spell Cast moment, whose options are the spells.
    public sealed class SpellRecoversSlotEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Recovers Slot";

        private int _RanksBelowHighest = 0;

        public SpellRecoversSlotEffect()
            : base(Name, false)
        {
        }

        public SpellRecoversSlotEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RanksBelowHighest = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RanksBelowHighest);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            CharacterCombat Combat = SpellCastContext.LastingSpell.SpellUser.Combat;
            SpellCastContext.ListCastChoice.AddRange(Combat.GetSpentSlotNames(Combat.GetHighestDailySpellSlotRank() - _RanksBelowHighest));
            SpellCastContext.Outcome.RecoversSpellSlot = true;
            return "Recovers a slot";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRecoversSlotEffect NewEffect = new SpellRecoversSlotEffect(Params);
            NewEffect._RanksBelowHighest = _RanksBelowHighest;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRecoversSlotEffect CopyEffect = (SpellRecoversSlotEffect)Copy;
            _RanksBelowHighest = CopyEffect._RanksBelowHighest;
        }

        #region Properties

        [Category("Slot")]
        [Description("How many ranks below the highest spell slot the slot is at least. 0 for any.")]
        [DefaultValue(0)]
        public int RanksBelowHighest
        {
            get
            {
                return _RanksBelowHighest;
            }

            set
            {
                _RanksBelowHighest = value;
            }
        }

        #endregion
    }
}
