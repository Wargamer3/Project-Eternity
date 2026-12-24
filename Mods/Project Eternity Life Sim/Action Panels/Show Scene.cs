using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Holds a scene on one frame, in the world, for a picture the Remote Control asked. It closes by itself and puts everyone back where they were.
    /// </summary>
    public class ActionPanelShowScene : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ShowScene";
        // Hair, clothes and shadows take a moment to follow a body the scene has just moved.
        private const double SettleSeconds = 0.5d;
        // The furniture of a building is read while the building is in view. A picture that looks elsewhere doesn't wait for it forever.
        private const double LongestFurnitureSeconds = 10d;

        private readonly SceneOpening Opening;
        private readonly RemoteScenePicture Picture;
        // The building the scene plays in, or null outside of one.
        private readonly BuildingZone Lot;
        // Null until the animations of the scene are read.
        private CinematicPlayback Playback;
        private double ShownSeconds;
        private bool IsTaking;

        public ActionPanelShowScene(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, SceneOpening Opening, RemoteScenePicture Picture, BuildingZone Lot)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, false)
        {
            this.Opening = Opening;
            this.Picture = Picture;
            this.Lot = Lot;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Playback == null)
            {
                ShowWhenReady(gameTime);
                return;
            }

            Opening.SceneWorld.Update(gameTime);
            ShownSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            if (!IsTaking && ShownSeconds >= SettleSeconds && (IsFurnished() || ShownSeconds >= LongestFurnitureSeconds))
            {
                IsTaking = true;
                Picture.Take();
            }
            else if (IsTaking && Picture.IsTaken())
            {
                Close();
            }
        }

        private bool IsFurnished()
        {
            if (Lot == null || Lot.Structure == null)
            {
                return true;
            }

            return Lot.Structure.PiecesLoaded && PlacedBoxDraw.ExteriorModelsReady(GameScreen.GraphicsDevice, Lot.Structure)
                && PlacedBoxDraw.GetPendingFurnishing(LifeSimRenderResources.Get(GameScreen.GraphicsDevice), Lot.Structure) == null;
        }

        private void ShowWhenReady(GameTime gameTime)
        {
            string Refusal;
            bool IsReady = Opening.IsReady(gameTime, out Refusal);
            if (Refusal.Length > 0)
            {
                RemoveFromPanelList(this);
                Picture.Refuse(Refusal);
            }
            else if (IsReady)
            {
                Playback = Opening.CreatePlayback();
                if (!Picture.Show(Playback))
                {
                    Close();
                    Picture.Refuse("The scene never reaches that frame.");
                }
            }
        }

        private void Close()
        {
            Playback.ReturnCharactersToWorld();
            Opening.SceneWorld.PutBack();
            Playback.Dispose();
            RemoveFromPanelList(this);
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
            return new ActionPanelShowScene(Owner, MapManager, ListActionMenuChoice, Opening, Picture, Lot);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Playback == null)
            {
                MapManager.DrawChunks(g, Owner.Camera, null, null, Owner.Session);
            }
            else
            {
                Playback.Draw(g, new Rectangle(0, 0, Owner.Pane.Width, Owner.Pane.Height));
            }
        }
    }
}
