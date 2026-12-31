using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Uses a spell, a feat or an action of a creature in an action fight: at once, without a menu or a turn to wait for. The rules of the capability stay, as its slots,
    /// its range, its rolls and its casting motion. What it costs in actions says how long its user then waits to use it again.
    /// </summary>
    public static class ActionCapabilityUse
    {
        private const double ShortestCooldownSeconds = .5d;
        private const double CooldownSecondsPerAction = 1.5d;
        // How recent the last blow of its user has to be for what goes on with an attack (the Press trait).
        private const double PressSeconds = 2.5d;
        private const string PressTraitName = "Press";
        private const string AttackTraitName = "Attack";

        // WantedFoe: the foe its user faces. Null without one. AimYaw: which way it goes, for a spell that takes its user somewhere.
        // False when it can't be used now: LastResult of the fight says why.
        public static bool Use(OverworldEncounter Encounter, PlayerCharacter User, CharacterCapability UsedCapability, PlayerCharacter WantedFoe, float AimYaw)
        {
            if (!IsUsable(Encounter, User, UsedCapability))
            {
                Encounter.Fight.LastResult = UsedCapability.Name + " can't be used now.";
                return false;
            }

            bool HasRoomAhead = ActionTeleportAim.Point(Encounter, User, AimYaw);
            PlayerCharacter Target = ActionAim.GetTarget(Encounter, User, UsedCapability, WantedFoe);
            if (Target == null && HasRoomAhead && ActionAim.GetPreview(User, UsedCapability, User).ExpectedMoveUnits > 0f)
            {
                Target = User;
            }

            bool IsStarted;
            if (Target != null)
            {
                IsStarted = UseOn(Encounter, User, UsedCapability, Target);
            }
            else
            {
                IsStarted = UseAnyway(Encounter, User, UsedCapability, WantedFoe);
            }

            if (!IsStarted)
            {
                Encounter.Fight.LastResult = UsedCapability.Name + " reaches nobody from here.";
            }

            ActionTeleportAim.Forget(User);
            return IsStarted;
        }

        // Nothing good is expected from it, as from what only marks a prey, or from a ball of fire too close to its user: its player decides, and the rules say whether it can be done.
        private static bool UseAnyway(OverworldEncounter Encounter, PlayerCharacter User, CharacterCapability UsedCapability, PlayerCharacter WantedFoe)
        {
            // An attack out of reach would only miss.
            if (SaveEffect.HasTraitName(UsedCapability.ListTraitsRelativePath, AttackTraitName))
            {
                return false;
            }

            return (WantedFoe != null && UseOn(Encounter, User, UsedCapability, WantedFoe)) || UseOn(Encounter, User, UsedCapability, User);
        }

        public static bool UseOn(OverworldEncounter Encounter, PlayerCharacter User, CharacterCapability UsedCapability, PlayerCharacter Target)
        {
            ActionFighter Fighter = Encounter.Action.GetFighter(User);
            Encounter.RefillActions(User);
            if (!Encounter.StartCapabilityInAction(User, UsedCapability, Target))
            {
                return false;
            }

            Fighter.Cooldowns.Start(ActionShortcuts.GetKey(UsedCapability), GetCooldownSeconds(UsedCapability));
            Fighter.Perform(UsedCapability, Target);
            return true;
        }

        // True when nothing but the lack of a target could keep the user from using it now.
        public static bool IsUsable(OverworldEncounter Encounter, PlayerCharacter User, CharacterCapability UsedCapability)
        {
            ActionFighter Fighter = Encounter.Action.GetFighter(User);
            if (!Fighter.CanPerform() || !Fighter.Cooldowns.IsReady(ActionShortcuts.GetKey(UsedCapability)))
            {
                return false;
            }

            Encounter.RefillActions(User);
            if (SaveEffect.HasTraitName(UsedCapability.ListTraitsRelativePath, PressTraitName))
            {
                if (Fighter.GetSecondsSinceAttack() > PressSeconds)
                {
                    return false;
                }

                // It counts as the attack that follows another one, with its penalty.
                User.Combat.StrikesThisTurn = 1;
            }

            return CanActivate(User, UsedCapability);
        }

        private static bool CanActivate(PlayerCharacter User, CharacterCapability UsedCapability)
        {
            UsedCapability.Init(User.SharedMapContex);
            KeptSpellCasts KeptCasts = LifeSimCharacterParams.GlobalParams.SpellCasts.KeptCasts;
            KeptCasts.StartKeeping();
            bool HasUsableEffect = false;
            foreach (ActionEffect UsedEffect in UsedCapability.ListActionEffect)
            {
                if (UsedEffect.CanActivate(UsedCapability))
                {
                    HasUsableEffect = true;
                    break;
                }
            }

            KeptCasts.StopKeeping();
            return HasUsableEffect;
        }

        public static double GetCooldownSeconds(CharacterCapability UsedCapability)
        {
            int ActionCost = UsedCapability.ActionCost;
            return ShortestCooldownSeconds + CooldownSecondsPerAction * Math.Max(1, ActionCost);
        }
    }
}
