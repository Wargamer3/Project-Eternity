namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell shows its user the way to the town it chose, as a line on the roads.
    public sealed class SpellRoute : SpellDeed
    {
        public override bool CanAct(PlayerCharacter SpellUser, string Choice)
        {
            return SpellTownChoices.Find(Choice) != null;
        }

        public override void Act(ActiveSpell DoingSpell)
        {
            TownRecord DestinationTown = SpellTownChoices.Find(DoingSpell.Choice);
            if (DestinationTown != null && !RideGuide.Aim(DoingSpell.SpellUser, DestinationTown.X, DestinationTown.Z, DestinationTown.Name))
            {
                DoingSpell.SpellUser.Logs.AddLog("No road leads to " + DestinationTown.Name + " from here.");
            }
        }
    }
}
