using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>An effect played once on a land, such as ES_001 under a creature that departs
    /// and ES_002 under a creature that falls from the sky.</summary>
    public sealed class LandEffectHelper
    {
        public const string CardMovementAsset = "Animations/Sorcerer Street/Card Movement.pea";
        public const string CreatureRelocationLandingAsset = "Animations/Sorcerer Street/Creature Relocation Landing.pea";
        public const string CreatureRelocationAsset = "Animations/Sorcerer Street/Creature Relocation.pea";

        private const float EffectScale = 0.2f;

        private readonly SorcererStreetMap Map;
        private readonly List<LandEffect> ListLandEffect;

        public LandEffectHelper(SorcererStreetMap Map)
        {
            this.Map = Map;
            ListLandEffect = new List<LandEffect>();
        }

        public void StartEffect(TerrainSorcererStreet EffectTerritory, string AnimationAsset)
        {
            if (Map.Content == null)
            {
                return;
            }

            ListLandEffect.Add(new LandEffect(EffectTerritory, new WorldAnimation(Path.Combine(Map.Content.RootDirectory, AnimationAsset), Map.Content)));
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

        public void Update(GameTime Time)
        {
            for (int L = ListLandEffect.Count - 1; L >= 0; --L)
            {
                LandEffect ActiveLandEffect = ListLandEffect[L];
                ActiveLandEffect.ElapsedSeconds += Time.ElapsedGameTime.TotalSeconds;
                if (ActiveLandEffect.ElapsedSeconds >= ActiveLandEffect.Animation.Duration)
                {
                    ActiveLandEffect.Animation.Unload();
                    ListLandEffect.RemoveAt(L);
                }
            }
        }

        public void Draw(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            foreach (LandEffect ActiveLandEffect in ListLandEffect)
            {
                Vector3 TerrainPosition = ActiveLandEffect.Territory.WorldPosition;
                Matrix World = Matrix.CreateScale(EffectScale) * Matrix.CreateTranslation(TerrainPosition.X, TerrainPosition.Z, TerrainPosition.Y);
                ActiveLandEffect.Animation.AdvanceTo(ActiveLandEffect.ElapsedSeconds);
                ActiveLandEffect.Animation.Draw(Device, World, View, Projection);
            }
        }

        public void Unload()
        {
            foreach (LandEffect ActiveLandEffect in ListLandEffect)
            {
                ActiveLandEffect.Animation.Unload();
            }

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
