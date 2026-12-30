using System;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Copies a map's files to another folder in their own formats, and writes the open map's unsaved state over such a copy without
    // marking anything saved. Playtest sessions and map checkpoints both start from it.
    static class WorldSnapshot
    {
        // Copies all the files of a world. The copy of a saved game holds the files it shares with the world it was started from too.
        public static void CopyWorld(WorldSlot Slot, string Destination)
        {
            if (Slot.OriginalFolder.Length > 0)
            {
                CopyFiles(Slot.OriginalFolder, Destination);
            }

            CopyFiles(Slot.Folder, Destination);
        }

        // Copies every file of the map folder except the copies an interrupted save keeps and files still being written.
        public static void CopyFiles(string SourceFolder, string Destination)
        {
            string LastGoodFolder = Path.Combine(SourceFolder, "Last Good") + Path.DirectorySeparatorChar;
            Directory.CreateDirectory(Destination);
            foreach (string FilePath in Directory.EnumerateFiles(SourceFolder, "*", SearchOption.AllDirectories))
            {
                // Files kept by a failed save would roll the copy back when it is read.
                if (FilePath.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) || FilePath.StartsWith(LastGoodFolder, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                string Target = Path.Combine(Destination, Path.GetRelativePath(SourceFolder, FilePath));
                Directory.CreateDirectory(Path.GetDirectoryName(Target));
                File.Copy(FilePath, Target, true);
            }
        }

        // Writes the open map's edited chunks, structures, lots, town, roads and settings over a copy of its files. The open map keeps
        // its unsaved marks. Returns the copy's slot.
        public static WorldSlot WriteUnsaved(string Folder)
        {
            WorldSlot Original = WorldStream.Slot;
            Original.WriteTo(Folder);
            WorldSlot Copy = WorldSlot.ReadFolder(Folder);
            foreach (MapInfo Edited in Original.SetEditedChunk)
            {
                WorldStream.BeforeWrite(Original, Edited);
                ChunkFile.Write(Copy, Edited, true, true);
            }
            StructureFile.Save(Copy, WorldStream.Structures, null, true);
            LotFile.Save(Copy, WorldStream.Lots);
            if (TownLife.Slot == Original)
            {
                TownLife.Capture(Copy);
            }
            if (Original.RoadsNeedSave)
            {
                RoadRibbon.Write(Copy);
            }
            HorizonSheet.WritePreview(Copy);
            if (Original.LotsNeedSave || Original.SetEditedChunk.Count > 0)
            {
                File.Delete(Copy.CanopyPath);
            }
            return Copy;
        }
    }
}
