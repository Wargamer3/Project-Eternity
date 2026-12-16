using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelShrineEventAnimation : ActionPanelSorcererStreet, IDisposable
    {
        private readonly int ActivePlayerIndex;
        private readonly ShrineEventMenu EventMenu;
        private readonly string AnimationPath;
        private readonly ActionPanelSpellLanding Landing;
        private readonly Vector3 Position;
        private WorldAnimation Animation;
        private double Seconds;

        /// <summary>Plays the oracle animation, then applies the event of the event menu.</summary>
        public ActionPanelShrineEventAnimation(SorcererStreetMap Map, int ActivePlayerIndex, ShrineEventMenu EventMenu, string AnimationPath)
            : base("Shrine Event", Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.EventMenu = EventMenu;
            this.AnimationPath = AnimationPath;
            Position = Map.ListPlayer[ActivePlayerIndex].GamePiece.Position;
        }

        /// <summary>Plays a travel animation, then lands the player.</summary>
        public ActionPanelShrineEventAnimation(SorcererStreetMap Map, int ActivePlayerIndex, string AnimationPath, ActionPanelSpellLanding Landing)
            : base("Shrine Event", Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.AnimationPath = AnimationPath;
            this.Landing = Landing;
            Position = Map.ListPlayer[ActivePlayerIndex].GamePiece.Position;
        }

        public override void OnSelect()
        {
            string AnimationFilePath = Path.Combine(Map.Content.RootDirectory, "Animations", AnimationPath + ".pea");
            Animation = new WorldAnimation(ContentPaths.GetReadPath(AnimationFilePath), Map.Content);
            Map.ActiveShrineEventAnimation = this;
            Animation.AdvanceTo(0);
        }

        public override void DoUpdate(GameTime GameTime)
        {
            Seconds += GameTime.ElapsedGameTime.TotalSeconds;
            if (Seconds < Animation.Duration)
            {
                Animation.AdvanceTo(Seconds);
            }
            else if (!Animation.IsOneShotSoundPlaying())
            {
                RemoveFromPanelList(this);
                Dispose();
                if (Landing == null)
                {
                    EventMenu.ApplyEvent();
                }
                else
                {
                    AddToPanelListAndSelect(Landing);
                }
            }
        }

        public void DrawEffect(GraphicsDevice Graphics, Matrix View, Matrix Projection)
        {
            if (Seconds >= Animation.Duration)
            {
                return;
            }

            Vector3 WorldPosition = new Vector3(Position.X, Position.Z, Position.Y);
            Matrix World = Matrix.CreateScale(0.2f) * Matrix.CreateTranslation(WorldPosition);
            Animation.Draw(Graphics, World, View, Projection);
        }

        public void Dispose()
        {
            Animation.StopActiveSounds();
            Animation.Unload();
            Map.ActiveShrineEventAnimation = null;
        }

        public override void Draw(CustomSpriteBatch g)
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
            if (Landing == null)
            {
                return new ActionPanelShrineEventAnimation(Map, ActivePlayerIndex, EventMenu, AnimationPath);
            }

            return new ActionPanelShrineEventAnimation(Map, ActivePlayerIndex, AnimationPath, Landing);
        }
    }
}
