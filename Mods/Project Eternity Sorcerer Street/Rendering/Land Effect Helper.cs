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
            if (Map.Content == null)
            {
                return;
            }

            ListLandEffect.Add(new LandEffect(EffectTerritory, Map.WorldAnimations.StartAnimation(Path.Combine(Map.Content.RootDirectory, AnimationAsset))));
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
                Matrix World = Map.GetWorldAnimationTransform(new Vector3(TerrainCenter.X, TerrainCenter.Z, TerrainCenter.Y), 1);
                ActiveLandEffect.Animation.AdvanceTo(ActiveLandEffect.ElapsedSeconds);
                ActiveLandEffect.Animation.Draw(Device, World, View, Projection);
            }
        }

        public void Unload()
        {
            ListLandEffect.Clear();
        }

        private sealed class LandEffect
        {
            public readonly TerrainSorcererStreet Territory;
            public readonly WorldAnimation Animation;
            public double ElapsedSeconds;

            public LandEffect(TerrainSorcererStreet Territory, WorldAnimation Animation)
            {
                this.Territory = Territory;
                this.Animation = Animation;
            }
        }
    }
}
