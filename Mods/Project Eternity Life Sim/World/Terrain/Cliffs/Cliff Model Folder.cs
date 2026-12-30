using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The files of the wall models of a world. Every change to a wall writes a new file and leaves the last one for undo. The files that no wall
    // uses anymore are deleted the next time the world opens.
    internal static class CliffModelFolder
    {
        internal const string ModelFolder = "Content/Life Sim/Assets/Models/Cliffs";

        internal static string GetModelPath(WorldSlot Slot, string FileName)
        {
            return ModelFolder + "/" + Slot.StorageName + "/" + FileName;
        }

        internal static void DeleteUnusedFiles(WorldSlot Slot, StructureWorld Structures)
        {
            string Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ModelFolder, Slot.StorageName);
            if (!Directory.Exists(Folder))
            {
                return;
            }

            HashSet<string> SetUsedName = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddUsedNames(Slot, Structures, SetUsedName);
            List<string> ListUnusedPath = GetUnusedPaths(Folder, SetUsedName);
            if (ListUnusedPath.Count == 0)
            {
                return;
            }

            // A checkpoint, or a copy of the world beside it, can still use them.
            string WorldFolder = Path.GetDirectoryName(Path.GetFullPath(Slot.Folder));
            foreach (string NearbyWorldFolder in Directory.GetDirectories(Path.GetDirectoryName(WorldFolder)))
            {
                string Overworld = Path.Combine(NearbyWorldFolder, "Overworld");
                if (!File.Exists(Path.Combine(Overworld, "world.bin")))
                {
                    continue;
                }

                WorldSlot NearbyWorld = WorldSlot.ReadFolder(Overworld, true);
                if (NearbyWorldFolder != WorldFolder)
                {
                    AddSavedNames(NearbyWorld, SetUsedName);
                }

                foreach (WorldCheckpoint Checkpoint in WorldCheckpoint.GetCheckpoints(NearbyWorld))
                {
                    AddSavedNames(WorldSlot.ReadFolder(Checkpoint.Folder, true), SetUsedName);
                }
            }

            foreach (string UnusedPath in GetUnusedPaths(Folder, SetUsedName))
            {
                File.Delete(UnusedPath);
            }
        }

        private static List<string> GetUnusedPaths(string Folder, HashSet<string> SetUsedName)
        {
            List<string> ListUnusedPath = new List<string>();
            foreach (string ModelPath in Directory.GetFiles(Folder, "*.glb"))
            {
                if (!SetUsedName.Contains(Path.GetFileName(ModelPath)))
                {
                    ListUnusedPath.Add(ModelPath);
                }
            }

            return ListUnusedPath;
        }

        private static void AddSavedNames(WorldSlot Slot, HashSet<string> SetUsedName)
        {
            LotWorld Lots = new LotWorld();
            LotFile.Load(Slot, Lots);
            StructureWorld Structures = new StructureWorld();
            StructureFile.Load(Slot, Structures, Lots);
            AddUsedNames(Slot, Structures, SetUsedName);
        }

        private static void AddUsedNames(WorldSlot Slot, StructureWorld Structures, HashSet<string> SetUsedName)
        {
            foreach (Structure Wall in Structures.Structures)
            {
                if (!CliffEdit.IsWall(Wall))
                {
                    continue;
                }

                foreach (BuildingItem Piece in StructureFile.ReadProxyBuildings(Slot, Wall.Id))
                {
                    SetUsedName.Add(Path.GetFileName(Piece.Model));
                }
            }
        }
    }
}
