using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Keeps a copy of each file a world save is about to replace, so a save cut off partway can be undone.
    // WorldStream.SaveWorld copies the files into the slot's Last Good folder before writing and deletes the folder once every file is written.
    // A Last Good folder found when the world is read means the last save stopped partway, so its files go back in place.
    public static class WorldSaveJournal
    {
        const string PartialCopySuffix = ".copy";

        // Copies each existing file that is not kept yet. A file already kept comes from a save that failed and still holds its last good
        // contents. Each copy gets its name once complete, so a copy cut off partway is never restored.
        public static void Keep(WorldSlot Slot, List<string> ListReplacedPath)
        {
            foreach (string ReplacedPath in ListReplacedPath)
            {
                string KeptPath = Path.Combine(Slot.LastGoodFolder, Path.GetRelativePath(Slot.Folder, ReplacedPath));
                // A saved game may not hold the file yet: putting the original one back undoes the save too.
                string LastGoodPath = Slot.GetReadPath(ReplacedPath);
                if (!File.Exists(LastGoodPath) || File.Exists(KeptPath))
                {
                    continue;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(KeptPath));
                string PartialPath = KeptPath + PartialCopySuffix;
                File.Copy(LastGoodPath, PartialPath, true);
                File.Move(PartialPath, KeptPath);
            }
        }

        // Every file of the save is written, so the copies are no longer needed.
        public static void Discard(WorldSlot Slot)
        {
            if (Directory.Exists(Slot.LastGoodFolder))
            {
                Directory.Delete(Slot.LastGoodFolder, true);
            }
        }

        // Puts the kept files back after a save that stopped partway and returns true. Files the save created stay, unreferenced.
        // The forest canopy and the horizon are rebuilt from the restored chunks and lots. A restore cut off partway runs again at the next read.
        public static bool RestoreInterruptedSave(WorldSlot Slot)
        {
            if (!Directory.Exists(Slot.LastGoodFolder))
            {
                return false;
            }

            List<string> ListRestoredPath = new List<string>();
            foreach (string KeptPath in Directory.EnumerateFiles(Slot.LastGoodFolder, "*", SearchOption.AllDirectories))
            {
                if (KeptPath.EndsWith(PartialCopySuffix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string RestoredPath = Path.Combine(Slot.Folder, Path.GetRelativePath(Slot.LastGoodFolder, KeptPath));
                Directory.CreateDirectory(Path.GetDirectoryName(RestoredPath));
                File.Copy(KeptPath, RestoredPath, true);
                ListRestoredPath.Add(RestoredPath);
            }

            Slot.DropCanopy();
            File.Delete(Slot.HorizonPath);
            Directory.Delete(Slot.LastGoodFolder, true);
            Slot.DropUnchangedFiles(ListRestoredPath);
            return true;
        }
    }
}
