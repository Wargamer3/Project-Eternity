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
    /// Chooses the character a combatant follows, among its standing allies, or the hostile it strikes first.
    /// The first line of the hostiles lets the combatant strike the nearest one again.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterOrderTarget : OverworldEncounterPanel
    {
        public enum Kinds { Follow, Focus }

        private readonly PlayerCharacter Ally;
        private readonly Kinds Kind;
        private readonly List<PlayerCharacter> ListTarget;

        public ActionPanelOverworldEncounterOrderTarget(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, PlayerCharacter Ally, Kinds Kind)
            : base("OverworldEncounterOrderTarget", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Ally = Ally;
            this.Kind = Kind;
            ListTarget = new List<PlayerCharacter>();
        }

        public override void OnSelect()
        {
            ListTarget.Clear();
            if (Kind == Kinds.Focus)
            {
                ListTarget.Add(null);
            }

            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant == Ally || Combatant.CurrentHP <= 0)
                {
                    continue;
                }

                bool Hostile = Encounter.Fight.Relations.IsHostile(Ally, Combatant);
                if ((Kind == Kinds.Focus && Hostile) || (Kind == Kinds.Follow && Encounter.Fight.Relations.IsAllied(Ally, Combatant)))
                {
                    ListTarget.Add(Combatant);
                }
            }

            ActionMenuCursor = 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Encounter.RealTime && !Encounter.IsPausedForOrders())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed() || ListTarget.Count == 0)
            {
                RemoveFromPanelList(this);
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
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                GiveOrder(ListTarget[ActionMenuCursor]);
                MapManager.sndConfirm.Play();
                RemoveFromPanelList(this);
            }

            Owner.EndKeys();
        }

        private void GiveOrder(PlayerCharacter Target)
        {
            if (Kind == Kinds.Follow)
            {
                Ally.Combat.Tactics.OrderFollow(Target);
            }
            else if (Target == null)
            {
                Ally.Combat.Tactics.ClearFocus();
            }
            else
            {
                Ally.Combat.Tactics.OrderFocus(Target);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, ToString() + " for " + Ally.Name, new Vector2(40, 48), Color.LightGray);
            for (int T = 0; T < ListTarget.Count; T++)
            {
                string Line = "Nearest hostile";
                if (ListTarget[T] != null)
                {
                    Line = Encounter.GetTurnName(ListTarget[T]) + " " + ListTarget[T].CurrentHP + "/" + ListTarget[T].MaxHP + " HP";
                }

                Color LineColor = Color.White;
                if (T == ActionMenuCursor)
                {
                    LineColor = Color.Yellow;
                }

                TextHelper.DrawText(g, Line, new Vector2(40, 76 + T * 24), LineColor);
            }
        }

        public override string ToString()
        {
            if (Kind == Kinds.Follow)
            {
                return "Follow";
            }

            return "Strike first";
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterOrderTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally, Kind);
        }
    }
}
