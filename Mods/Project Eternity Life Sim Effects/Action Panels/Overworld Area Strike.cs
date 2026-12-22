using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class ActionPanelOverworldAreaStrike : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly StanceAreaStrike AreaStrike;
        private List<PlayerCharacter> ListTarget;
        private AreaStrikeShapes Shape;
        private bool CanChooseLethal;
        private bool UseLethalDamage;

        public ActionPanelOverworldAreaStrike(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels,
            OverworldEncounter Encounter, PlayerCharacter Character, CharacterCapability Capability, StanceAreaStrike AreaStrike)
            : base("OverworldAreaStrike", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.AreaStrike = AreaStrike;
            ListTarget = new List<PlayerCharacter>();
        }

        public override void OnSelect()
        {
            CanChooseLethal = OverworldEncounter.IsNonlethalAttack(Character, OverworldEncounter.GetEncounterStrikeWeapon(Character));
        }

        public override void DoUpdate(GameTime GameTime)
        {
            if (!IsCurrent() || !AreaStrike.CanUse(Character, Capability) || Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (ActiveInputManager.InputLeftPressed() || ActiveInputManager.InputRightPressed())
            {
                if (Shape == AreaStrikeShapes.Cone)
                {
                    Shape = AreaStrikeShapes.Line;
                }
                else
                {
                    Shape = AreaStrikeShapes.Cone;
                }
                MapManager.sndSelection.Play();
            }
            if (CanChooseLethal && (Owner.KeyPressed(Keys.L) || ActiveInputManager.InputRButtonPressed()))
            {
                UseLethalDamage = !UseLethalDamage;
                MapManager.sndSelection.Play();
            }
            if (PointCursor())
            {
                Vector3 Aim = GetCursorGroundForCharacter();
                ListTarget = AreaStrike.GetTargets(Character, Shape, Aim);
                if ((Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
                    && AreaStrike.Use(Character, Capability, Shape, Aim, UseLethalDamage))
                {
                    RemoveFromPanelList(this);
                }
            }
            else
            {
                ListTarget.Clear();
            }
            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, "Aim " + AreaStrike.GetReachFeet(Shape) + "-foot " + Shape.ToString().ToLowerInvariant() + "    Left/Right changes shape",
                new Vector2(40, 48), Color.LightGray);
            if (CanChooseLethal)
            {
                string Mode = "Nonlethal";
                if (UseLethalDamage)
                {
                    Mode = "Lethal";
                }
                TextHelper.DrawText(g, Mode + "    L changes damage mode", new Vector2(40, 72), Color.LightGray);
            }
            for (int T = 0; T < Math.Min(ListTarget.Count, 6); T++)
            {
                PlayerCharacter Target = ListTarget[T];
                Color TextColor = Color.Yellow;
                if (!Encounter.Fight.Relations.IsHostile(Character, Target))
                {
                    TextColor = Color.Orange;
                }
                TextHelper.DrawText(g, Target.Name, new Vector2(40, 98 + T * 24), TextColor);
            }
            if (ListTarget.Count > 6)
            {
                TextHelper.DrawText(g, "+" + (ListTarget.Count - 6) + " more", new Vector2(40, 242), Color.LightGray);
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldAreaStrike(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, AreaStrike);
        }
    }
}
