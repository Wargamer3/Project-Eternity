using ProjectEternity.Core;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attack is made against the creature the lasting spell was cast at instead, as an arrow drawn to a magnet. Runs at the Before Targeted By Attack moment of a
    // lasting spell, for a Strike.
    public sealed class TargetedAttackGoesToSpellTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Goes To Spell Target";

        public TargetedAttackGoesToSpellTargetEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackGoesToSpellTargetEffect(LifeSimCharacterParams Params)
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
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            if (LastingSpell.ListCastTarget.Count == 0)
            {
                return "Nobody draws the attack";
            }

            PlayerCharacter DrawingCreature = LastingSpell.ListCastTarget[0];
            if (DrawingCreature == Params.BattleContext.ThreatenedCreature || DrawingCreature == Params.BattleContext.Opponent || DrawingCreature.CurrentHP <= 0)
            {
                return "The attack goes on";
            }

            Params.TargetedAttackContext.UsedReaction.RedirectedTarget = DrawingCreature;
            Params.BattleContext.Fight.ReportOutcome(new CombatLogLine().AddCombatant(DrawingCreature).AddText(" draws the attack."));
            return "Draws the attack";
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            return new TargetedAttackGoesToSpellTargetEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
