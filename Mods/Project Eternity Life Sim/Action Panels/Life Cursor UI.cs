using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class ActionPanelLifeCursor
    {
        protected override void OnCancelPanel()
        {
            LifeSimMap Map = CurrentMap();
            if (Map != null)
            {
                Map.HideFloorsAbove = false;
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
            return new ActionPanelLifeCursor(Owner, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            bool Aiming = Owner.ActionHolder.HasSubPanels && Owner.ActionHolder.Last() is ActionPanelPracticeStride;
            bool Active = !Owner.ActionHolder.HasSubPanels || Aiming;
            if (Active)
            {
                EnsureCamera();
            }
            // The fight panels write their own lines where the Life hints go.
            bool Fighting = Owner.IsInActionFight() || (Owner.Session != null && (Owner.Session.Practice != null || Owner.Session.Fighting));
            bool InDungeon = (Owner.Session != null && Owner.Session.InDungeon == true);
            if (Active && !HasWorld && !InDungeon)
            {
                SeedWorld();
                SettleWorld();
            }

            MapInfo Here = CurrentInfo();
            LifeSimMap HereMap = CurrentMap();
            if (Active && HereMap != null && !InDungeon)
            {
                MapCursor.ShowTile(HereMap, Aim, MapCursor.TileOf(HereMap));
            }

            MapManager.DrawChunks(g, Owner.Camera, delegate (LifeSimMap Map)
            {
                if (Active)
                {
                    Map.HideFloorsAbove = true;
                    Map.ShownFloor = Floor;
                }

                Map.ShowCursor = !Owner.CursorInput.UsingMouse && Here != null && (object.ReferenceEquals(Map.Chunk, Here) || (Here.MapMapContainer != null
                    && object.ReferenceEquals(Here.MapMapContainer.ActiveMap, Map)));
            }, Owner.ZoneDraft, Owner.Session);

            if (Owner.Camera != null && AimedPerson != null && !PointerMiss && (Owner.Session == null || !Owner.Session.InDungeon))
            {
                g.End();
                PlacedBoxDraw.HighlightPerson(g.GraphicsDevice, AimedPerson, Owner.Camera.View, Owner.Camera.Projection, ChunkOrigin.Near(Here));
                g.Begin();
            }

            if (Owner.Camera != null && !PointerMiss && Marked.Count > 0 && (Owner.Session == null || !Owner.Session.InDungeon))
            {
                g.End();
                PlacedBoxDraw.Highlight(g.GraphicsDevice, Marked, Owner.Camera.View, Owner.Camera.Projection, ChunkOrigin.Near(Here));
                g.Begin();
            }

            if (Owner.Camera != null && !PointerMiss && Aimed != null && (Owner.Session == null || !Owner.Session.InDungeon))
            {
                g.End();
                PlacedBoxDraw.Ghost(g.GraphicsDevice, Aimed, Owner.Session != null && Owner.Session.LifeSelection != null, Owner.Camera.View, Owner.Camera.Projection, ChunkOrigin.Near(Here));
                g.Begin();
            }

            MapManager.BeginOverlay(g);
            string Who;
            if (Owner.Session != null && Owner.Session.LifeSelection != null)
            {
                Who = Owner.Session.LifeSelection.Name;
            }
            else
            {
                Who = "Nobody";
            }
            if (Owner.Session != null && Owner.Session.InDungeon && MapManager.Home != null)
            {
                int Depth = 0;
                MapManager.Home.RunFor(Owner.Session).FloorOf.TryGetValue(Owner.Session.PartyId, out Depth);
                TextHelper.DrawText(g, "Player " + Owner.SeatIndex + "   " + Who + "   Dungeon " + (Depth + 1), new Vector2(40, 20), Color.White);
                TextHelper.DrawText(g, "C / pad Y spells    F attacks    X / Enter / click / pad A orders target    V view    L log", new Vector2(40, 48), Color.LightGray);
                PlayerCharacter Character;

                PartyMember SelectedPartyMember = MapManager.Home.RunFor(Owner.Session).Party.Find(Owner.Session.PartyId);

                if (SelectedPartyMember != null)
                {
                    Character = SelectedPartyMember.Body;
                }
                else
                {
                    Character = null;
                }
                PlayerCharacter Character2 = Character;

                string RecoveryStatus2 = null;

                if (Character2 != null)
                {
                    DungeonCharacterMind DungeonMind2 = Character2.DungeonMind;
                    string RecoveryStatus3 = null;
                    if (DungeonMind2 != null)
                    {
                        RecoveryStatus3 = DungeonMind2.RecoveryStatus;
                    }
                
                    RecoveryStatus2 = RecoveryStatus3;
                }

                string RecoveryStatus4 = RecoveryStatus2;

                string RecoveryStatusOrDefault;

                if (RecoveryStatus4 != null)
                {
                    RecoveryStatusOrDefault = RecoveryStatus4;
                }
                else
                {
                    RecoveryStatusOrDefault = "";
                }

                TextHelper.DrawText(g, RecoveryStatusOrDefault, new Vector2(40, 72), Color.Gold);
                TextHelper.DrawText(g, DungeonView.HealthText(Character), new Vector2(40, 96), Color.White);
                TextHelper.DrawText(g, "Arrows / WASD / mouse aim    Right-drag camera    Hold Tab / D-pad Up needs", new Vector2(40, 120), Color.LightGray);
                TextHelper.DrawText(g, Owner.Session.PracticeNote, new Vector2(40, 144), Color.Gold);
                return;
            }

            string GridLabel;
            if (Grid)
            {
                GridLabel = "Grid On";
            }
            else
            {
                GridLabel = "Grid Off";
            }
            TextHelper.DrawText(g, "Player " + Owner.SeatIndex + "   " + Who + "   Floor " + (Floor + 1) + "   " + GridLabel, new Vector2(40, 20), Color.White);
            if (Fighting)
            {
                return;
            }

            TextHelper.DrawText(g, Hint, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, LandLine(), new Vector2(40, 76), Color.Gold);
            TextHelper.DrawText(g, "Arrows / mouse hover aim    G grid    Q/E floor    V view    L log    B buy land    Hold Tab / D-pad Up needs", new Vector2(40, 100), Color.LightGray);
            DrawOrders(g);
            DrawRequests(g);
        }

        void DrawRequests(CustomSpriteBatch g)
        {
            if (MapManager.Home == null || MapManager.Home.Requests.Count == 0)
            {
                return;
            }

            float Y = 360f;
            TextHelper.DrawText(g, "Requests", new Vector2(40, Y), Color.White);
            Y += 22f;
            for (int R = 0; R < MapManager.Home.Requests.Count; R++)
            {
                HouseholdRequest Note = MapManager.Home.Requests[R];
                if (Note == null || !Note.Open)
                {
                    continue;
                }

                TextHelper.DrawText(g, Note.Who + " wants " + Note.Item + ". " + Note.Why, new Vector2(40, Y), Color.Gold);
                Y += 22f;
            }
        }

        string LandLine()
        {
            if (!string.IsNullOrEmpty(LandNote))
            {
                return LandNote;
            }

            BuildingZone Zone = BuildingZones.At(CurrentInfo(), Aim.X, Aim.Y);
            if (Zone == null)
            {
                return "B buys the plot under the cursor";
            }

            int Funds;
            if (Owner.Session == null)
            {
                Funds = 0;
            }
            else
            {
                Funds = Owner.Session.Funds;
            }
            string Buyer;
            if (Owner.Session == null)
            {
                Buyer = null;
            }
            else
            {
                Buyer = Owner.Session.HouseholdId;
            }
            return PlotSale.Offer(Zone, Buyer, Funds);
        }

        void DrawOrders(CustomSpriteBatch g)
        {
            PlayerCharacter Who;
            if (Owner.Session == null)
            {
                Who = null;
            }
            else
            {
                Who = Owner.Session.LifeSelection;
            }
            if (Who == null)
            {
                return;
            }

            float Y = 132f;
            TextHelper.DrawText(g, "Orders", new Vector2(40, Y), Color.White);
            Y += 22f;
            if (Who.Orders.ListAIObjective.Count == 0)
            {
                TextHelper.DrawText(g, "none", new Vector2(40, Y), Color.Gray);
                return;
            }

            for (int A = 0; A < Who.Orders.ListAIObjective.Count; A++)
            {
                AIObjective Order = Who.Orders.ListAIObjective[Who.Orders.ListAIObjective.Count - 1 - A];
                bool Current = A == 0;
                string LineAdjustment;

                if (Current)
                {
                    LineAdjustment = "> ";
                }
                else
                {
                    LineAdjustment = "  ";
                }

                string Line = (LineAdjustment) + (A + 1) + "  " + Order.GoalName + "  " + StepNames(Order.ListRemainingStep);
                Color SelectedTextColor;

                if (Current)
                {
                    SelectedTextColor = Color.White;
                }
                else
                {
                    SelectedTextColor = Color.Gray;
                }

                TextHelper.DrawText(g, Line, new Vector2(40, Y), SelectedTextColor);
                Y += 22f;
            }

            if (Who.Orders.ListCurrentAIObjectiveStep == null)
            {
                return;
            }

            for (int A = 0; A < Who.Orders.ListCurrentAIObjectiveStep.Count; A++)
            {
                Who.Orders.ListCurrentAIObjectiveStep[A].DrawIcon(g, new Vector2(40 + A * 40, Y));
            }
        }

        static string StepNames(List<AutomatedAction> Steps)
        {
            if (Steps == null || Steps.Count == 0)
            {
                return "(empty)";
            }

            string Names = Steps[0].ActionName;
            for (int S = 1; S < Steps.Count; S++)
            {
                Names += ", " + Steps[S].ActionName;
            }

            return Names;
        }
    }
}
