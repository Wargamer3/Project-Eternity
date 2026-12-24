namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A save against a spell that the creature, in its turn, can succeed at without rolling it by spending more actions, as one that takes its time to draw a cursed weapon.
    public sealed class EncounterAvoidableSave : EncounterSequence
    {
        private readonly Skirmish Fight;
        private readonly PlayerCharacter Defender;
        private readonly EncounterSpellSave SpellSave;
        private readonly string SpellName;
        private readonly string SaveName;
        private readonly int ActionsToAvoid;
        private EncounterDecision AvoidDecision;

        public EncounterAvoidableSave(Skirmish Fight, PlayerCharacter Defender, EncounterSpellSave SpellSave, string SpellName, string SaveName, int ActionsToAvoid)
        {
            this.Fight = Fight;
            this.Defender = Defender;
            this.SpellSave = SpellSave;
            this.SpellName = SpellName;
            this.SaveName = SaveName;
            this.ActionsToAvoid = ActionsToAvoid;
        }

        public static bool CanAvoid(Skirmish Fight, PlayerCharacter Defender, int ActionsToAvoid)
        {
            return ActionsToAvoid > 0 && Fight.Acting == Defender && Defender.Combat.ActionsLeft >= ActionsToAvoid;
        }

        public override void PlayStages()
        {
            if (AvoidDecision == null)
            {
                string Prompt = "Spend " + GetCostText() + " to succeed at the " + SaveName + " save against " + SpellName + " without rolling?";
                AvoidDecision = Fight.AskCombatDecision(Defender, Prompt, "Spend " + GetCostText(), "Roll the save");
                if (AvoidDecision.Answered)
                {
                    FollowDecision();
                }

                return;
            }

            if (AvoidDecision.Answered)
            {
                FollowDecision();
            }
        }

        private string GetCostText()
        {
            if (ActionsToAvoid == 1)
            {
                return "another action";
            }

            return ActionsToAvoid + " more actions";
        }

        private void FollowDecision()
        {
            if (!AvoidDecision.Accepted)
            {
                SpellSave.PlayStages();
                IsComplete = SpellSave.IsComplete;
                return;
            }

            Defender.Combat.SpendEncounterActions(ActionsToAvoid);
            Fight.Report(new CombatLogLine().AddCombatant(Defender).AddText(" spends " + GetCostText() + " and succeeds against ").AddAction(SpellName).AddText("."));
            IsComplete = true;
        }
    }
}
