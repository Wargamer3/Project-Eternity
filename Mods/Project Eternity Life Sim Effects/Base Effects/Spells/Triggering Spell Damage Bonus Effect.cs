using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell being cast that triggered the reaction deals more damage for each of its ranks, as one two spellcasters cast together. Added at the Casts A Spell moment.
    public sealed class TriggeringSpellDamageBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Triggering Spell Damage Bonus";

        private int _BonusPerRank = 1;

        public TriggeringSpellDamageBonusEffect()
            : base(Name, false)
        {
        }

        public TriggeringSpellDamageBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BonusPerRank = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BonusPerRank);
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger != null && Trigger.Spell != null && Trigger.Spell.CastSpell != null && DealsDamageAtOnce(Trigger.Spell);
        }

        protected override string DoExecuteEffect()
        {
            TriggeringSpell EmpoweredSpell = Params.SpellCastContext.Trigger.Spell;
            EmpoweredSpell.DamageBonus += _BonusPerRank * EmpoweredSpell.CastRank;
            return "Damage bonus " + EmpoweredSpell.DamageBonus;
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        // The spell as its user casts it, prepared apart from the cast that goes on.
        private static bool DealsDamageAtOnce(TriggeringSpell EmpoweredSpell)
        {
            if (EmpoweredSpell.CastSpell.Duration != Spell.Durations.Instant)
            {
                return false;
            }

            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            PlayerCharacter Reactor = BattleContext.Self;
            PlayerCharacter ReactionOpponent = BattleContext.Opponent;
            StrikeRoll ReactionRoll = BattleContext.Roll;
            LifeSimSpellCasts SpellCasts = LifeSimCharacterParams.GlobalParams.SpellCasts;
            SpellCasts.BeginNestedCast();
            CastableSpell PreparedSpell = new CastableSpell(EmpoweredSpell.SpellUser, EmpoweredSpell.CastSpell);
            bool DealsDamage = PreparedSpell.Prepare(EmpoweredSpell.CastRank, EmpoweredSpell.ActionsSpent, null).ListDamage.Count > 0;
            SpellCasts.EndNestedCast();
            BattleContext.Self = Reactor;
            BattleContext.Opponent = ReactionOpponent;
            BattleContext.Roll = ReactionRoll;
            return DealsDamage;
        }

        protected override BaseEffect DoCopy()
        {
            TriggeringSpellDamageBonusEffect NewEffect = new TriggeringSpellDamageBonusEffect(Params);
            NewEffect._BonusPerRank = _BonusPerRank;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TriggeringSpellDamageBonusEffect CopyEffect = (TriggeringSpellDamageBonusEffect)Copy;
            _BonusPerRank = CopyEffect._BonusPerRank;
        }

        #region Properties

        [Category("Bonus")]
        [Description("The bonus to the damage of the spell for each of its ranks.")]
        [DefaultValue(1)]
        public int BonusPerRank
        {
            get
            {
                return _BonusPerRank;
            }

            set
            {
                _BonusPerRank = value;
            }
        }

        #endregion
    }
}
