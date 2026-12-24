using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character sends back at its attacker the spell whose attack just missed it: it makes a ranged attack with its best modifier at range, with a weapon or with its
    // spells, for the effects of the spell. Runs at the After Targeted Attack Missed moment.
    public sealed class TargetedAttackSpellReturnEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Spell Return";

        public TargetedAttackSpellReturnEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackSpellReturnEffect(LifeSimCharacterParams Params)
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
            // An attack against a save DC isn't one a shield turns aside.
            return Params.BattleContext.Roll.SpellOutcome.AttackAgainstSave.Length == 0;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter Defender = BattleContext.Self;
            Params.TargetedAttackContext.ReactionSequence = BattleContext.Fight.Spells.CreateReturnedSpellAttack(Defender, BattleContext.Opponent, BattleContext.Roll,
                PracticeMath.GetBestRangedAttackBonus(Defender));

            return "Spell returned";
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackSpellReturnEffect NewEffect = new TargetedAttackSpellReturnEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
