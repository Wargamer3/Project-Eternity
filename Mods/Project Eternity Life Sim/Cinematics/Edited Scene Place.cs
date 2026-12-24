using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Where the game shows a scene the Scene Workbench edits: where the world's logic plays it, or else in the building around the player.
    /// </summary>
    public sealed class EditedScenePlace
    {
        public readonly string Name;
        // Null outside of a building.
        public readonly BuildingZone Lot;
        // What the scene counts its positions from.
        public readonly SceneAnchor Anchor;

        public EditedScenePlace(string Name, BuildingZone Lot, SceneAnchor Anchor)
        {
            this.Name = Name;
            this.Lot = Lot;
            this.Anchor = Anchor;
        }

        // ScenePath: from the content folder. Null with a refusal when the scene has no place near enough.
        public static EditedScenePlace Find(NavMapGameManager Manager, string ScenePath, out string Refusal)
        {
            BuildingZone LotAround = RemoteBuildingCommands.GetLotAround(Manager, out Refusal);
            string SceneName = SceneCatalog.GetSceneName(ScenePath);
            WorldLogic Logic = WorldStream.Slot.Logic;
            string FarPlaceName = string.Empty;
            EditedScenePlace NearestPlace = null;
            foreach (WorldArea SceneArea in LogicSceneSearch.GetAreas(Logic, SceneName, WorldLogic.SceneOrigins.Building))
            {
                Vector2 AreaCenter = SceneArea.GetCenter();
                BuildingZone SceneLot = WorldStream.Lots.At(AreaCenter.X, AreaCenter.Y);
                if (SceneLot == null)
                {
                    continue;
                }

                if (!RemoteBuildingCommands.IsLoaded(SceneLot))
                {
                    FarPlaceName = SceneLot.Name;
                }
                else if (NearestPlace == null || SceneLot == LotAround)
                {
                    NearestPlace = new EditedScenePlace(SceneLot.Name, SceneLot, SceneAnchor.FromLot(SceneLot));
                }
            }

            foreach (WorldArea SceneArea in LogicSceneSearch.GetAreas(Logic, SceneName, WorldLogic.SceneOrigins.Area))
            {
                Vector2 AreaCenter = SceneArea.GetCenter();
                MapInfo AreaChunk = ChunkCross.At(AreaCenter.X, AreaCenter.Y);
                if (AreaChunk == null || !AreaChunk.BodyReady)
                {
                    FarPlaceName = SceneArea.Name;
                }
                else if (NearestPlace == null)
                {
                    NearestPlace = new EditedScenePlace(SceneArea.Name, WorldStream.Lots.At(AreaCenter.X, AreaCenter.Y), SceneAnchor.FromArea(SceneArea));
                }
            }

            if (NearestPlace != null)
            {
                Refusal = string.Empty;
                return NearestPlace;
            }

            if (FarPlaceName.Length > 0)
            {
                Refusal = "The world plays this scene in " + FarPlaceName + ", too far from here: go closer.";
                return null;
            }

            if (LotAround == null)
            {
                Refusal = "Nothing in the world plays this scene yet: go into the building it is for.";
                return null;
            }

            return new EditedScenePlace(LotAround.Name, LotAround, SceneAnchor.FromLot(LotAround));
        }
    }
}
