using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell the Spell Grants Action effect gives is cast at a rank under the highest spell slot of its user, as a spell drawn from what its patron gave. Runs at the Spell
    // Cast moment.
    public sealed class SpellGrantedRankEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Granted Rank";

        private int _RanksBelowHighest = 1;

        public SpellGrantedRankEffect()
            : base(Name, false)
        {
        }

        public SpellGrantedRankEffect(LifeSimCharacterParams Params)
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
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.GrantedSpellRank = Math.Max(1, LastingSpell.SpellUser.Combat.GetHighestDailySpellSlotRank() - _RanksBelowHighest);
            return "Rank " + LastingSpell.GrantedSpellRank;
        }

        protected override BaseEffect DoCopy()
        {
            SpellGrantedRankEffect NewEffect = new SpellGrantedRankEffect(Params);
            NewEffect._RanksBelowHighest = _RanksBelowHighest;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellGrantedRankEffect CopyEffect = (SpellGrantedRankEffect)Copy;
            _RanksBelowHighest = CopyEffect._RanksBelowHighest;
        }

        #region Properties

        [Category("Granted Action")]
        [Description("How many ranks below the highest spell slot of its user the granted spell is cast.")]
        [DefaultValue(1)]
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
