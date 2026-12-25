namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The minutes a character takes to change the spells of its slots: each slot it has not cast yet then holds the spell planned for it.
    /// </summary>
    public sealed class SpellSubstitutionActivity : TimedActivity
    {
        public SpellSubstitutionActivity(int Minutes)
            : base("Changing spells", Minutes / 60d)
        {
        }

        public override bool CanGoOn(PlayerCharacter Character)
        {
            return true;
        }

        public override void Complete(PlayerCharacter Character)
        {
            int ChangedSlots = Character.Combat.PreparedSlots.PreparePlannedSpells();
            Character.UpdateStats();
            Character.Logs.AddLog("Prepared " + ChangedSlots + " other spells.");
        }
    }
}
