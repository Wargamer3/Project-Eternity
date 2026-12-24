using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a map's parts show at the hour of the preview: the objects of their timers (lit windows, cloths over the stalls at night) and a town's windows,
    /// as DungeonFloor.ApplyObjectTimers shows and hides them. A file made for the preview joins the parts, each a root whose name ends with the part's
    /// place in the map's scene.scn.
    /// </summary>
    public static class ScenePreviewMapHour
    {
        private const string ModelsFolder = "/Bright Sky/Models/";
        private const string PreviewFolder = "/scene/";
        private const string PartOffsetSeparator = "@";

        /// <summary>
        /// Whether the file shows a map or a part of it, and not one of the characters made for the preview next to it.
        /// </summary>
        public static bool IsMapPart(string ModelPath, ModelRoot Root)
        {
            if (!ModelPath.Contains(ModelsFolder) || !ModelPath.EndsWith(PreviewFolder + Path.GetFileName(ModelPath), StringComparison.Ordinal))
            {
                return false;
            }

            foreach (Node PartNode in Root.DefaultScene.VisualChildren)
            {
                if (GetPartOffset(PartNode.Name) != long.MaxValue)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Takes the meshes off the objects that do not show at the preview's hour.
        /// </summary>
        public static void HideObjects(string ModelPath, ModelRoot Root)
        {
            int FolderStart = ModelPath.IndexOf(ModelsFolder, StringComparison.Ordinal) + ModelsFolder.Length;
            int FolderEnd = ModelPath.LastIndexOf(PreviewFolder, StringComparison.Ordinal);
            DungeonSceneMap Map = ScenePreviewMap.CreateMap(ModelPath.Substring(FolderStart, FolderEnd - FolderStart));
            float Clock = DungeonPartSet.ConvertTime(ScenePreviewMap.ShownHour);
            List<DungeonSceneFunction> ListFunction = DungeonSceneFunction.ReadAll(BrightSkyContent.DataPath + Map.ScenePackPath);
            bool IsGeorama = File.Exists(BrightSkyContent.DataPath + Map.LayoutPath);
            foreach (Node PartNode in Root.DefaultScene.VisualChildren)
            {
                long PartOffset = GetPartOffset(PartNode.Name);
                HashSet<string> SetHiddenName = new HashSet<string>();
                if (IsGeorama)
                {
                    SetHiddenName.Add(DungeonFloor.GetHiddenWindowName(Clock));
                }

                foreach (DungeonSceneFunction ActiveFunction in ListFunction)
                {
                    if (ActiveFunction.ModelOffset == PartOffset && ActiveFunction.Kind == DungeonSceneFunction.ObjectTimerKind && !ActiveFunction.IsOn(Clock))
                    {
                        SetHiddenName.Add(ActiveFunction.FrameName);
                    }
                }

                HideObjects(PartNode, SetHiddenName, false);
            }
        }

        private static void HideObjects(Node ActiveNode, HashSet<string> SetHiddenName, bool IsParentHidden)
        {
            bool IsHidden = IsParentHidden || SetHiddenName.Contains(DungeonCollisionMesh.GetBaseName(ActiveNode.Name));
            if (IsHidden && ActiveNode.Mesh != null)
            {
                ActiveNode.Mesh = null;
            }

            foreach (Node ChildNode in ActiveNode.VisualChildren)
            {
                HideObjects(ChildNode, SetHiddenName, IsHidden);
            }
        }

        /// <summary>
        /// The greatest number for a root that is no part of the map.
        /// </summary>
        private static long GetPartOffset(string PartName)
        {
            if (PartName == null)
            {
                return long.MaxValue;
            }

            int SeparatorIndex = PartName.LastIndexOf(PartOffsetSeparator, StringComparison.Ordinal);
            long Offset;
            if (SeparatorIndex < 0 || !long.TryParse(PartName.Substring(SeparatorIndex + 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out Offset))
            {
                return long.MaxValue;
            }

            return Offset;
        }
    }
}
