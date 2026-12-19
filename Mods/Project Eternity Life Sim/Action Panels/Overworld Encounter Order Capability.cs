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
    /// Lists the capabilities a combatant can use in the encounter, as its turn menu does, to order one of them on a target.
    /// The list shows them all: the combatant may lack the actions for one now and use it once it has them.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterOrderCapability : OverworldEncounterPanel
    {
        private readonly PlayerCharacter Ally;

        public ActionPanelOverworldEncounterOrderCapability(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, PlayerCharacter Ally)
            : base("OverworldEncounterOrderCapability", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Ally = Ally;
        }

        public override void OnSelect()
        {
            ListNextChoice.Clear();
            foreach (CharacterCapability AllyCapability in Encounter.GetCapabilitiesInEncounter(Ally))
            {
                AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOrderCapabilityTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally, AllyCapability));
            }

            if (ActionMenuCursor >= ListNextChoice.Count)
            {
                ActionMenuCursor = 0;
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Encounter.RealTime && !Encounter.IsPausedForOrders())
            {
                RemoveFromPanelList(this);
            }
            else if (Owner.CancelPressed() || ListNextChoice.Count == 0)
            {
                RemoveFromPanelList(this);
            }
            else if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, "Capability for " + Ally.Name, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Escape returns", new Vector2(40, 76), Color.LightGray);
            DrawNextChoice(g);
        }

        public override string ToString()
        {
            return "Use a capability";
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterOrderCapability(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally);
        }
    }

    /// <summary>
    /// Chooses the combatant the ordered capability aims at, hostile or allied, the ordered combatant included.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterOrderCapabilityTarget : OverworldEncounterPanel
    {
        private readonly PlayerCharacter Ally;
        private readonly CharacterCapability OrderedCapability;
        private readonly List<PlayerCharacter> ListTarget;

        public ActionPanelOverworldEncounterOrderCapabilityTarget(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, PlayerCharacter Ally, CharacterCapability OrderedCapability)
            : base("OverworldEncounterOrderCapabilityTarget", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Ally = Ally;
            this.OrderedCapability = OrderedCapability;
            ListTarget = new List<PlayerCharacter>();
        }

        public override void OnSelect()
        {
            ListTarget.Clear();
            foreach (PlayerCharacter Combatant in Encounter.Fight.Bodies)
            {
                if (Combatant.CurrentHP > 0)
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
                Ally.Combat.Tactics.GiveOrder(new CombatOrder(OrderedCapability, ListTarget[ActionMenuCursor]));
                MapManager.sndConfirm.Play();
                RemoveFromPanelList(this);
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, OrderedCapability.Name + " by " + Ally.Name + " on", new Vector2(40, 48), Color.LightGray);
            for (int T = 0; T < ListTarget.Count; T++)
            {
                PlayerCharacter ListedTarget = ListTarget[T];
                string Line = Encounter.GetTurnName(ListedTarget) + " " + ListedTarget.CurrentHP + "/" + ListedTarget.MaxHP + " HP";
                if (ListedTarget == Ally)
                {
                    Line += ", itself";
                }
                else if (Encounter.Fight.Relations.IsHostile(Ally, ListedTarget))
                {
                    Line += ", hostile";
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
            return OrderedCapability.Name;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterOrderCapabilityTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally, OrderedCapability);
        }
    }
}
