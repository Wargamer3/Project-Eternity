using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Chooses the hostile a Strike hits, nearest first. Up and Down or the mouse pick it, Enter or a click strikes.
    /// A hostile out of reach stays listed so the player sees why it cannot be struck.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterStrikeTarget : OverworldEncounterPanel
    {
        const int LogHeight = 480;

        private readonly EncounterStrikeVariant StrikeVariant;
        private readonly List<PlayerCharacter> ListTarget;
        // What the spells on the character would answer to a Strike at each target, for those whose trigger it knows.
        private readonly List<string> ListWarning;

        public ActionPanelOverworldEncounterStrikeTarget(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            EncounterStrikeVariant StrikeVariant)
            : base("OverworldEncounterStrikeTarget", Owner, MapManager, Panels, Encounter, Character)
        {
            this.StrikeVariant = StrikeVariant;
            ListTarget = new List<PlayerCharacter>();
            ListWarning = new List<string>();
        }

        public override void OnSelect()
        {
            ListTarget.Clear();
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant == null || Combatant.CurrentHP <= 0 || !Encounter.Fight.Relations.IsHostile(Character, Combatant) || !EncounterAwareness.CanTarget(Encounter.Fight, Character, Combatant))
                {
                    continue;
                }

                int Index = 0;
                while (Index < ListTarget.Count && CombatFrame.Distance(Character, ListTarget[Index]) <= CombatFrame.Distance(Character, Combatant))
                {
                    Index++;
                }
                ListTarget.Insert(Index, Combatant);
            }

            ActionMenuCursor = 0;
            Weapon Attack = StrikeVariant.GetWeapon(Character);
            ListWarning.Clear();
            foreach (PlayerCharacter Target in ListTarget)
            {
                ListWarning.Add(KnownSpellTriggers.GetWarning(Encounter.Fight, CreatureAction.CreateStrike(Encounter.Fight, Character, Target, Attack, CreatureAction.Scopes.Whole)));
            }

            for (int T = 0; T < ListTarget.Count; T++)
            {
                if (Encounter.IsStrikeTarget(Character, ListTarget[T], Attack, StrikeVariant.Choice))
                {
                    ActionMenuCursor = T;
                    break;
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            Weapon Attack = StrikeVariant.GetWeapon(Character);
            if (Attack != null)
            {
                MapManager.AddGroundRing(ActionPanelOverworldEncounter.GetRingCenter(Character), Encounter.GetStrikeRange(Character, Attack, StrikeVariant.Choice), 3f, new Color(255, 80, 60, 200));
            }
            PlayerCharacter PointedHostile = EncounterPointer.GetPointedHostile(Encounter, Character, Owner);
            bool PointedTarget = PointedHostile != null && ListTarget.Contains(PointedHostile);
            if (PointedTarget && MouseHelper.MouseMoved() && ListTarget.IndexOf(PointedHostile) != ActionMenuCursor)
            {
                ActionMenuCursor = ListTarget.IndexOf(PointedHostile);
                MapManager.sndSelection.Play();
            }

            if (Owner.CancelPressed() || ListTarget.Count == 0)
            {
                RemoveFromPanelList(this);
                if (ListTarget.Count == 0)
                {
                    Encounter.Fight.LastResult = "No hostile target.";
                }
            }
            else if (ActiveInputManager.InputUpPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + ListTarget.Count - 1) % ListTarget.Count;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + 1) % ListTarget.Count;
                MapManager.sndSelection.Play();
            }
            else if (PointedTarget && MouseHelper.InputLeftButtonPressed())
            {
                Strike(PointedHostile);
                RemoveFromPanelList(this);
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                Strike(ListTarget[ActionMenuCursor]);
                RemoveFromPanelList(this);
            }

            Owner.EndKeys();
        }

        private void Strike(PlayerCharacter Target)
        {
            StrikeVariant.Strike(Encounter, Character, Target);
            MapManager.sndConfirm.Play();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, "Click the enemy to strike, or Up/Down and Enter. Escape or right click returns.", new Vector2(40, 48), Color.LightGray);
            Weapon Attack = StrikeVariant.GetWeapon(Character);
            for (int T = 0; T < ListTarget.Count; T++)
            {
                PlayerCharacter Target = ListTarget[T];
                float DistanceFeet = CombatFrame.Distance(Character, Target) / PracticeMath.ToUnits(1f);
                string Line = Encounter.GetTurnName(Target) + "    " + Target.CurrentHP + "/" + Target.MaxHP + " HP    " + DistanceFeet.ToString("0.0") + " ft    " + ListWarning[T];
                Color LineColor = Color.White;
                if (!Encounter.IsStrikeTarget(Character, Target, Attack, StrikeVariant.Choice))
                {
                    Line += "    out of reach";
                    LineColor = Color.Gray;
                }
                if (T == ActionMenuCursor)
                {
                    Line = "> " + Line;
                    LineColor = Color.Yellow;
                }

                TextHelper.DrawText(g, Line, new Vector2(40, 76 + T * 24), LineColor);
            }

            if (ActionMenuCursor < ListTarget.Count && Owner.Camera != null)
            {
                MapManager.DrawCursorColumn(g, Owner.Camera, ActionPanelOverworldEncounter.GetRingCenter(ListTarget[ActionMenuCursor]));
            }
            if (ActionMenuCursor < ListTarget.Count)
            {
                EncounterKnowledgeText.Draw(g, Encounter.Fight, Character, ListTarget[ActionMenuCursor], 76 + ListTarget.Count * 24);
            }
            PlayerCharacter PointedHostile = EncounterPointer.GetPointedHostile(Encounter, Character, Owner);
            if (PointedHostile != null)
            {
                ActionPanelOverworldEncounter.DrawPointedHostile(g, Encounter, Character, PointedHostile, Owner.Camera, MapManager, Attack, StrikeVariant.Choice);
            }
            EncounterLogText.Draw(g, Encounter.Fight, 80 + ListTarget.Count * 24, LogHeight);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterStrikeTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, StrikeVariant);
        }

        public override string ToString()
        {
            return "Choose Strike target";
        }
    }
}
