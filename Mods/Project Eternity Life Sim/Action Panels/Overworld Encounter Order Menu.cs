using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The orders the player can give one of its combatants: a place to go or a capability to use first, a posture, a character to follow or a hostile to strike first.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterOrderMenu : OverworldEncounterPanel
    {
        private readonly PlayerCharacter Ally;

        public ActionPanelOverworldEncounterOrderMenu(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, PlayerCharacter Ally)
            : base("OverworldEncounterOrderMenu", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Ally = Ally;
        }

        public override void OnSelect()
        {
            ListNextChoice.Clear();
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOrderPlace(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally));
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOrderCapability(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally));
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOrderPosture(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally, CombatTactics.Postures.Free));
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOrderPosture(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally, CombatTactics.Postures.Charge));
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOrderPosture(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally, CombatTactics.Postures.Defensive));
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOrderPosture(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally, CombatTactics.Postures.Retreat));
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOrderPosture(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally, CombatTactics.Postures.HoldPosition));
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOrderTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally, ActionPanelOverworldEncounterOrderTarget.Kinds.Follow));
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOrderTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally, ActionPanelOverworldEncounterOrderTarget.Kinds.Focus));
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
            else if (Owner.CancelPressed())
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
            TextHelper.DrawText(g, "Orders for " + ToString(), new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Escape returns", new Vector2(40, 76), Color.LightGray);
            DrawNextChoice(g);
        }

        public override string ToString()
        {
            CombatTactics Tactics = Ally.Combat.Tactics;
            string Line = Ally.Name + " " + Ally.CurrentHP + "/" + Ally.MaxHP + " HP, " + ActionPanelOverworldEncounterOrderPosture.GetPostureName(Tactics.Posture);
            if (Tactics.Posture == CombatTactics.Postures.Follow && Tactics.FollowedCharacter != null)
            {
                Line += " " + Tactics.FollowedCharacter.Name;
            }
            if (Tactics.HasFocusTarget())
            {
                Line += ", focus on " + Tactics.GetFocusTarget().Name;
            }
            if (Tactics.HasOrder())
            {
                CombatOrder Order = Tactics.GetOrder();
                if (Order.Kind == CombatOrder.Kinds.MoveTo)
                {
                    Line += ", then going to a place";
                }
                else
                {
                    Line += ", then " + Order.Capability.Name + " on " + Order.Target.Name;
                }
            }

            return Line;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterOrderMenu(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally);
        }
    }

    /// <summary>
    /// Gives a posture to a combatant as soon as it is chosen. Holding a position holds the place where the combatant stands.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterOrderPosture : OverworldEncounterPanel
    {
        private readonly PlayerCharacter Ally;
        private readonly CombatTactics.Postures Posture;

        public ActionPanelOverworldEncounterOrderPosture(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter,
            PlayerCharacter Character, PlayerCharacter Ally, CombatTactics.Postures Posture)
            : base("OverworldEncounterOrderPosture", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Ally = Ally;
            this.Posture = Posture;
        }

        public static string GetPostureName(CombatTactics.Postures Posture)
        {
            switch (Posture)
            {
                case CombatTactics.Postures.Charge:
                    return "charging";

                case CombatTactics.Postures.Defensive:
                    return "defensive";

                case CombatTactics.Postures.Retreat:
                    return "retreating";

                case CombatTactics.Postures.HoldPosition:
                    return "holding";

                case CombatTactics.Postures.Follow:
                    return "following";

                default:
                    return "fighting freely";
            }
        }

        public override void OnSelect()
        {
            if (Posture == CombatTactics.Postures.HoldPosition)
            {
                Ally.Combat.Tactics.OrderHoldPosition(Ally.Position, Ally.SharedMapContex.CurrentMapInfo);
            }
            else
            {
                Ally.Combat.Tactics.OrderPosture(Posture);
            }

            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override string ToString()
        {
            switch (Posture)
            {
                case CombatTactics.Postures.Charge:
                    return "Charge";

                case CombatTactics.Postures.Defensive:
                    return "Play defensively";

                case CombatTactics.Postures.Retreat:
                    return "Retreat";

                case CombatTactics.Postures.HoldPosition:
                    return "Hold this position";

                default:
                    return "Fight freely";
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
            return new ActionPanelOverworldEncounterOrderPosture(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Ally, Posture);
        }
    }
}
