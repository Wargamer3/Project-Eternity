using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives its user back a slot it spent today, of a rank or lower, the one it chooses among them. Runs at the Spell Cast moment, whose options are the spells.
    public sealed class SpellRecoversSlotOfRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Recovers Slot Of Rank";

        private int _MaximumRank = 3;

        public SpellRecoversSlotOfRankEffect()
            : base(Name, false)
        {
        }

        public SpellRecoversSlotOfRankEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumRank = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaximumRank);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            CharacterCombat Combat = SpellCastContext.LastingSpell.SpellUser.Combat;
            SpellCastContext.ListCastChoice.AddRange(Combat.GetSpentSlotNames(Math.Min(_MaximumRank, Combat.GetHighestDailySpellSlotRank())));
            SpellCastContext.Outcome.RecoversSpellSlot = true;
            return "Recovers a slot";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRecoversSlotOfRankEffect NewEffect = new SpellRecoversSlotOfRankEffect(Params);
            NewEffect._MaximumRank = _MaximumRank;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRecoversSlotOfRankEffect CopyEffect = (SpellRecoversSlotOfRankEffect)Copy;
            _MaximumRank = CopyEffect._MaximumRank;
        }

        #region Properties

        [Category("Spell Slots")]
        [Description("The highest rank of the slot.")]
        [DefaultValue(3)]
        public int MaximumRank
        {
            get
            {
                return _MaximumRank;
            }

            set
            {
                _MaximumRank = value;
            }
        }

        #endregion
    }
}
