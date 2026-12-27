using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The world around a player, for a scene that plays in it. It holds the characters the scene asks for and draws itself through the scene's camera.
    /// </summary>
    public sealed class LifeSimSceneWorld : ICinematicWorld, ICinematicWorldLight
    {
        private readonly PlayerOverseer Owner;
        private readonly NavMapGameManager MapManager;
        private readonly SceneAnchor Anchor;
        private readonly SceneCast Cast;
        private readonly Dictionary<CinematicWorldCharacter, SceneHold> DicHoldByCharacter;
        private float SecondsSinceShown;
        // The light of the scenery and the sky on the next picture; disabled while the world keeps its own.
        private SceneLighting Lighting;

        public Matrix View
        {
            get
            {
                return Anchor.GetRenderWorld() * Owner.Camera.View;
            }
        }

        public Matrix Projection
        {
            get
            {
                return Owner.Camera.Projection;
            }
        }

        public float NearPlane
        {
            get
            {
                return Camera3D.DefaultNearPlane;
            }
        }

        public float FarPlane
        {
            get
            {
                return Camera3D.DefaultFarPlane;
            }
        }

        // As the sky counts it: the sun lights in full a little after it rises.
        public float DayShare
        {
            get
            {
                return MathHelper.Clamp(CelestialBodies.GetSunDirection(MapManager.Clock.Hour).Y * 1.6f + 0.05f, 0f, 1f);
            }
        }

        public LifeSimSceneWorld(PlayerOverseer Owner, NavMapGameManager MapManager, SceneAnchor Anchor, SceneCast Cast)
        {
            this.Owner = Owner;
            this.MapManager = MapManager;
            this.Anchor = Anchor;
            this.Cast = Cast;
            DicHoldByCharacter = new Dictionary<CinematicWorldCharacter, SceneHold>();
            Lighting = SceneLighting.Unlit;
        }

        public CinematicWorldCharacter GetCharacter(string CharacterName)
        {
            PlayerCharacter HeldCharacter = Cast.GetCharacter(CharacterName);
            SceneHold Hold = new SceneHold(HeldCharacter);
            Quaternion Rotation = Quaternion.CreateFromRotationMatrix(HeldCharacter.RotationMatrix);
            Vector3 Scale = new Vector3(HeldCharacter.Animation.BodyScale);
            CinematicWorldCharacter LentCharacter = new CinematicWorldCharacter(CharacterName, Hold.Body, Anchor.GetScenePosition(HeldCharacter), Rotation, Scale);
            LentCharacter.SpeakerName = HeldCharacter.Name;
            Hold.Face = LentCharacter.Face;
            DicHoldByCharacter.Add(LentCharacter, Hold);
            return LentCharacter;
        }

        // Everyone the scene holds.
        public List<CinematicWorldCharacter> GetLentCharacters()
        {
            return new List<CinematicWorldCharacter>(DicHoldByCharacter.Keys);
        }

        public void Update(GameTime gameTime)
        {
            SecondsSinceShown += Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds);
        }

        public void Draw(CustomSpriteBatch g, Matrix View, Matrix Projection, List<CinematicWorldCharacter> ListLentCharacter)
        {
            PlaceCharacters(ListLentCharacter);
            foreach (SceneHold Hold in DicHoldByCharacter.Values)
            {
                Hold.Show(SecondsSinceShown);
            }

            SecondsSinceShown = 0f;
            Camera3D ShownCamera = Owner.Camera;
            if (View != this.View || Projection != this.Projection)
            {
                ShownCamera = new SceneViewCamera(g.GraphicsDevice, Matrix.Invert(Anchor.GetRenderWorld()) * View, Projection);
            }

            SceneWorldLight.Show(Lighting, Anchor.GetRenderWorld());
            g.Begin();
            // Without a viewer, the world shows everyone it holds, even the body whose eyes the player usually looks through.
            MapManager.DrawChunks(g, ShownCamera, ShowEveryFloor, null, null);
            g.End();
            SceneWorldLight.Hide();
            // The game reads the sky between two pictures: it has the one of the hour again.
            SkyDraw.Light(MapManager.Clock, MapManager, Matrix.Invert(ShownCamera.View).Translation);
            SceneShade.PresentDepth(g.GraphicsDevice);
        }

        // What the scenery and the sky are lit with on the next picture.
        public void SetLighting(SceneLighting Lighting)
        {
            this.Lighting = Lighting;
        }

        private void ShowEveryFloor(LifeSimMap Map)
        {
            Map.HideFloorsAbove = false;
        }

        private void PlaceCharacters(List<CinematicWorldCharacter> ListLentCharacter)
        {
            foreach (CinematicWorldCharacter LentCharacter in ListLentCharacter)
            {
                SceneHold Hold = DicHoldByCharacter[LentCharacter];
                Anchor.PlaceCharacter(Hold, LentCharacter.Position, LentCharacter.Rotation, LentCharacter.Scale.X);
                Hold.Opacity = LentCharacter.Opacity;
                Hold.SceneWorld = LentCharacter.GetWorldMatrix();
                Hold.Lighting = LentCharacter.Lighting;
                Hold.RenderWorld = Anchor.GetRenderWorld();
            }
        }

        // Gives the characters back to their own lives where the scene left them.
        public void TakeBack(List<CinematicWorldCharacter> ListLentCharacter)
        {
            PlaceCharacters(ListLentCharacter);
            EndHolds();
        }

        // Gives the characters back to their own lives where the scene took them, as if it had never shown.
        public void PutBack()
        {
            foreach (SceneHold Hold in DicHoldByCharacter.Values)
            {
                Hold.PlaceBack();
            }

            EndHolds();
        }

        private void EndHolds()
        {
            foreach (SceneHold Hold in DicHoldByCharacter.Values)
            {
                Hold.End();
            }

            DicHoldByCharacter.Clear();
        }
    }
}
