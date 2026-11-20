using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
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

        public ActionPanelViewCharacterActions(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.ActiveCharacter = ActiveCharacter;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActiveInputManager.InputConfirmPressed())
            {
                ActiveCharacter.ArrayCapability[ActionMenuCursor].ActivateFromMenu();
            }
            else if (ActiveInputManager.InputLeftPressed())
            {
                AddToPanelListAndSelect(new ActionPanelViewCharacter(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                AddToPanelListAndSelect(new ActionPanelViewCharacterInventory(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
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

            if (ActiveCharacter.ArrayCapability != null)
            {
                for (int C = 0; C < ActiveCharacter.ArrayCapability.Length; C++)
                {
                    CharacterCapability Capability = ActiveCharacter.ArrayCapability[C];
                    if (Capability != null)
                    {
                        if (Capability.ActionCost == 0)
                        {
                            ListFreeActions.Add(Capability.Name);
                        }
                        else
                        {
                            ListActions.Add(Capability.Name);
                        }
                    }
                }
            }

            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Attacks", ListAttacks);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Actions", ListActions);
            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Reactions", new List<string>());
            ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Free Actions", ListFreeActions);
        }

        static string WeaponLine(Weapon Held)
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
