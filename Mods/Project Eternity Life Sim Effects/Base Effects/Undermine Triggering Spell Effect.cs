using System.IO;
using System;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A reaction spell undermines the spell being cast that triggered it: its rank goes down, never below its own, and its targets gain a status bonus to their
    // saves and Armor Class against it. Added at the Casts A Spell moment.
    public sealed class UndermineTriggeringSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Undermine Triggering Spell";

        private int _RankReduction = 1;
        private int _DefenseStatusBonus = 2;

        public UndermineTriggeringSpellEffect()
            : base(Name, false)
        {
        }

        public UndermineTriggeringSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RankReduction = BR.ReadInt32();
            _DefenseStatusBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RankReduction);
            BW.Write(_DefenseStatusBonus);
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger != null && Trigger.Spell != null && Trigger.Spell.CastSpell != null && !Trigger.Spell.Counteracted;
        }

        protected override string DoExecuteEffect()
        {
            TriggeringSpell UnderminedSpell = Params.SpellCastContext.Trigger.Spell;
            UnderminedSpell.LowerRank(_RankReduction);
            UnderminedSpell.DefenseStatusBonus = Math.Max(UnderminedSpell.DefenseStatusBonus, _DefenseStatusBonus);
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Params.BattleContext.Self).AddText(" undermines ").AddAction(UnderminedSpell.SpellName)
                .AddText(": rank ").AddNumber(UnderminedSpell.CastRank).AddText(", +").AddNumber(UnderminedSpell.DefenseStatusBonus).AddText(" status to defend against it."));

            return "Undermine triggering spell";
        }

        // The AI acts against the spells of its foes.
        public override bool PreviewForAI()
        {
            return Params.BattleContext.Fight.Relations.IsHostile(Params.BattleContext.Self, Params.SpellCastContext.Trigger.Spell.SpellUser);
        }

        protected override BaseEffect DoCopy()
        {
            UndermineTriggeringSpellEffect NewEffect = new UndermineTriggeringSpellEffect(Params);

            NewEffect._RankReduction = _RankReduction;
            NewEffect._DefenseStatusBonus = _DefenseStatusBonus;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            UndermineTriggeringSpellEffect CopyEffect = (UndermineTriggeringSpellEffect)Copy;

            _RankReduction = CopyEffect._RankReduction;
            _DefenseStatusBonus = CopyEffect._DefenseStatusBonus;
        }

        #region Properties

        [Category("Spell")]
        [Description("How many ranks the triggering spell loses, never below its own rank.")]
        [DefaultValue(1)]
        public int RankReduction
        {
            get
            {
                return _RankReduction;
            }
            set
            {
                _RankReduction = value;
            }
        }

        [Category("Spell")]
        [Description("The status bonus its targets gain to their saves and Armor Class against it.")]
        [DefaultValue(2)]
        public int DefenseStatusBonus
        {
            get
            {
                return _DefenseStatusBonus;
            }
            set
            {
                _DefenseStatusBonus = value;
            }
        }

        #endregion
    }
}
