using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class RelocationLandChangeHelper
    {
        private const double DelayTime = 60d / 60d;
        private const double LengthTime = 81d / 60d;
        private const string AnimationAsset = "Animations/Sorcerer Street/Creature Relocation Land Change.pea";

        private readonly SorcererStreetMap Map;
        private readonly List<LandChange> ListLandChange;

        public RelocationLandChangeHelper(SorcererStreetMap Map)
        {
            this.Map = Map;
            ListLandChange = new List<LandChange>();
        }

        public void StartLandChange(TerrainSorcererStreet ChangedTerritory)
        {
            ListLandChange.Add(new LandChange(ChangedTerritory));
        }

        public bool HasLandChange(TerrainSorcererStreet ChangedTerritory)
        {
            foreach (LandChange ActiveLandChange in ListLandChange)
            {
                if (ActiveLandChange.Terrain == ChangedTerritory)
                {
                    return true;
                }
            }

            return false;
        }

        public void Update(GameTime gameTime)
        {
            for (int L = ListLandChange.Count - 1; L >= 0; --L)
            {
                LandChange ActiveLandChange = ListLandChange[L];
                double SecondsBeforeUpdate = ActiveLandChange.ElapsedSeconds;
                ActiveLandChange.ElapsedSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                if (SecondsBeforeUpdate < DelayTime && ActiveLandChange.ElapsedSeconds >= DelayTime)
                {
                    SorcererStreetAudio.PlayRelocationLandChange(Map);
                }

                if (ActiveLandChange.ElapsedSeconds >= DelayTime + LengthTime)
                {
                    if (ActiveLandChange.Animation != null)
                    {
                        ActiveLandChange.Animation.Unload();
                    }
                    ListLandChange.RemoveAt(L);
                }
            }
        }

        public void Draw(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            if (Map.Content == null)
            {
                return;
            }

            foreach (LandChange ActiveLandChange in ListLandChange)
            {
                if (ActiveLandChange.ElapsedSeconds < DelayTime)
                {
                    continue;
                }

                if (ActiveLandChange.Animation == null)
                {
                    ActiveLandChange.Animation = new WorldAnimation(Path.Combine(Map.Content.RootDirectory, AnimationAsset), Map.Content);
                }

                Vector3 TerrainCenter = Map.GetTerritoryCenter(ActiveLandChange.Terrain);
                Matrix World = Matrix.CreateScale(Map.GetNativeToBoardScale()) * Matrix.CreateTranslation(TerrainCenter.X, TerrainCenter.Z, TerrainCenter.Y);
                ActiveLandChange.Animation.AdvanceTo(ActiveLandChange.ElapsedSeconds - DelayTime);
                ActiveLandChange.Animation.Draw(Device, World, View, Projection);
            }
        }

        public void Unload()
        {
            foreach (LandChange ActiveLandChange in ListLandChange)
            {
                if (ActiveLandChange.Animation != null)
                {
                    ActiveLandChange.Animation.Unload();
                }
            }

            ListLandChange.Clear();
        }

        private sealed class LandChange
        {
            public readonly TerrainSorcererStreet Terrain;
            public WorldAnimation Animation;
            public double ElapsedSeconds;

            public LandChange(TerrainSorcererStreet Terrain)
            {
                this.Terrain = Terrain;
            }
        }
    }
}
