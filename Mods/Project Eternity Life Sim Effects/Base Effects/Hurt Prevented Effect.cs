using ProjectEternity.Core;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature loses no Hit Points to the hurt that triggered the reaction. Added at the moment a hurt would bring the creature to 0 Hit Points.
    public sealed class HurtPreventedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Hurt Prevented";

        public HurtPreventedEffect()
            : base(Name, false)
        {
        }

        public HurtPreventedEffect(LifeSimCharacterParams Params)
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
            return true;
        }

        protected override string DoExecuteEffect()
        {
            HurtEvent TriggeringHurt = Params.SpellCastContext.Trigger.Hurt;
            TriggeringHurt.Damage = 0;
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(TriggeringHurt.Target).AddText(" loses no Hit Points."));
            return "Hurt prevented";
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            return new HurtPreventedEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
