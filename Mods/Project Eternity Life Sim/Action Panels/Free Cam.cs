using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelFreeCam : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "FreeCam";

        private readonly List<MapInfo> ListVisisbleMap;
        private readonly LifeSimFreeCamera Camera;

        private PlayerCharacter HoverCharacter;

        public ActionPanelFreeCam(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            Camera = new LifeSimFreeCamera(GameScreen.GraphicsDevice, Owner);
            ListVisisbleMap = new List<MapInfo>();
        }

        public override void OnSelect()
        {
            ListVisisbleMap.Add(MapManager.RootMapContainer);
            Owner.Camera = Camera;
            Camera.AimAtCursor();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            LifeSimMap Grid = Owner.Cursor.ActiveMap;
            PlayerCharacter FoundCharacter;
            if (Grid == null)
            {
                FoundCharacter = null;
            }
            else
            {
                FoundCharacter = Grid.MoveCursorAndGetCharacterUnderMouse();
            }

            if (FoundCharacter != null)
            {
                HoverCharacter = FoundCharacter;
            }
            
            if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.O))
            {
                MapManager.PushScreen(new LifeSimOptionMenu());
            }
            else if (Owner.KeyPressed(Microsoft.Xna.Framework.Input.Keys.F1) || Owner.EditorPressed())
            {
                Owner.Session.ApplyKey(Microsoft.Xna.Framework.Input.Keys.F1);
                if (Owner.Session.AdminOpen)
                {
                    AddToPanelListAndSelect(ActionPanelAdminMenu.Open(Owner, MapManager, ListActionMenuChoice));
                }
            }
            else if (Owner.BuildPressed())
            {
                Owner.Session.ApplyKey(Microsoft.Xna.Framework.Input.Keys.Escape);
                if (Owner.Session.BuildOpen)
                {
                    AddToPanelListAndSelect(new ActionPanelBuildMenu(Owner, MapManager, ListActionMenuChoice));
                }
            }

            Camera.Update(gameTime);
            Owner.EndKeys();
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelFreeCam(Owner, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            WorldCursor Cursor = Owner.Cursor;
            MapInfo Here;
            if (Cursor != null && Cursor.CurrentMapInfo != null)
            {
                Here = Cursor.CurrentMapInfo;
            }
            else
            {
                Here = null;
            }
            MapManager.DrawChunks(g, Owner.Camera, delegate (LifeSimMap Map)
            {
                bool Owns = Here != null && (object.ReferenceEquals(Map.Chunk, Here) || (Here.MapMapContainer != null && object.ReferenceEquals(Here.MapMapContainer.ActiveMap, Map)));
                Map.ShowCursor = Owns && !Map.BuildPlacing;
                if (Owns && !Map.BuildPlacing)
                {
                    Map.HideFloorsAbove = false;
                    Map.CursorPosition = new Vector3(Cursor.LocalPosition.X, Cursor.LocalPosition.Z, Cursor.LocalPosition.Y);
                    Map.CursorPositionVisible = Map.CursorPosition;
                }
            }, null, Owner.Session);
        }
    }
}
