using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How many attacks the multiple attack penalty of the last Strike the spell has its user make counts before it. Runs at the Spell Cast moment, after the Strike.
    public sealed class SpellStrikeAttackPenaltyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Attack Penalty";

        private int _EarlierAttacks = 0;
        private bool _AddsToRealAttacks = false;

        public SpellStrikeAttackPenaltyEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeAttackPenaltyEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _EarlierAttacks = BR.ReadInt32();
            _AddsToRealAttacks = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_EarlierAttacks);
            BW.Write(_AddsToRealAttacks);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<SpellStrikeRules> ListStrike = Params.SpellCastContext.ListStrike;
            if (ListStrike.Count > 0)
            {
                SpellStrikeRules LastStrikeRules = ListStrike[ListStrike.Count - 1];
                LastStrikeRules.EarlierAttacks = _EarlierAttacks;
                LastStrikeRules.HasFixedEarlierAttacks = !_AddsToRealAttacks;
            }

            return "Counts " + _EarlierAttacks + " attacks";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeAttackPenaltyEffect NewEffect = new SpellStrikeAttackPenaltyEffect(Params);
            NewEffect._EarlierAttacks = _EarlierAttacks;
            NewEffect._AddsToRealAttacks = _AddsToRealAttacks;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeAttackPenaltyEffect CopyEffect = (SpellStrikeAttackPenaltyEffect)Copy;
            _EarlierAttacks = CopyEffect._EarlierAttacks;
            _AddsToRealAttacks = CopyEffect._AddsToRealAttacks;
        }

        #region Properties

        [Category("Strike")]
        [Description("How many attacks count before the Strike.")]
        [DefaultValue(0)]
        public int EarlierAttacks
        {
            get
            {
                return _EarlierAttacks;
            }
            set
            {
                _EarlierAttacks = value;
            }
        }

        [Category("Strike")]
        [Description("They count on top of the attacks already made this turn, instead of in their place.")]
        [DefaultValue(false)]
        public bool AddsToRealAttacks
        {
            get
            {
                return _AddsToRealAttacks;
            }
            set
            {
                _AddsToRealAttacks = value;
            }
        }

        #endregion
    }
}
