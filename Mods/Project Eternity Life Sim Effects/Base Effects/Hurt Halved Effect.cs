using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature takes half the damage of the hurt that triggered the reaction, as one that rolls with a blow. Added at the moment a hurt would bring it to 0 Hit Points.
    public sealed class HurtHalvedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Hurt Halved";

        public HurtHalvedEffect()
            : base(Name, false)
        {
        }

        public HurtHalvedEffect(LifeSimCharacterParams Params)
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
            return Trigger != null && Trigger.Hurt != null && !Trigger.Hurt.IsTaken;
        }

        protected override string DoExecuteEffect()
        {
            HurtEvent TriggeringHurt = Params.SpellCastContext.Trigger.Hurt;
            TriggeringHurt.Damage /= 2;
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(TriggeringHurt.Target).AddText(" takes half the damage."));
            return "Half damage";
        }

        // The AI always uses it.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            HurtHalvedEffect NewEffect = new HurtHalvedEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
