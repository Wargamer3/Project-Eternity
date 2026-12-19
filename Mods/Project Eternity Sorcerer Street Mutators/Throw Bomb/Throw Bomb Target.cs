using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelThrowBomb : ActionPanelViewMap
    {
        private readonly ThrowBombMutator BombMutator;
        private readonly int ActivePlayerIndex;
        private ThrownBomb FlyingBomb;

        public ActionPanelThrowBomb(SorcererStreetMap Map, ThrowBombMutator BombMutator, int ActivePlayerIndex)
            : base("Throw Bomb", Map, false)
        {
            this.BombMutator = BombMutator;
            this.ActivePlayerIndex = ActivePlayerIndex;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (FlyingBomb != null)
            {
                if (FlyingBomb.HasLanded)
                {
                    RestoreCamera();
                    RemoveFromPanelList(this);
                    AddToPanelListAndSelect(new ActionPanelSpellCardSelectionPhase(Map, ActivePlayerIndex));
                }
                return;
            }
            if (InputHelper.InputCancelPressed())
            {
                RestoreCamera();
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelMutatorCommands(Map, ActivePlayerIndex));
                return;
            }
            float Step = Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds) * Constants.Height / 2f;
            if (InputHelper.InputLeftHold())
            {
                CursorPosition.X -= Step;
            }
            if (InputHelper.InputRightHold())
            {
                CursorPosition.X += Step;
            }
            if (InputHelper.InputUpHold())
            {
                CursorPosition.Y -= Step;
            }
            if (InputHelper.InputDownHold())
            {
                CursorPosition.Y += Step;
            }
            CursorPosition.X = MathHelper.Clamp(CursorPosition.X, 0, Constants.Width);
            CursorPosition.Y = MathHelper.Clamp(CursorPosition.Y, 0, Constants.Height);
            base.DoUpdate(gameTime);
            if (InputHelper.InputConfirmPressed())
            {
                FlyingBomb = BombMutator.ThrowBomb(ActivePlayerIndex, ActiveTerrain);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (FlyingBomb != null)
            {
                return;
            }
            if (ActiveTerrain != null && Camera != null)
            {
                Vector3 StartPosition = Map.ListPlayer[ActivePlayerIndex].GamePiece.Position;
                Vector3 LandingPosition = ThrownBomb.GetLandingPosition(Map, ActiveTerrain);
                Viewport BoardViewport = new Viewport(0, 0, Constants.Width, Constants.Height);
                Vector2 PreviousPoint = Vector2.Zero;
                const int SegmentCount = 24;
                for (int S = 0; S <= SegmentCount; ++S)
                {
                    Vector3 Position = ThrownBomb.GetFlightPosition(StartPosition, LandingPosition, Map.TileSize.Y, S / Convert.ToSingle(SegmentCount));
                    Vector3 Projected = BoardViewport.Project(new Vector3(Position.X, Position.Z, Position.Y), Camera.Projection, Camera.View, Matrix.Identity);
                    Vector2 Point = new Vector2(Projected.X, Projected.Y);
                    if (S > 0)
                    {
                        GameScreen.DrawLine(g, PreviousPoint, Point, Color.Gold, 3);
                    }
                    if (S == SegmentCount && Vector2.DistanceSquared(Point, PreviousPoint) > 0)
                    {
                        Vector2 Direction = Vector2.Normalize(Point - PreviousPoint);
                        Vector2 Side = new Vector2(-Direction.Y, Direction.X);
                        GameScreen.DrawLine(g, Point, Point - Direction * 14 + Side * 7, Color.Gold, 3);
                        GameScreen.DrawLine(g, Point, Point - Direction * 14 - Side * 7, Color.Gold, 3);
                    }
                    PreviousPoint = Point;
                }
            }
            base.Draw(g);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelThrowBomb(Map, BombMutator, ActivePlayerIndex);
        }
    }
}
