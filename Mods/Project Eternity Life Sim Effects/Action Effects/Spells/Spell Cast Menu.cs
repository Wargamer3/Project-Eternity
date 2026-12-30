using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The menus a player goes through to cast a spell in a fight: how it is cast, its options, then its place or its targets.
    public sealed class SpellCastMenu
    {
        private readonly PlayerOverseer User;
        private readonly NavMapGameManager MapManager;
        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter SpellUser;
        private readonly CharacterCapability Capability;

        public SpellCastMenu(PlayerOverseer User, NavMapGameManager MapManager, OverworldEncounter Encounter, PlayerCharacter SpellUser, CharacterCapability Capability)
        {
            this.User = User;
            this.MapManager = MapManager;
            this.Encounter = Encounter;
            this.SpellUser = SpellUser;
            this.Capability = Capability;
        }

        public void Open(CastableSpell SpellToCast)
        {
            if (SpellToCast.GetDuplication() != null)
            {
                User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterDuplicate(User, MapManager, User.ActionHolder, Encounter, SpellUser, this, SpellToCast));
                return;
            }

            int ActionCost = SpellUser.Combat.GetDiscountedActionCost(Capability);
            if (SpellToCast.NeedsDestination())
            {
                User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterSpellDestination(User, MapManager, User.ActionHolder,
                    Encounter, SpellUser, Capability, SpellToCast, ActionCost));
                return;
            }

            // A barrier with options, as the metal of a wall, is placed once its option is chosen (ActionPanelOverworldEncounterSpellCastChoice).
            if (SpellToCast.NeedsPlacement() && SpellToCast.GetCastChoices().Count == 0)
            {
                User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterSpellBarrier(User, MapManager, User.ActionHolder,
                    Encounter, SpellUser, Capability, SpellToCast, ActionCost));
                return;
            }

            List<CastableSpell> ListWayCast = SpellToCast.CreateForEachWay();
            List<string> ListCastChoice = SpellToCast.GetCastChoices();
            List<int> ListActionsSpent = GetActionsSpentChoices(SpellUser, Capability, SpellToCast);
            bool CanAmp = SpellToCast.CanAmp();
            if (ListWayCast.Count == 1 && ListCastChoice.Count == 0 && ListActionsSpent.Count == 1 && !CanAmp && !SpellToCast.CanCastAtGuessedSpace(ListActionsSpent[0])
                && !CanCastAtSection(SpellToCast, ListActionsSpent[0]))
            {
                User.ActionHolder.AddToPanelListAndSelect(ActionPanelOverworldEncounterSpellTargets.CreateTargetPanel(User, MapManager, User.ActionHolder,
                    Encounter, SpellUser, Capability, SpellToCast, ListActionsSpent[0], ActionCost));
                return;
            }

            string Prompt = GetPromptName(SpellToCast) + "    Choose an option";
            if (ListActionsSpent.Count > 1 || ListWayCast.Count > 1)
            {
                Prompt = GetPromptName(SpellToCast) + "    Choose how to cast it";
            }

            bool HasOptions = ListCastChoice.Count > 0;
            if (!HasOptions)
            {
                ListCastChoice.Add(string.Empty);
            }

            // The actions the spell is cast with cost its user as many, less what makes the cast quicker.
            int Discount = Capability.ActionCost - ActionCost;
            SpellChoiceGroups WayGroups = new SpellChoiceGroups();
            foreach (CastableSpell WayCast in ListWayCast)
            {
                foreach (int ActionsSpent in ListActionsSpent)
                {
                    List<string> ListOfferedChoice = WayCast.GetCastChoices(ActionsSpent);
                    if (ListOfferedChoice.Count == 0 && !HasOptions)
                    {
                        ListOfferedChoice.Add(string.Empty);
                    }

                    foreach (string CastChoice in ListOfferedChoice)
                    {
                        WayGroups.Add(CastChoiceText.GetGroup(CastChoice), new ActionPanelOverworldEncounterSpellCastChoice(User, MapManager, User.ActionHolder, Encounter,
                            SpellUser, Capability, WayCast.CreateWithChoice(CastChoice), ActionsSpent, GetCost(SpellToCast, ActionsSpent, Discount)));
                    }
                }
            }

            List<ActionPanel> ListChoicePanel = WayGroups.CreateEncounterLines(User, MapManager, Encounter, SpellUser);
            AddGuessedSpaceChoices(ListChoicePanel, SpellToCast, ListActionsSpent, ListCastChoice, Discount);
            AddSectionChoices(ListChoicePanel, SpellToCast, ListActionsSpent, ListCastChoice, Discount);

            // The amp may offer its own options, such as the size of an amped cone.
            if (CanAmp)
            {
                CastableSpell AmpedSpell = SpellToCast.CreateAmped();
                List<string> ListAmpedChoice = AmpedSpell.GetCastChoices();
                if (ListAmpedChoice.Count == 0)
                {
                    ListAmpedChoice.Add(string.Empty);
                }

                foreach (int ActionsSpent in ListActionsSpent)
                {
                    foreach (string CastChoice in ListAmpedChoice)
                    {
                        ListChoicePanel.Add(new ActionPanelOverworldEncounterSpellCastChoice(User, MapManager, User.ActionHolder, Encounter, SpellUser,
                            Capability, AmpedSpell.CreateWithChoice(CastChoice), ActionsSpent, GetCost(SpellToCast, ActionsSpent, Discount)));
                    }
                }

                AddGuessedSpaceChoices(ListChoicePanel, AmpedSpell, ListActionsSpent, ListAmpedChoice, Discount);
            }

            User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(User, MapManager, User.ActionHolder,
                Encounter, SpellUser, Prompt, ListChoicePanel));
        }

        // A line for each way to cast a spell attack at one creature at a guessed space instead, for a creature its user can't detect.
        private void AddGuessedSpaceChoices(List<ActionPanel> ListChoicePanel, CastableSpell SpellToCast,
            List<int> ListActionsSpent, List<string> ListCastChoice, int Discount)
        {
            foreach (int ActionsSpent in ListActionsSpent)
            {
                foreach (string CastChoice in ListCastChoice)
                {
                    CastableSpell ChosenSpell = SpellToCast.CreateWithChoice(CastChoice);
                    if (ChosenSpell.CanCastAtGuessedSpace(ActionsSpent))
                    {
                        ListChoicePanel.Add(new ActionPanelOverworldEncounterSpellSpace(User, MapManager, User.ActionHolder, Encounter, SpellUser,
                            Capability, ChosenSpell, ActionsSpent, GetCost(SpellToCast, ActionsSpent, Discount)));
                    }
                }
            }
        }

        // A spell that can target an object can be cast at a section of a spell's barrier in its reach, as a wall of force to disintegrate.
        private void AddSectionChoices(List<ActionPanel> ListChoicePanel, CastableSpell SpellToCast,
            List<int> ListActionsSpent, List<string> ListCastChoice, int Discount)
        {
            foreach (int ActionsSpent in ListActionsSpent)
            {
                foreach (string CastChoice in ListCastChoice)
                {
                    CastableSpell ChosenSpell = SpellToCast.CreateWithChoice(CastChoice);
                    if (CanCastAtSection(ChosenSpell, ActionsSpent))
                    {
                        ListChoicePanel.Add(new ActionPanelOverworldEncounterSpellSection(User, MapManager, User.ActionHolder, Encounter, SpellUser,
                            Capability, ChosenSpell, ActionsSpent, GetCost(SpellToCast, ActionsSpent, Discount)));
                    }
                }
            }
        }

        private bool CanCastAtSection(CastableSpell SpellToCast, int ActionsSpent)
        {
            return SpellToCast.CanTargetBarrierSection(ActionsSpent) && BarrierSpellCast.GetTargets(Encounter.Fight, SpellToCast, ActionsSpent).Count > 0;
        }

        // The spell another one duplicates is named, instead of the action that casts it.
        private string GetPromptName(CastableSpell SpellToCast)
        {
            if (SpellToCast.Part != null)
            {
                return SpellToCast.CastSpell.Name;
            }

            return Capability.Name;
        }

        // A duplicate costs the actions of the spell that duplicates it, however it is cast.
        private int GetCost(CastableSpell SpellToCast, int ActionsSpent, int Discount)
        {
            if (SpellToCast.Part != null)
            {
                return Capability.ActionCost - Discount;
            }

            return ActionsSpent - Discount;
        }

        // The numbers of actions the spell can be cast with: those its skills do something with and its user has left to pay, from the capability's. A duplicate has its own.
        public static List<int> GetActionsSpentChoices(PlayerCharacter SpellUser, CharacterCapability Capability, CastableSpell SpellToCast)
        {
            int Discount = Capability.ActionCost - SpellUser.Combat.GetDiscountedActionCost(Capability);
            bool IsDuplicate = SpellToCast.Part != null;
            List<int> ListActionsSpent = new List<int>();
            if (!IsDuplicate)
            {
                ListActionsSpent.Add(Capability.ActionCost);
            }

            for (int A = SpellToCast.CastSpell.MinActions; A <= SpellToCast.CastSpell.MaxActions; A++)
            {
                bool CanPay = IsDuplicate || A - Discount <= SpellUser.Combat.ActionsLeft;
                if (!ListActionsSpent.Contains(A) && CanPay && SpellToCast.CanCastWithActions(A))
                {
                    ListActionsSpent.Add(A);
                }
            }

            if (ListActionsSpent.Count == 0)
            {
                ListActionsSpent.Add(SpellToCast.CastSpell.MaxActions);
            }

            ListActionsSpent.Sort();
            return ListActionsSpent;
        }
    }
}
