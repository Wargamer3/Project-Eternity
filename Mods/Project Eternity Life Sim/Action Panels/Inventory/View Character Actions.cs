using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelViewCharacterActions : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ViewCharacterActions";

        private readonly PlayerCharacter ActiveCharacter;
        private readonly List<CharacterCapability> ListCapability;

        public ActionPanelViewCharacterActions(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.ActiveCharacter = ActiveCharacter;
            ListCapability = new List<CharacterCapability>();
        }

        // Runs again each time a panel closes over this one. The actions can have changed since, so the cursor follows the action it was on, not its line.
        public override void OnSelect()
        {
            CharacterCapability HighlightedCapability = null;
            if (ActionMenuCursor < ListCapability.Count)
            {
                HighlightedCapability = ListCapability[ActionMenuCursor];
            }

            CopyMenuActions(ActiveCharacter, ListCapability);
            ActionMenuCursor = Math.Max(0, ListCapability.IndexOf(HighlightedCapability));
        }

        internal static void CopyMenuActions(PlayerCharacter ActiveCharacter, List<CharacterCapability> ListCapability)
        {
            ListCapability.Clear();
            List<string> ListCapabilityPath = new List<string>();
            foreach (CharacterCapability CharacterAction in ActiveCharacter.GetEncounterCapabilities())
            {
                if (IsCharacterAction(ActiveCharacter, CharacterAction) || CanActivateExplorationActivity(ActiveCharacter, CharacterAction))
                {
                    ListCapability.Add(CharacterAction);
                    ListCapabilityPath.Add(CharacterAction.RelativePath);
                }
            }

            // The capabilities of the carried items that can be used now, such as lighting a torch.
            List<CharacterCapability> ListItemCapability = new List<CharacterCapability>();
            ActiveCharacter.Inventory.CopyCarriedItemCapabilities(ListItemCapability);
            foreach (CharacterCapability ItemCapability in ListItemCapability)
            {
                if (CanActivateExplorationActivity(ActiveCharacter, ItemCapability))
                {
                    ListCapability.Add(ItemCapability);
                }
            }

            // The exploration activities every character has, unless one of its own capabilities is the same.
            foreach (CharacterCapability SharedActivity in LifeSimCharacterParams.ListExplorationCapability)
            {
                if (!ListCapabilityPath.Contains(SharedActivity.RelativePath) && CanActivateExplorationActivity(ActiveCharacter, SharedActivity))
                {
                    ListCapability.Add(SharedActivity);
                }
            }
        }

        /// <summary>
        /// The capabilities of the character's own action list are always shown.
        /// </summary>
        private static bool IsCharacterAction(PlayerCharacter ActiveCharacter, CharacterCapability Capability)
        {
            return ActiveCharacter.ArrayCapability != null && Array.IndexOf(ActiveCharacter.ArrayCapability, Capability) >= 0;
        }

        /// <summary>
        /// An exploration activity is a capability the character gained elsewhere and can activate now, outside an encounter.
        /// </summary>
        private static bool CanActivateExplorationActivity(PlayerCharacter ActiveCharacter, CharacterCapability Capability)
        {
            if (ActiveCharacter.Combat.CombatEncounter != null)
            {
                return false;
            }

            Capability.Init(ActiveCharacter.SharedMapContex);
            foreach (ActionEffect ActiveEffect in Capability.ListActionEffect)
            {
                if (ActiveEffect.CanActivate(Capability))
                {
                    return true;
                }
            }

            return false;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                if (ActionMenuCursor < ListCapability.Count)
                {
                    CharacterCapability Capability = ListCapability[ActionMenuCursor];
                    UseMenuAction(ActiveCharacter, Capability);
                }
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < ListCapability.Count)
            {
                ActionMenuCursor++;
            }
            else if (ActiveInputManager.InputLeftPressed())
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelViewCharacter(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelViewCharacterInventory(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
            }
        }

        internal static void UseMenuAction(PlayerCharacter ActiveCharacter, CharacterCapability Capability)
        {
            Capability.Init(ActiveCharacter.SharedMapContex);
            if (!Capability.ActivateFromMenu())
            {
                ActiveCharacter.Logs.AddLog(Capability.Name + " has no activation effect.");
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelViewCharacterActions(Owner, ActiveCharacter, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelViewCharacter.DrawHeader(g, ActiveCharacter);
            ActionPanelViewCharacter.DrawLeftPart(g, ActiveCharacter);

            int MenuWidth = 600;
            int MenuX = 200;
            int MenuY = 30;
            List<string> ListAttacks = new List<string>();
            List<string> ListActions = new List<string>();
            List<string> ListFreeActions = new List<string>();
            List<string> ListExploration = new List<string>();
            if (ActiveCharacter.Combat.ListWeapon != null)
            {
                for (int W = 0; W < ActiveCharacter.Combat.ListWeapon.Count; W++)
                {
                    Weapon Held = ActiveCharacter.Combat.ListWeapon[W];
                    if (Held != null)
                    {
                        ListAttacks.Add(WeaponLine(Held));
                    }
                }
            }

            if (ActiveCharacter.Combat.HasShield)
            {
                ListAttacks.Add("Shield");
            }

            for (int C = 0; C < ListCapability.Count; C++)
            {
                CharacterCapability Capability = ListCapability[C];
                string Label = Capability.Name;
                if (C == ActionMenuCursor)
                {
                    Label = "> " + Label;
                }
                if (!IsCharacterAction(ActiveCharacter, Capability))
                {
                    ListExploration.Add(Label);
                }
                else if (Capability.ActionCost == 0)
                {
                    ListFreeActions.Add(Label);
                }
                else
                {
                    ListActions.Add(Label);
                }
            }

            if (ActiveCharacter.Combat.Focus.Capacity > 0)
            {
                ListExploration.Add("Focus " + ActiveCharacter.Combat.Focus.Points + "/" + ActiveCharacter.Combat.Focus.Capacity);
            }
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Attacks", ListAttacks);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Actions", ListActions);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Reactions", new List<string>());
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Free Actions", ListFreeActions);
            if (ListExploration.Count > 0)
            {
                ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Exploration", ListExploration);
            }
        }

        internal static string WeaponLine(Weapon Held)
        {
            string Line = Held.Name;
            if (Held.Damage != null && Held.Damage.Length > 0)
            {
                Line += "  " + Held.Damage;
            }

            if (Held.DamageType != null && Held.DamageType.Length > 0)
            {
                Line += "  " + Held.DamageType;
            }

            return Line;
        }
    }
}
