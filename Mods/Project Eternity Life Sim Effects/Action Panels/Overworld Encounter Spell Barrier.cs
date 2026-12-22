using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Places the barrier a spell raises (BarrierPlacementCursor), within the spell's range and in the spell user's sight. Tab switches to the other shape the spell
    /// allows, as a ring, Page Up and Page Down change the height of a block, and Space raises a path or the blocks placed. Escape takes back the last point, then
    /// declines. Confirming a place where the barrier can stand goes on to cast the spell.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSpellBarrier : OverworldEncounterPanel
    {
        private readonly CharacterCapability Capability;
        private readonly CastableSpell SpellToCast;
        private readonly int ActionCost;
        private readonly BarrierPlacementCursor PlacementCursor;

        public ActionPanelOverworldEncounterSpellBarrier(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, CastableSpell SpellToCast, int ActionCost)
            : base("OverworldEncounterSpellBarrier", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.SpellToCast = SpellToCast;
            this.ActionCost = ActionCost;
            int RangeFeet = SpellToCast.Prepare(SpellToCast.GetCastRank(), 0, null).RangeFeet;
            PlacementCursor = new BarrierPlacementCursor(Encounter, Character, SpellToCast.CastSpell.Name, SpellToCast.GetBarrierForm(), RangeFeet);
        }

        public override void OnSelect()
        {
            PlacementCursor.Start();
        }

        public override void DoUpdate(GameTime Time)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            if (Owner.CancelPressed())
            {
                if (!PlacementCursor.HasPlacedPoint())
                {
                    RemoveFromPanelList(this);
                    Owner.EndKeys();
                    return;
                }

                PlacementCursor.TakeBackPoint();
            }

            Owner.Session.WatchFight(Character);
            if (ReadPointerTarget(null, true, out ChunkSurfaceHit Hit))
            {
                PlacementCursor.PointAt(GetHitPointForCharacter(Hit));
            }

            if (Owner.KeyPressed(Keys.Tab))
            {
                PlacementCursor.SwitchShape();
            }
            else if (Owner.KeyPressed(Keys.L))
            {
                PlacementCursor.SwitchLaid();
            }
            else if (Owner.KeyPressed(Keys.PageUp) || ActiveInputManager.InputRButtonPressed())
            {
                PlacementCursor.ChangeHeight(5);
            }
            else if (Owner.KeyPressed(Keys.PageDown) || ActiveInputManager.InputLButtonPressed())
            {
                PlacementCursor.ChangeHeight(-5);
            }

            if (PlacementCursor.IsPointing())
            {
                PlaceCursorForCharacter(PlacementCursor.GetPointedPoint());
                PlacementCursor.AddPreview(MapManager);
            }

            BarrierPlacement ChosenPlacement = null;
            if (PlacementCursor.IsPointing() && !PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                ChosenPlacement = PlacementCursor.PlacePoint();
            }
            else if (Owner.KeyPressed(Keys.Space))
            {
                ChosenPlacement = PlacementCursor.FinishPoints();
            }

            if (ChosenPlacement != null)
            {
                CastAt(ChosenPlacement);
            }

            Owner.EndKeys();
        }

        private void CastAt(BarrierPlacement Placement)
        {
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability,
                new CastSpellManeuver(SpellToCast.CreateWithPlacement(Placement), ActionCost), ActionCost));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Enter confirms, Escape takes back", new Vector2(40, 76), Color.LightGray);
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpellBarrier(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, SpellToCast, ActionCost);
        }
    }
}
