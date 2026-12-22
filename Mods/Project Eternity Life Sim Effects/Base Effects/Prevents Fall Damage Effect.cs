using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The landing that triggered the reaction deals no damage, as a fall slowed by an updraft. Added at the moment a creature lands from a fall.
    public sealed class PreventsFallDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Prevents Fall Damage";

        public PreventsFallDamageEffect()
            : base(Name, false)
        {
        }

        public PreventsFallDamageEffect(LifeSimCharacterParams Params)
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
            return Trigger != null && Trigger.Landing != null && !Trigger.Landing.IsDamagePrevented;
        }

        protected override string DoExecuteEffect()
        {
            FallLanding TriggeringLanding = Params.SpellCastContext.Trigger.Landing;
            TriggeringLanding.IsDamagePrevented = true;
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(TriggeringLanding.Creature).AddText(" lands without harm."));

            return "Prevents fall damage";
        }

        // The AI spares the fall only to a creature that isn't its enemy, itself included.
        public override bool PreviewForAI()
        {
            return !Params.BattleContext.Fight.Relations.IsEnemy(Params.BattleContext.Self, Params.SpellCastContext.Trigger.Landing.Creature);
        }

        protected override BaseEffect DoCopy()
        {
            PreventsFallDamageEffect NewEffect = new PreventsFallDamageEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
