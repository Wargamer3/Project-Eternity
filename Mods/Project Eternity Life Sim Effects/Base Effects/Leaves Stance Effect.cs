using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character leaves its stance, as one that loses its breath.
    public sealed class LeavesStanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Leaves Stance";

        public LeavesStanceEffect()
            : base(Name, false)
        {
        }

        public LeavesStanceEffect(LifeSimCharacterParams Params)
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
            return Params.BattleContext.Self.Combat.GetActiveStance() != null;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.EndStance();
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Params.BattleContext.Self).AddText(" leaves its stance."));
            return "Leaves its stance";
        }

        // The AI gives its stance up to protect itself once it has lost half its Hit Points.
        public override bool PreviewForAI()
        {
            return Params.BattleContext.Self.CurrentHP * 2 <= Params.BattleContext.Self.MaxHP;
        }

        protected override BaseEffect DoCopy()
        {
            LeavesStanceEffect NewEffect = new LeavesStanceEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
