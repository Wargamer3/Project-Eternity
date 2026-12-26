using ProjectEternity.Core;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character makes out the spell another creature casts, with the skill of its tradition. A critical success gives it a circumstance bonus to its save or its Armor Class
    // against that spell. Goes with Life Sim Casts A Spell.
    public sealed class RecognizesTriggeringSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Recognizes Triggering Spell";

        private int _DefenseBonus = 1;
        private int _LeastAIChance = 50;

        public RecognizesTriggeringSpellEffect()
            : base(Name, false)
        {
        }

        public RecognizesTriggeringSpellEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DefenseBonus = BR.ReadInt32();
            _LeastAIChance = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DefenseBonus);
            BW.Write(_LeastAIChance);
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger != null && Trigger.Spell != null && !Trigger.Spell.WasSeenThrough(Params.BattleContext.Self);
        }

        // The AI only cares about a spell it has to defend itself against.
        public override bool PreviewForAI()
        {
            PlayerCharacter Watcher = Params.BattleContext.Self;
            TriggeringSpell SeenSpell = Params.SpellCastContext.Trigger.Spell;
            if (!SeenSpell.HasArea && !SeenSpell.ListTarget.Contains(Watcher))
            {
                return false;
            }

            return SpellRecognition.CountAICriticalNaturals(Watcher, SeenSpell) * 100 >= _LeastAIChance * AIDegreeOdds.NaturalCount;
        }

        protected override string DoExecuteEffect()
        {
            TriggeringSpell SeenSpell = Params.SpellCastContext.Trigger.Spell;
            PlayerCharacter Watcher = Params.BattleContext.Self;
            StrikeDegree Degree = SpellRecognition.Recognize(Watcher, SeenSpell, RandomHelper.Next(20) + 1);
            int Bonus = 0;
            CombatLogLine SeenLine = new CombatLogLine().AddCombatant(Watcher);
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                Bonus = _DefenseBonus;
                SeenLine.AddText(" recognizes ").AddAction(SeenSpell.SpellName).AddText(" and is ready for it: +").AddNumber(Bonus).AddText(" against it.");
            }
            else if (Degree == StrikeDegree.Success)
            {
                SeenLine.AddText(" recognizes ").AddAction(SeenSpell.SpellName).AddText(".");
            }
            else
            {
                SeenLine.AddText(" doesn't recognize the spell.");
            }

            SeenSpell.NoteRecognition(Watcher, Bonus);
            Params.BattleContext.Fight.ReportOutcome(SeenLine);
            return "Recognizes the spell";
        }

        protected override BaseEffect DoCopy()
        {
            RecognizesTriggeringSpellEffect NewEffect = new RecognizesTriggeringSpellEffect(Params);
            NewEffect._DefenseBonus = _DefenseBonus;
            NewEffect._LeastAIChance = _LeastAIChance;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RecognizesTriggeringSpellEffect CopyEffect = (RecognizesTriggeringSpellEffect)Copy;
            _DefenseBonus = CopyEffect._DefenseBonus;
            _LeastAIChance = CopyEffect._LeastAIChance;
        }

        #region Properties

        [Category("Spell")]
        [Description("The circumstance bonus a critical success gives.")]
        [DefaultValue(1)]
        public int DefenseBonus
        {
            get
            {
                return _DefenseBonus;
            }

            set
            {
                _DefenseBonus = value;
            }
        }

        [Category("Spell")]
        [Description("The AI only does it when a critical success is this likely, in percent.")]
        [DefaultValue(50)]
        public int LeastAIChance
        {
            get
            {
                return _LeastAIChance;
            }

            set
            {
                _LeastAIChance = value;
            }
        }

        #endregion
    }
}
