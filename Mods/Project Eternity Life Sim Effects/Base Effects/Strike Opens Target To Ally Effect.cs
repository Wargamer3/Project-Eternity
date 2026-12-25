using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the Strike hit gives an opening to one ally of the attacker, which can use the reaction it has to a manipulate action. Runs at the After Strike Hit moment.
    public sealed class StrikeOpensTargetToAllyEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Opens Target To Ally";

        public StrikeOpensTargetToAllyEffect()
            : base(Name, false)
        {
        }

        public StrikeOpensTargetToAllyEffect(LifeSimCharacterParams Params)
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
            return Params.BattleContext.Opponent.CurrentHP > 0 && Params.BattleContext.Self.Combat.CombatEncounter != null;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            OverworldEncounter Encounter = Attacker.Combat.CombatEncounter;
            Params.BattleContext.Fight.StartSequence(new EncounterWatcherReactions(Encounter, Params.BattleContext.Opponent, EncounterWatcherReactions.Openings.ManipulateAction, Attacker), Attacker);
            return "Opening for an ally";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeOpensTargetToAllyEffect NewEffect = new StrikeOpensTargetToAllyEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
