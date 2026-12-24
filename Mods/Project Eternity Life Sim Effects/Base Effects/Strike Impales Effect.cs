using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon of the Strike stays in the creature and holds it as a Grapple does, until it Escapes, or until its user strikes with the weapon again or lets go of it. The
    // creature then bleeds for as much as the Strike has weapon damage dice. Runs at the After Strike Hit moment.
    public sealed class StrikeImpalesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Impales";

        public StrikeImpalesEffect()
            : base(Name, false)
        {
        }

        public StrikeImpalesEffect(LifeSimCharacterParams Params)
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
            StrikeRoll Roll = Params.BattleContext.Roll;
            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            Opponent.Combat.ImpaleWith(Self, Roll.Weapon, Roll.WeaponDiceCount, OverworldEncounter.GetMeleeReachUnits(Self, Opponent, Roll.Weapon));
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(Opponent).AddText(" is impaled on ").AddAction(Roll.Weapon.Name).AddText("."));
            return "Impales";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeImpalesEffect NewEffect = new StrikeImpalesEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
