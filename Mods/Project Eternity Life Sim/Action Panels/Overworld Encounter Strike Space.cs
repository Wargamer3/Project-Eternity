using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Chooses the Strike and the space it goes to, for a creature the character can't detect. Up and Down pick the Strike among those the turn menu lists,
    /// the mouse points at the space, shown with the Strike's reach, and Enter strikes it (OverworldEncounter.StrikeGuessedSpace).
    /// </summary>
    public sealed class ActionPanelOverworldEncounterStrikeSpace : OverworldEncounterPanel
    {
        private List<EncounterStrikeVariant> ListStrikeVariant;
        private bool HasPoint;

        public ActionPanelOverworldEncounterStrikeSpace(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterStrikeSpace", Owner, MapManager, Panels, Encounter, Character)
        {
            ListStrikeVariant = new List<EncounterStrikeVariant>();
        }

        public override void OnSelect()
        {
            HasPoint = false;
            ListStrikeVariant = ActionPanelOverworldEncounter.GetStrikeVariants(Encounter, Character);
            ActionMenuCursor = 0;
            Encounter.Fight.LastResult = "Choose the Strike and the space to Strike.";
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || Owner.CancelPressed() || ListStrikeVariant.Count == 0)
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (ActiveInputManager.InputUpPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + ListStrikeVariant.Count - 1) % ListStrikeVariant.Count;
                MapManager.sndSelection.Play();
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + 1) % ListStrikeVariant.Count;
                MapManager.sndSelection.Play();
            }

            EncounterStrikeVariant ChosenStrike = ListStrikeVariant[ActionMenuCursor];
            Weapon Attack = ChosenStrike.GetWeapon(Character);
            if (Attack != null)
            {
                MapManager.AddGroundRing(ActionPanelOverworldEncounter.GetRingCenter(Character), Encounter.GetStrikeRange(Character, Attack, ChosenStrike.Choice), 3f, new Color(255, 80, 60, 200));
            }

            if (PointCursor())
            {
                HasPoint = true;
            }

            if (HasPoint && Attack != null && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                if (Encounter.StrikeGuessedSpace(Character, GetCursorGroundForCharacter(), Attack, ChosenStrike.Choice))
                {
                    RemoveFromPanelList(this);
                }
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Up/Down chooses the Strike, point at a space. Enter strikes it; Escape returns.", new Vector2(40, 76), Color.LightGray);
            for (int S = 0; S < ListStrikeVariant.Count; S++)
            {
                string Line = ListStrikeVariant[S].GetName(Character);
                Color LineColor = Color.White;
                if (S == ActionMenuCursor)
                {
                    Line = "> " + Line;
                    LineColor = Color.Yellow;
                }

                TextHelper.DrawText(g, Line, new Vector2(40, 104 + S * 24), LineColor);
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
            return new ActionPanelOverworldEncounterStrikeSpace(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }
    }
}
