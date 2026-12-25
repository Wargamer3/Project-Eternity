using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The minutes a character takes to change the spells of its slots for some spells only: each slot it has not cast yet and planned one of them in then holds it.
    /// </summary>
    public sealed class ListedSpellSubstitutionActivity : TimedActivity
    {
        private readonly List<string> ListSpellPath;

        public ListedSpellSubstitutionActivity(int Minutes, List<string> ListSpellPath)
            : base("Changing spells", Minutes / 60d)
        {
            this.ListSpellPath = ListSpellPath;
        }

        public override bool CanGoOn(PlayerCharacter Character)
        {
            return true;
        }

        public override void Complete(PlayerCharacter Character)
        {
            int ChangedSlots = Character.Combat.PreparedSlots.PreparePlannedSpells(ListSpellPath);
            Character.UpdateStats();
            Character.Logs.AddLog("Prepared " + ChangedSlots + " other spells.");
        }
    }
}
