using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One way to cast a spell attack: at a space the spell user guesses for a creature it can't detect. Selecting the line lets the player point at the space;
    /// Enter casts the spell there (CastableSpell.CastAtGuessedSpace).
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpellSpace : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly CastableSpell SpellToCast;
        // The actions the spell is cast with, and the actions its user pays, fewer for a cast made quicker.
        private readonly int ActionsSpent;
        private readonly int ActionCost;
        private bool HasPoint;

        public ActionPanelOverworldEncounterSpellSpace(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, CastableSpell SpellToCast, int ActionsSpent, int ActionCost)
            : base("OverworldEncounterSpellSpace", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.SpellToCast = SpellToCast;
            this.ActionsSpent = ActionsSpent;
            this.ActionCost = ActionCost;
        }

        public override void OnSelect()
        {
            HasPoint = false;
            Encounter.Fight.LastResult = "Choose the space to cast " + SpellToCast.CastSpell.Name + " at.";
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (PointCursor())
            {
                HasPoint = true;
            }

            if (HasPoint && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                Vector3 Point = GetCursorGroundForCharacter();
                if (SpellToCast.CanReachGuessedSpace(ActionsSpent, Point))
                {
                    RemoveFromPanelList(this);
                    Encounter.UseManeuver(Character, Capability, new CastSpellManeuver(SpellToCast.CreateAtGuessedSpace(Point), ActionsSpent), null, ActionCost);
                    if (ListActionMenuChoice.HasMainPanel)
                    {
                        ListActionMenuChoice.Last().OnSelect();
                    }
                }
                else
                {
                    Encounter.Fight.LastResult = "Choose a space within range that you can see.";
                }
            }

            Owner.EndKeys();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Point at a space. Enter casts; Escape returns.", new Vector2(40, 76), Color.LightGray);
        }

        // As the line of the same cast at a creature (ActionPanelOverworldEncounterSpellCastChoice), with the space.
        public override string ToString()
        {
            string Way = "at a space, ";
            if (SpellToCast.SpendsSpellSlotWithItem)
            {
                Way += "1 charge and a spell slot, ";
            }

            if (SpellToCast.Amped)
            {
                Way = "amped, 1 Focus Point, " + Way;
            }

            if (SpellToCast.Choice.Length == 0)
            {
                return Capability.Name + " (" + Way + ActionCost + ")";
            }

            return Capability.Name + " (" + System.IO.Path.GetFileName(SpellToCast.Choice) + ", " + Way + ActionCost + ")";
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpellSpace(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, SpellToCast, ActionsSpent, ActionCost);
        }
    }
}
