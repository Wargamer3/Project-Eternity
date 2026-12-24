using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The world around a player, for a scene that plays in it. It holds the characters the scene asks for and draws itself through the scene's camera.
    /// </summary>
    public sealed class LifeSimSceneWorld : ICinematicWorld
    {
        private readonly PlayerOverseer Owner;
        private readonly NavMapGameManager MapManager;
        private readonly SceneAnchor Anchor;
        private readonly SceneCast Cast;
        private readonly Dictionary<CinematicWorldCharacter, SceneHold> DicHoldByCharacter;
        private float SecondsSinceShown;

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

        public LifeSimSceneWorld(PlayerOverseer Owner, NavMapGameManager MapManager, SceneAnchor Anchor, SceneCast Cast)
        {
            this.Owner = Owner;
            this.MapManager = MapManager;
            this.Anchor = Anchor;
            this.Cast = Cast;
            DicHoldByCharacter = new Dictionary<CinematicWorldCharacter, SceneHold>();
        }

        public CinematicWorldCharacter GetCharacter(string CharacterName)
        {
            PlayerCharacter HeldCharacter = Cast.GetCharacter(CharacterName);
            SceneHold Hold = new SceneHold(HeldCharacter);
            Quaternion Rotation = Quaternion.CreateFromRotationMatrix(HeldCharacter.RotationMatrix);
            Vector3 Scale = new Vector3(HeldCharacter.Animation.BodyScale);
            CinematicWorldCharacter LentCharacter = new CinematicWorldCharacter(CharacterName, Hold.Body, Anchor.GetScenePosition(HeldCharacter), Rotation, Scale);
            LentCharacter.SpeakerName = HeldCharacter.Name;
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

            g.Begin();
            // Without a viewer, the world shows everyone it holds, even the body whose eyes the player usually looks through.
            MapManager.DrawChunks(g, ShownCamera, ShowEveryFloor, null, null);
            g.End();
            SceneShade.PresentDepth(g.GraphicsDevice);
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
                Hold.MouthShape = LentCharacter.MouthShape;
                Hold.Expression = LentCharacter.Expression;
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
