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
    /// Points the ground where a combatant goes before its posture takes over again.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterOrderPlace : OverworldEncounterPanel
    {
        private readonly PlayerCharacter Ally;
        private bool HasDestination;

        public ActionPanelOverworldEncounterOrderPlace(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, PlayerCharacter Ally)
            : base("OverworldEncounterOrderPlace", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Ally = Ally;
        }

        public override void OnSelect()
        {
            HasDestination = false;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Encounter.RealTime && !Encounter.IsPausedForOrders())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            if (PointCursor())
            {
                HasDestination = true;
            }

            if (Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
            }
            else if (HasDestination && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed() || MouseHelper.InputLeftButtonPressed()))
            {
                Ally.Combat.Tactics.GiveOrder(new CombatOrder(CursorGround.From(Owner.Cursor.LocalPosition), Owner.Cursor.CurrentMapInfo));
                MapManager.sndConfirm.Play();
                RemoveFromPanelList(this);
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, "Point the ground where " + Ally.Name + " goes. Click or Enter orders it; Escape returns.", new Vector2(40, 48), Color.LightGray);
            if (HasDestination && Owner.Camera != null)
            {
                MapManager.DrawCursorColumn(g, Owner.Camera, Owner.Cursor.WorldPosition);
            }
        }

        public override string ToString()
        {
            return "Go to";
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterOrderPlace(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally);
        }
    }
}
