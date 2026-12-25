namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What the AI needs from an effect whose menu opens the maneuver panel: the step that uses the maneuver as the panel would,
    /// and a preview that says whether the maneuver reaches the target of the activation, by the rule the panel follows.
    /// </summary>
    public static class EncounterManeuverAI
    {
        /// <summary>
        /// Queues the maneuver on the target of the activation, or on no one when it needs no target.
        /// </summary>
        public static void QueueAIManeuver(LifeSimCharacterParams Params, EncounterManeuver Maneuver, int ActionCost)
        {
            QueueAIManeuverAt(Params, Maneuver, Params.ActivationContext.Target, ActionCost);
        }

        /// <summary>
        /// Queues the maneuver on another creature than the target of the activation, as a corpse near it.
        /// </summary>
        public static void QueueAIManeuverAt(LifeSimCharacterParams Params, EncounterManeuver Maneuver, PlayerCharacter AimTarget, int ActionCost)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            PlayerCharacter ManeuverTarget = null;
            if (Maneuver.NeedsTarget)
            {
                ManeuverTarget = AimTarget;
            }

            ManeuverUser.Orders.ListCurrentAIObjectiveStep.Add(new CombatManeuverStep(ManeuverUser, ManeuverUser.Combat.CombatEncounter, Params.ActivationContext.ActivatedAction,
                Maneuver, ManeuverTarget, ActionCost));
        }

        /// <summary>
        /// A maneuver that reaches a hostile target counts it as a hostile target, and what it would take from it. One the target is out of reach of leaves the preview empty.
        /// The outcome stays unknown for a maneuver without a target or on a target that is not hostile: no preview value describes it.
        /// </summary>
        public static bool PreviewAIManeuver(LifeSimCharacterParams Params, EncounterManeuver Maneuver)
        {
            PlayerCharacter ManeuverUser = Params.Owner;
            PlayerCharacter AimTarget = Params.ActivationContext.Target;
            OverworldEncounter Encounter = ManeuverUser.Combat.CombatEncounter;
            if (!Maneuver.NeedsTarget)
            {
                return false;
            }

            if (!Maneuver.CanUse(ManeuverUser) || !Encounter.IsManeuverTarget(ManeuverUser, AimTarget, Maneuver))
            {
                return true;
            }

            if (!Encounter.Fight.Relations.IsHostile(ManeuverUser, AimTarget))
            {
                return false;
            }

            if (Params.AIActionPreview.ExpectedHostileTargetCount < 1)
            {
                Params.AIActionPreview.ExpectedHostileTargetCount = 1;
            }

            Params.AIActionPreview.ExpectedWeakening += Maneuver.GetAIWeakening(Encounter.Fight, ManeuverUser, AimTarget);

            return true;
        }
    }
}
