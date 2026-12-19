using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.FileIO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A named copy of a map kept beside it, in Save N/Checkpoints/<Name>/Overworld, in the map's own file formats. Restoring puts the
    // copy in place of the map's files after keeping the map as it was in another checkpoint, so a restore can itself be undone.
    public sealed class WorldCheckpoint
    {
        public const string FolderName = "Checkpoints";
        public const int MaxNameLength = 40;

        public readonly string Name;
        // The copy's Overworld folder.
        public readonly string Folder;
        public readonly DateTime SavedTime;

        public WorldCheckpoint(string Name, string Folder, DateTime SavedTime)
        {
            this.Name = Name;
            this.Folder = Folder;
            this.SavedTime = SavedTime;
        }

        public static string GetRoot(WorldSlot Slot)
        {
            return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Slot.Folder)), FolderName);
        }

        // The map's checkpoints, newest first.
        public static List<WorldCheckpoint> GetCheckpoints(WorldSlot Slot)
        {
            List<WorldCheckpoint> ListCheckpoints = new List<WorldCheckpoint>();
            string Root = GetRoot(Slot);
            if (!Directory.Exists(Root))
            {
                return ListCheckpoints;
            }
            foreach (string CheckpointFolder in Directory.GetDirectories(Root))
            {
                string Overworld = Path.Combine(CheckpointFolder, "Overworld");
                if (File.Exists(Path.Combine(Overworld, "world.bin")))
                {
                    ListCheckpoints.Add(new WorldCheckpoint(Path.GetFileName(CheckpointFolder), Overworld, Directory.GetCreationTime(CheckpointFolder)));
                }
            }
            ListCheckpoints.Sort(CompareNewestFirst);
            return ListCheckpoints;
        }

        static int CompareNewestFirst(WorldCheckpoint Left, WorldCheckpoint Right)
        {
            return Right.SavedTime.CompareTo(Left.SavedTime);
        }

        // The reason the name cannot be used, or nothing when it can. The name is also the checkpoint's folder name.
        public static string GetNameProblem(WorldSlot Slot, string Name)
        {
            if (Name.Length == 0 || Name.Length > MaxNameLength)
            {
                return "Enter a checkpoint name between 1 and " + MaxNameLength + " characters.";
            }
            if (Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || Name.EndsWith(".", StringComparison.Ordinal) || Name.Trim() != Name)
            {
                return "A checkpoint name cannot use \\ / : * ? \" < > | or end with a dot or a space.";
            }
            if (Directory.Exists(Path.Combine(GetRoot(Slot), Name)))
            {
                return "A checkpoint with that name already exists.";
            }
            return "";
        }

        // A name for a checkpoint kept automatically, from the time, that no checkpoint uses yet.
        public static string GetTimedName(WorldSlot Slot, string Prefix)
        {
            string Name = Prefix + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm");
            int Copy = 2;
            string Unique = Name;
            while (Directory.Exists(Path.Combine(GetRoot(Slot), Unique)))
            {
                Unique = Name + " (" + Copy + ")";
                Copy++;
            }
            return Unique;
        }

        // Copies the map's saved files into a new checkpoint. The name must have no problem.
        public static WorldCheckpoint CaptureSaved(WorldSlot Slot, string Name)
        {
            string CheckpointFolder = Path.Combine(GetRoot(Slot), Name);
            string Partial = CheckpointFolder + ".partial";
            if (Directory.Exists(Partial))
            {
                Directory.Delete(Partial, true);
            }
            WorldSnapshot.CopyFiles(Slot.Folder, Path.Combine(Partial, "Overworld"));
            Directory.Move(Partial, CheckpointFolder);
            return new WorldCheckpoint(Name, Path.Combine(CheckpointFolder, "Overworld"), Directory.GetCreationTime(CheckpointFolder));
        }

        // Copies the open map's saved files and writes its unsaved edits over the copy, so the checkpoint holds the map as the editor
        // shows it. The open map stays unsaved. The name must have no problem.
        public static WorldCheckpoint CaptureOpen(string Name)
        {
            WorldSlot Slot = WorldStream.Slot;
            string CheckpointFolder = Path.Combine(GetRoot(Slot), Name);
            string Partial = CheckpointFolder + ".partial";
            if (Directory.Exists(Partial))
            {
                Directory.Delete(Partial, true);
            }
            string Overworld = Path.Combine(Partial, "Overworld");
            WorldSnapshot.CopyFiles(Slot.Folder, Overworld);
            WorldSnapshot.WriteUnsaved(Overworld);
            Directory.Move(Partial, CheckpointFolder);
            return new WorldCheckpoint(Name, Path.Combine(CheckpointFolder, "Overworld"), Directory.GetCreationTime(CheckpointFolder));
        }

        // Keeps the map as it is in a "Before restore" checkpoint, then swaps the checkpoint's files in. The map must not be open.
        // Returns the name of the checkpoint that keeps the replaced map.
        public string Restore(WorldSlot Slot)
        {
            string KeptName = GetTimedName(Slot, "Before restore");
            CaptureSaved(Slot, KeptName);
            string Overworld = Path.GetFullPath(Slot.Folder);
            string Incoming = Overworld + ".restoring";
            string Replaced = Overworld + ".replaced";
            if (Directory.Exists(Incoming))
            {
                Directory.Delete(Incoming, true);
            }
            WorldSnapshot.CopyFiles(Folder, Incoming);
            Directory.Move(Overworld, Replaced);
            Directory.Move(Incoming, Overworld);
            Directory.Delete(Replaced, true);
            return KeptName;
        }

        // Moves the checkpoint to the Recycle Bin.
        public void Recycle()
        {
            FileSystem.DeleteDirectory(Path.GetDirectoryName(Folder), UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.ThrowException);
        }
    }
}
