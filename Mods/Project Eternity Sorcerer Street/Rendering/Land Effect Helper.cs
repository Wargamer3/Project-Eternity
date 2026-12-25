using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class LandEffectHelper
    {
        public const string CardMovementAsset = "Animations/Sorcerer Street/Card Movement.pea";
        public const string CreatureRelocationLandingAsset = "Animations/Sorcerer Street/Creature Relocation Landing.pea";
        public const string CreatureRelocationAsset = "Animations/Sorcerer Street/Creature Relocation.pea";
        public const string CastleLapAsset = "Animations/Sorcerer Street/Castle Lap.pea";

        private readonly SorcererStreetMap Map;
        private readonly List<LandEffect> ListLandEffect;

        public LandEffectHelper(SorcererStreetMap Map)
        {
            this.Map = Map;
            ListLandEffect = new List<LandEffect>();
        }

        public void Preload()
        {
            if (Map.Content == null)
            {
                return;
            }

            Map.WorldAnimations.Preload(new List<string>
            {
                Path.Combine(Map.Content.RootDirectory, CardMovementAsset),
                Path.Combine(Map.Content.RootDirectory, CreatureRelocationLandingAsset),
                Path.Combine(Map.Content.RootDirectory, CreatureRelocationAsset),
                Path.Combine(Map.Content.RootDirectory, CastleLapAsset)
            });
        }

        public void StartEffect(TerrainSorcererStreet EffectTerritory, string AnimationAsset)
        {
            StartEffect(EffectTerritory, AnimationAsset, 0);
        }

        /// <summary>
        /// The pictures of an effect stand upright in the middle of its square, so the squares and the board sides in front of it cut them.
        /// SquaresTowardCamera brings the effect in front of them without moving it on the screen.
        /// </summary>
        public void StartEffect(TerrainSorcererStreet EffectTerritory, string AnimationAsset, float SquaresTowardCamera)
        {
            if (Map.Content == null)
            {
                return;
            }

            WorldAnimation EffectAnimation = Map.WorldAnimations.StartAnimation(Path.Combine(Map.Content.RootDirectory, AnimationAsset));
            ListLandEffect.Add(new LandEffect(EffectTerritory, EffectAnimation, SquaresTowardCamera));
        }

        public bool HasEffect(TerrainSorcererStreet EffectTerritory)
        {
            foreach (LandEffect ActiveLandEffect in ListLandEffect)
            {
                if (ActiveLandEffect.Territory == EffectTerritory)
                {
                    return true;
                }
            }

            return false;
        }

        public void Update(GameTime gameTime)
        {
            for (int L = ListLandEffect.Count - 1; L >= 0; --L)
            {
                LandEffect ActiveLandEffect = ListLandEffect[L];
                ActiveLandEffect.ElapsedSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                if (ActiveLandEffect.ElapsedSeconds >= ActiveLandEffect.Animation.Duration)
                {
                    Map.WorldAnimations.StopAnimation(ActiveLandEffect.Animation);
                    ListLandEffect.RemoveAt(L);
                }
            }
        }

        public void Draw(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            foreach (LandEffect ActiveLandEffect in ListLandEffect)
            {
                Vector3 TerrainCenter = Map.GetTerritoryCenter(ActiveLandEffect.Territory);
                Vector3 EffectPosition = new Vector3(TerrainCenter.X, TerrainCenter.Z, TerrainCenter.Y);
                Matrix World = Map.GetWorldAnimationTransform(EffectPosition, 1);
                Matrix EffectProjection = GetProjectionTowardCamera(Vector3.Transform(EffectPosition, View), Projection, ActiveLandEffect.SquaresTowardCamera * Map.TileSize.X);
                ActiveLandEffect.Animation.AdvanceTo(ActiveLandEffect.ElapsedSeconds);
                ActiveLandEffect.Animation.Draw(Device, World, View, EffectProjection);
            }
        }

        private static Matrix GetProjectionTowardCamera(Vector3 ViewPosition, Matrix Projection, float Distance)
        {
            float CloserDepth = GetDepth(ViewPosition + new Vector3(0, 0, Distance), Projection);
            return Projection * Matrix.CreateTranslation(0, 0, CloserDepth - GetDepth(ViewPosition, Projection));
        }

        private static float GetDepth(Vector3 ViewPosition, Matrix Projection)
        {
            Vector4 ProjectedPosition = Vector4.Transform(ViewPosition, Projection);
            return ProjectedPosition.Z / ProjectedPosition.W;
        }

        public void Unload()
        {
            ListLandEffect.Clear();
        }

        private sealed class LandEffect
        {
            public readonly TerrainSorcererStreet Territory;
            public readonly WorldAnimation Animation;
            public readonly float SquaresTowardCamera;
            public double ElapsedSeconds;

            public LandEffect(TerrainSorcererStreet Territory, WorldAnimation Animation, float SquaresTowardCamera)
            {
                this.Territory = Territory;
                this.Animation = Animation;
                this.SquaresTowardCamera = SquaresTowardCamera;
            }
        }
    }
}
