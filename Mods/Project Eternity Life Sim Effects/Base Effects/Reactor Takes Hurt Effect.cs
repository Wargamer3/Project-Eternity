using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character takes the damage that would bring another creature to 0 Hit Points in its place, as a master linked to its familiar. Added at the moment a hurt would bring
    // the creature to 0 Hit Points.
    public sealed class ReactorTakesHurtEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Reactor Takes Hurt";

        public ReactorTakesHurtEffect()
            : base(Name, false)
        {
        }

        public ReactorTakesHurtEffect(LifeSimCharacterParams Params)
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
            return Trigger != null && Trigger.Hurt != null && !Trigger.Hurt.IsTaken && Trigger.Hurt.Target != Params.BattleContext.Self;
        }

        protected override string DoExecuteEffect()
        {
            HurtEvent TriggeringHurt = Params.SpellCastContext.Trigger.Hurt;
            PlayerCharacter Reactor = Params.BattleContext.Self;
            int TakenDamage = TriggeringHurt.Damage;
            TriggeringHurt.Damage = 0;
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Reactor).AddText(" takes ").AddNumber(TakenDamage).AddText(" damage in the place of ")
                .AddCombatant(TriggeringHurt.Target).AddText("."));
            LifeSimCombatOperations.ApplyHurt(Reactor, TakenDamage);

            return "Takes the hurt";
        }

        // The AI saves the creature while it would stay conscious itself.
        public override bool PreviewForAI()
        {
            return Params.SpellCastContext.Trigger.Hurt.Damage < Params.BattleContext.Self.CurrentHP;
        }

        protected override BaseEffect DoCopy()
        {
            ReactorTakesHurtEffect NewEffect = new ReactorTakesHurtEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
