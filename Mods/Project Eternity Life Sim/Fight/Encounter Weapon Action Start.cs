namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A weapon action whose cost is paid, as a Disarm: the foe whose weapon it is aimed at answers it and can make its user waste it, the combatants watching its user react
    /// when it is a manipulate action, then its user makes the motion of it unless one of them interrupts it, and it applies when that motion reaches the holder of the weapon.
    /// </summary>
    public sealed class EncounterWeaponActionStart : EncounterSequence
    {
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter WeaponUser;
        private readonly EncounterWeaponAction ActionRules;
        private readonly EncounterWeaponTarget Selection;
        private readonly HostileAction WeaponAction;
        private readonly EncounterHostileActionOffer HostileActionOffer;
        // Null for an action nobody reacts to.
        private readonly EncounterWatcherReactions OpeningReactions;
        private StrikeContact Contact;

        public EncounterWeaponActionStart(OverworldEncounter Encounter, PlayerCharacter WeaponUser, CharacterCapability Capability, EncounterWeaponAction ActionRules,
            EncounterWeaponTarget Selection)
        {
            this.Encounter = Encounter;
            this.WeaponUser = WeaponUser;
            this.ActionRules = ActionRules;
            this.Selection = Selection;
            WeaponAction = new HostileAction(Encounter.Fight, WeaponUser, Selection.Holder, SaveEffect.HasTraitName(Capability.ListTraitsRelativePath, "Attack"));
            HostileActionOffer = new EncounterHostileActionOffer(Encounter.Fight, WeaponAction);
            if (SaveEffect.HasTraitName(Capability.ListTraitsRelativePath, "Manipulate"))
            {
                OpeningReactions = new EncounterWatcherReactions(Encounter, WeaponUser, EncounterWatcherReactions.Openings.ManipulateAction);
            }
        }

        public override void PlayStages()
        {
            if (!HostileActionOffer.IsComplete)
            {
                HostileActionOffer.PlayStages();
                if (!HostileActionOffer.IsComplete)
                {
                    return;
                }

                if (WeaponAction.IsWasted)
                {
                    IsComplete = true;
                    return;
                }
            }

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
                Contact = Encounter.StartManeuverMotion(WeaponUser, ActionRules.Motion, Selection.Holder);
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
