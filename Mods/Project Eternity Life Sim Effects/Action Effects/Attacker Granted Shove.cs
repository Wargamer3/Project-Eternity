using System;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Shove a reaction grants an attacker against the creature it just struck, as an ally's cry after a critical hit (Grants Attacker Shove): once the attack is
    // over, the attacker is asked whether to make it, even with its hands full. It adds the attack's item bonus over the attacker's own Athletics one, and a status
    // bonus over its own. The Shove is an attack, with its multiple attack penalty.
    public sealed class AttackerGrantedShove : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Attacker;
        private readonly PlayerCharacter Target;
        private readonly int AttackItemBonus;
        private readonly int StatusBonus;
        private readonly EncounterDisplacementEffect.DisplacementRules Shove;
        private EncounterDecision ShoveDecision;

        public AttackerGrantedShove(Skirmish Fight, PlayerCharacter Attacker, PlayerCharacter Target, int AttackItemBonus, int StatusBonus)
        {
            this.Fight = Fight;
            this.Attacker = Attacker;
            this.Target = Target;
            this.AttackItemBonus = AttackItemBonus;
            this.StatusBonus = StatusBonus;
            Shove = new EncounterDisplacementEffect.DisplacementRules(true, string.Empty);
        }

        public override void PlayStages()
        {
            if (ShoveDecision == null)
            {
                if (Target.CurrentHP <= 0 || Attacker.CurrentHP <= 0 || !Shove.CanUse(Attacker) || !Shove.CanTargetWithHandsFull(Attacker, Target))
                {
                    IsComplete = true;
                    return;
                }

                ShoveDecision = Fight.AskCombatDecision(Attacker, Attacker.Name + " can Shove " + Target.Name + ".", "Shove", "Decline");
            }

            if (!ShoveDecision.Answered)
            {
                return;
            }

            IsComplete = true;
            if (!ShoveDecision.Accepted)
            {
                return;
            }

            int OwnStatusBonus = Math.Max(Attacker.ActiveSpells.GetBonus("Status", "Skill"), Attacker.ActiveSpells.GetBonus("Status", "Athletics"));
            int ExtraBonus = Math.Max(0, AttackItemBonus - Attacker.GetProficiencyItemBonus("Athletics")) + Math.Max(0, StatusBonus - OwnStatusBonus);
            // The Shove lies under the attack that granted it in the logs.
            Fight.StartFollowUp();
            Shove.ApplyGrantedCheck(Fight, Attacker, Target, RandomHelper.Next(20) + 1, ExtraBonus);
            Fight.EndFollowUp();
        }
    }
}
