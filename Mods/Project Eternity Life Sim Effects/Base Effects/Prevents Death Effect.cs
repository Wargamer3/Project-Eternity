using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The death that triggered the reaction is prevented: the creature stays alive, at 0 Hit Points with its dying condition one below the value it dies at unless it
    // was healed. Added at the moment a creature would die.
    public sealed class PreventsDeathEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Prevents Death";

        public PreventsDeathEffect()
            : base(Name, false)
        {
        }

        public PreventsDeathEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            ReactionTrigger Trigger = Params.SpellCastContext.Trigger;
            return Trigger != null && Trigger.Death != null && !Trigger.Death.IsPrevented;
        }

        protected override string DoExecuteEffect()
        {
            CreatureDeath TriggeringDeath = Params.SpellCastContext.Trigger.Death;
            TriggeringDeath.IsPrevented = true;
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(TriggeringDeath.Creature).AddText(" doesn't die."));

            return "Prevents death";
        }

        // The AI keeps alive only a creature that isn't its enemy.
        public override bool PreviewForAI()
        {
            return !Params.BattleContext.Fight.Relations.IsEnemy(Params.BattleContext.Self, Params.SpellCastContext.Trigger.Death.Creature);
        }

        protected override BaseEffect DoCopy()
        {
            PreventsDeathEffect NewEffect = new PreventsDeathEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
