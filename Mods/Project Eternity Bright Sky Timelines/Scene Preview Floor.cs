using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The dungeon floor a scene of a dungeon's script plays on, for its preview: its boss's floor or, for a scene the floor's start runs, that floor's own map.
    /// </summary>
    public class ScenePreviewFloor
    {
        private const string DivineBeastCaveScenes = "gedit/s98";
        private const string WiseOwlForestScenes = "gedit/s96";
        private const string ShipwreckScenes = "gedit/s95";
        private const string SunMoonTempleScenes = "gedit/s93";
        private const string MoonSeaScenes = "gedit/s90";
        private const string GalleryOfTimeScenes = "gedit/s88";

        private readonly Dictionary<string, Animated3DModel> DicModelByPath;
        private readonly DungeonMapTextures MapTextures;
        private readonly ContentManager Content;
        private readonly string CharacterFolder;

        /// <summary>
        /// The floor's lights, fog and wind.
        /// </summary>
        public readonly DungeonPartSet PartSet;

        /// <summary>
        /// Null until it is drawn: a scene that shows the map itself only takes its lights.
        /// </summary>
        private DungeonFloor Floor;

        /// <summary>
        /// The floor the characters of CharacterFolder play on (see HasFloor).
        /// </summary>
        public ScenePreviewFloor(ContentManager Content, string CharacterFolder)
        {
            this.Content = Content;
            this.CharacterFolder = CharacterFolder;
            Floor = null;
            DicModelByPath = new Dictionary<string, Animated3DModel>();
            MapTextures = new DungeonMapTextures();
            DungeonFloorSetup Setup = CreateSetup(CharacterFolder);
            string PartConfigPath = Setup.BossFloor.PartConfigPath;
            if (IsStartScene())
            {
                PartConfigPath = GetSceneFloor(Setup).PartConfigPath;
            }

            PartSet = new DungeonPartSet(BrightSkyContent.DataPath + PartConfigPath);
        }

        /// <summary>
        /// Whether the characters of that folder of the game's data play on a dungeon's floor.
        /// </summary>
        public static bool HasFloor(string CharacterFolder)
        {
            return CreateSetup(CharacterFolder) != null;
        }

        public void Draw(GraphicsDevice Device, DungeonLighting Lighting, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection)
        {
            if (Floor == null)
            {
                Load(Device);
            }

            GameTime StillTime = new GameTime();
            Vector3 Eye = Matrix.Invert(View).Translation;
            Floor.SetLighting(Lighting, null);
            Floor.DrawBackground(Device, StillTime, ModelEffect, View, Projection, Eye);
            Floor.Draw(Device, StillTime, ModelEffect, View, Projection, Eye);
        }

        public void Dispose()
        {
            MapTextures.Clear();
            foreach (Animated3DModel FloorModel in DicModelByPath.Values)
            {
                if (FloorModel != null)
                {
                    FloorModel.Dispose();
                }
            }

            DicModelByPath.Clear();
        }

        private void Load(GraphicsDevice Device)
        {
            DungeonFloorSetup Setup = CreateSetup(CharacterFolder);
            if (IsStartScene())
            {
                DungeonInterludeFloor StartFloor = GetSceneFloor(Setup);
                Floor = new DungeonFloor(Device, Content, StartFloor.PartPackPath, StartFloor.PartConfigPath, StartFloor.StartMarkerName, StartFloor.ListSwitchObjectName,
                    DicModelByPath, MapTextures);
                foreach (KeyValuePair<string, Vector3> ActiveOffset in StartFloor.DicStartOffsetByObject)
                {
                    Floor.SetObjectOffset(ActiveOffset.Key, ActiveOffset.Value);
                }

                return;
            }

            // The scenes of a boss's floor play once it is beaten.
            DungeonBossFloor BossFloor = Setup.BossFloor;
            Floor = new DungeonFloor(Device, Content, BossFloor.PartPackPath, BossFloor.PartConfigPath, BossFloor.StartMarkerName, BossFloor.GetSwitchObjectNames(),
                DicModelByPath, MapTextures);
            HideObjects(BossFloor.ListHiddenObjectName);
            HideObjects(BossFloor.ListDefeatHiddenObjectName);
        }

        /// <summary>
        /// Whether the scene is one the start of a floor runs, on that floor.
        /// </summary>
        private bool IsStartScene()
        {
            return CharacterFolder == ShipwreckScenes || CharacterFolder == SunMoonTempleScenes;
        }

        /// <summary>
        /// The dungeon whose script plays the characters of that folder, null for none.
        /// </summary>
        private static DungeonFloorSetup CreateSetup(string CharacterFolder)
        {
            switch (CharacterFolder)
            {
                case DivineBeastCaveScenes:
                    return DungeonFloorSetup.CreateDivineBeastCave();

                case WiseOwlForestScenes:
                    return DungeonFloorSetup.CreateWiseOwlForest();

                case ShipwreckScenes:
                    return DungeonFloorSetup.CreateShipwreck();

                case SunMoonTempleScenes:
                    return DungeonFloorSetup.CreateSunMoonTemple();

                case MoonSeaScenes:
                    return DungeonFloorSetup.CreateMoonSea();

                case GalleryOfTimeScenes:
                    return DungeonFloorSetup.CreateGalleryOfTime();
            }

            return null;
        }

        /// <summary>
        /// The map whose start runs a scene.
        /// </summary>
        private static DungeonInterludeFloor GetSceneFloor(DungeonFloorSetup Setup)
        {
            foreach (DungeonInterludeFloor ActiveFloor in Setup.ListInterludeMap)
            {
                if (ActiveFloor.StartProgram != DungeonInterludeFloor.NoProgram)
                {
                    return ActiveFloor;
                }
            }

            return Setup.ListInterludeMap[0];
        }

        private void HideObjects(List<string> ListObjectName)
        {
            foreach (string ObjectName in ListObjectName)
            {
                Floor.SetObjectShown(ObjectName, false);
            }
        }
    }
}
