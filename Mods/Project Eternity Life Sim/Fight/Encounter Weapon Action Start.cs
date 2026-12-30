namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A weapon action whose cost is paid and that its start didn't waste, as a Disarm: the combatants watching its user react when it is a manipulate action, then its user
    /// makes the motion of it unless one of them interrupts it, and it applies when that motion reaches the holder of the weapon.
    /// </summary>
    public sealed class EncounterWeaponActionStart : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter WeaponUser;
        private readonly EncounterWeaponAction ActionRules;
        private readonly EncounterWeaponTarget Selection;
        // Null for an action nobody reacts to.
        private readonly EncounterWatcherReactions OpeningReactions;
        private StrikeContact Contact;

        public EncounterWeaponActionStart(OverworldEncounter Encounter, PlayerCharacter WeaponUser, CharacterCapability Capability, EncounterWeaponAction ActionRules,
            EncounterWeaponTarget Selection, CreatureAction StartedAction)
        {
            this.Encounter = Encounter;
            this.WeaponUser = WeaponUser;
            this.ActionRules = ActionRules;
            this.Selection = Selection;
            if (SaveEffect.HasTraitName(Capability.ListTraitsRelativePath, "Manipulate"))
            {
                OpeningReactions = new EncounterWatcherReactions(Encounter, WeaponUser, EncounterWatcherReactions.Openings.ManipulateAction);
                OpeningReactions.WatchedAction = StartedAction;
            }
            else if (StartedAction.ListFoe.Count > 0)
            {
                OpeningReactions = new EncounterWatcherReactions(Encounter, StartedAction);
            }
        }

        public override void PlayStages()
        {
            if (OpeningReactions != null && !OpeningReactions.IsComplete)
            {
                OpeningReactions.PlayStages();
                if (!OpeningReactions.IsComplete)
                {
                    return;
                }

                if (OpeningReactions.IsInterrupted)
                {
                    IsComplete = true;
                    return;
                }
            }

            if (Contact == null)
            {
                Contact = Encounter.StartManeuverMotion(WeaponUser, ActionRules.ManeuverName, Selection.Holder);
            }

            if (!Contact.IsReached())
            {
                return;
            }

            ActionRules.Apply(Encounter, WeaponUser, Selection);
            IsComplete = true;
        }
    }
}
