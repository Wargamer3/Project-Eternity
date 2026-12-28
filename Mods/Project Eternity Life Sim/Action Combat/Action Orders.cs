using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a player calls out to the characters of its group in an action fight, without stopping it. The pause gives each of them its own orders.
    public static class ActionOrders
    {
        public enum Orders { None, AttackTarget, StayClose, FallBack, FightFreely }

        // FacedFoe: null when the player faces none.
        public static void Give(PlayerOverseer Player, OverworldEncounter Encounter, PlayerCharacter DrivenCharacter, PlayerCharacter FacedFoe, Orders Order)
        {
            ActionFighter Fighter = Encounter.Action.GetFighter(DrivenCharacter);
            List<PlayerCharacter> ListCompanion = GetCompanions(Player, Encounter, DrivenCharacter);
            if (ListCompanion.Count == 0)
            {
                Fighter.Notify("Nobody is there to follow the order.");
                return;
            }

            if (Order == Orders.AttackTarget && FacedFoe == null)
            {
                Fighter.Notify("Face a foe to have it attacked.");
                return;
            }

            foreach (PlayerCharacter Companion in ListCompanion)
            {
                SetTactics(Companion.Combat.Tactics, DrivenCharacter, FacedFoe, Order);
                Encounter.ForgetAIPlan(Companion);
                Encounter.Action.GetBrain(Companion).HastenDecision();
            }

            Fighter.Notify(GetCall(Encounter, ListCompanion, FacedFoe, Order));
        }

        // The player goes on with another character: those that stayed close to the one it leaves stay close to the new one, and the one it leaves follows the order the new one had.
        public static void PassOn(PlayerOverseer Player, OverworldEncounter Encounter, PlayerCharacter LeftCharacter, PlayerCharacter NextCharacter)
        {
            CombatTactics LeftTactics = LeftCharacter.Combat.Tactics;
            CombatTactics NextTactics = NextCharacter.Combat.Tactics;
            LeftTactics.Reset();
            if (NextTactics.Posture == CombatTactics.Postures.Follow)
            {
                LeftTactics.OrderFollow(NextCharacter);
            }
            else if (NextTactics.Posture != CombatTactics.Postures.HoldPosition)
            {
                LeftTactics.OrderPosture(NextTactics.Posture);
            }

            if (NextTactics.HasFocusTarget())
            {
                LeftTactics.OrderFocus(NextTactics.GetFocusTarget());
            }

            NextTactics.Reset();
            foreach (PlayerCharacter Companion in GetCompanions(Player, Encounter, NextCharacter))
            {
                if (Companion.Combat.Tactics.Posture == CombatTactics.Postures.Follow && Companion.Combat.Tactics.FollowedCharacter == LeftCharacter)
                {
                    Companion.Combat.Tactics.OrderFollow(NextCharacter);
                }
            }
        }

        // True when the player has someone to give orders to.
        public static bool HasCompanion(PlayerOverseer Player, OverworldEncounter Encounter, PlayerCharacter DrivenCharacter)
        {
            return GetCompanions(Player, Encounter, DrivenCharacter).Count > 0;
        }

        // What the combatant was told to do, in a few words. Empty for one that fights as it likes.
        public static string GetShownOrder(PlayerCharacter Combatant)
        {
            CombatTactics Tactics = Combatant.Combat.Tactics;
            switch (Tactics.Posture)
            {
                case CombatTactics.Postures.Follow:
                    return "stays close";

                case CombatTactics.Postures.Retreat:
                    return "falls back";

                case CombatTactics.Postures.Free:
                    if (Tactics.HasFocusTarget())
                    {
                        return "on your target";
                    }

                    return string.Empty;

                default:
                    return ActionPanelOverworldEncounterOrderPosture.GetPostureName(Tactics.Posture);
            }
        }

        // Those of its group on their feet that no player drives.
        private static List<PlayerCharacter> GetCompanions(PlayerOverseer Player, OverworldEncounter Encounter, PlayerCharacter DrivenCharacter)
        {
            List<PlayerCharacter> ListCompanion = new List<PlayerCharacter>();
            foreach (PlayerCharacter Member in Player.Session.GetOrderedGroup())
            {
                if (Member != DrivenCharacter && Member.CurrentHP > 0 && !ActionCombat.HasPlayer(Member) && Encounter.Fight.Bodies.Contains(Member))
                {
                    ListCompanion.Add(Member);
                }
            }

            return ListCompanion;
        }

        private static void SetTactics(CombatTactics Tactics, PlayerCharacter DrivenCharacter, PlayerCharacter FacedFoe, Orders Order)
        {
            Tactics.Reset();
            switch (Order)
            {
                case Orders.AttackTarget:
                    Tactics.OrderFocus(FacedFoe);
                    break;

                case Orders.StayClose:
                    Tactics.OrderFollow(DrivenCharacter);
                    break;

                case Orders.FallBack:
                    Tactics.OrderPosture(CombatTactics.Postures.Retreat);
                    break;
            }
        }

        // A lone companion is called by its name.
        private static string GetCall(OverworldEncounter Encounter, List<PlayerCharacter> ListCompanion, PlayerCharacter FacedFoe, Orders Order)
        {
            if (ListCompanion.Count == 1)
            {
                return GetNamedCall(Encounter, ListCompanion[0].Name, FacedFoe, Order);
            }

            switch (Order)
            {
                case Orders.AttackTarget:
                    return "Everyone on " + Encounter.GetTurnName(FacedFoe) + "!";

                case Orders.StayClose:
                    return "Stay close to me!";

                case Orders.FallBack:
                    return "Fall back!";

                default:
                    return "Fight as you like!";
            }
        }

        private static string GetNamedCall(OverworldEncounter Encounter, string CompanionName, PlayerCharacter FacedFoe, Orders Order)
        {
            switch (Order)
            {
                case Orders.AttackTarget:
                    return CompanionName + ", on " + Encounter.GetTurnName(FacedFoe) + "!";

                case Orders.StayClose:
                    return CompanionName + ", stay close to me!";

                case Orders.FallBack:
                    return CompanionName + ", fall back!";

                default:
                    return CompanionName + ", fight as you like!";
            }
        }
    }
}
