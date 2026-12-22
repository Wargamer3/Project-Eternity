using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Places the barrier a spell raises as its user Sustains it (BarrierPlacementCursor), as a wall of briars, then Sustains it. The keys are those of the panel that
    /// places a barrier as it is cast.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSustainBarrier : OverworldEncounterPanel
    {
        private readonly ActiveSpell SustainedSpell;
        private readonly SustainOrder Order;
        private readonly BarrierPlacementCursor PlacementCursor;

        public ActionPanelOverworldEncounterSustainBarrier(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            ActiveSpell SustainedSpell, SustainOrder Order)
            : base("OverworldEncounterSustainBarrier", Owner, MapManager, Panels, Encounter, Character)
        {
            this.SustainedSpell = SustainedSpell;
            this.Order = Order;
            PlacementCursor = new BarrierPlacementCursor(Encounter, Character, SustainedSpell.CastSpell.Name, SustainOrderRules.GetBarrierForm(SustainedSpell, Order.Choice),
                SustainOrderRules.GetPlacementRangeFeet(SustainedSpell));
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
                SustainAt(ChosenPlacement);
            }

            Owner.EndKeys();
        }

        private void SustainAt(BarrierPlacement Placement)
        {
            Order.Placement = Placement;
            if (!Encounter.SustainSpell(Character, SustainedSpell, Order))
            {
                return;
            }

            MapManager.sndConfirm.Play();
            RemoveFromPanelList(this);
            if (ListActionMenuChoice.HasMainPanel)
            {
                ListActionMenuChoice.Last().OnSelect();
            }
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
            return new ActionPanelOverworldEncounterSustainBarrier(Owner, MapManager, ListActionMenuChoice, Encounter, Character, SustainedSpell, Order);
        }
    }
}
