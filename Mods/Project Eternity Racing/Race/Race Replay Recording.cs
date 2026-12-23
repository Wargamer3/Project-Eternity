using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A race kept to watch again, the original's FIReplay: the map and the mode it was raced in, and for every ship its pilot's name and its race as a
    /// ghost, a frame of its pose every RaceReplayRecorder.FrameInterval seconds with the craft it flew. The replay plays them again side by side,
    /// each ship on its own poses, with the effects and mines the race kept. The player's profiles folder keeps a file for each replay, named after the day and time it was saved, its map and its mode.
    /// </summary>
    public class RaceReplayRecording
    {
        private const string ReplaysFolder = "User data/Profiles/Racing/Replays/";
        private const string ReplayExtension = ".rpy";
        private const string SavedTimeFormat = "yyyy-MM-dd HH-mm-ss";

        public readonly string MapPath;
        public readonly RacingMap.RaceModes RaceMode;
        public readonly List<string> ListPilotName;
        public readonly List<RaceGhostRecording> ListShipRecording;
        /// <summary>
        /// The particle systems and meshes the race started, which the replay plays again.
        /// </summary>
        public readonly List<RaceReplayEffectTrack> ListEffectTrack;
        /// <summary>
        /// What happened to each mine of the map, in the order of the map's mines.
        /// </summary>
        public readonly List<RaceReplayMineTrack> ListMineTrack;
        /// <summary>
        /// The laps of the race, for the standings.
        /// </summary>
        public readonly int LapCount;
        /// <summary>
        /// The seconds the replay lasts, from the start of the countdown to the end of the recording.
        /// </summary>
        public float Duration;
        /// <summary>
        /// The file the replay was saved to or loaded from, empty until it is saved.
        /// </summary>
        public string FilePath;

        public RaceReplayRecording(string MapPath, RacingMap.RaceModes RaceMode, int LapCount, List<RaceReplayEffectTrack> ListEffectTrack, List<RaceReplayMineTrack> ListMineTrack)
        {
            this.MapPath = MapPath;
            this.RaceMode = RaceMode;
            this.LapCount = LapCount;
            this.ListEffectTrack = ListEffectTrack;
            this.ListMineTrack = ListMineTrack;
            ListPilotName = new List<string>();
            ListShipRecording = new List<RaceGhostRecording>();
            Duration = 0f;
            FilePath = string.Empty;
        }

        public RaceReplayRecording(BinaryReader BR, string FilePath)
        {
            MapPath = BR.ReadString();
            RaceMode = Enum.Parse<RacingMap.RaceModes>(BR.ReadString());
            Duration = BR.ReadSingle();
            LapCount = BR.ReadInt32();
            this.FilePath = FilePath;

            int ShipCount = BR.ReadInt32();
            ListPilotName = new List<string>(ShipCount);
            ListShipRecording = new List<RaceGhostRecording>(ShipCount);
            for (int S = 0; S < ShipCount; ++S)
            {
                ListPilotName.Add(BR.ReadString());
                ListShipRecording.Add(new RaceGhostRecording(BR));
            }

            int EffectTrackCount = BR.ReadInt32();
            ListEffectTrack = new List<RaceReplayEffectTrack>(EffectTrackCount);
            for (int E = 0; E < EffectTrackCount; ++E)
            {
                ListEffectTrack.Add(new RaceReplayEffectTrack(BR));
            }

            int MineTrackCount = BR.ReadInt32();
            ListMineTrack = new List<RaceReplayMineTrack>(MineTrackCount);
            for (int M = 0; M < MineTrackCount; ++M)
            {
                ListMineTrack.Add(new RaceReplayMineTrack(BR));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(MapPath);
            BW.Write(RaceMode.ToString());
            BW.Write(Duration);
            BW.Write(LapCount);

            BW.Write(ListShipRecording.Count);
            for (int S = 0; S < ListShipRecording.Count; ++S)
            {
                BW.Write(ListPilotName[S]);
                ListShipRecording[S].Write(BW);
            }

            BW.Write(ListEffectTrack.Count);
            foreach (RaceReplayEffectTrack SavedTrack in ListEffectTrack)
            {
                SavedTrack.Write(BW);
            }

            BW.Write(ListMineTrack.Count);
            foreach (RaceReplayMineTrack SavedMineTrack in ListMineTrack)
            {
                SavedMineTrack.Write(BW);
            }
        }

        public bool IsSaved()
        {
            return FilePath.Length > 0;
        }

        /// <summary>
        /// Keeps the replay in a new file of the player's profile, named after the time it is saved.
        /// </summary>
        public void SaveNewFile()
        {
            Directory.CreateDirectory(ContentPaths.GetUserPath(ReplaysFolder));
            string FileName = DateTime.Now.ToString(SavedTimeFormat) + " " + MapPath.Replace('/', '-') + " " + RaceMode + ReplayExtension;
            FilePath = ContentPaths.GetUserPath(ReplaysFolder + FileName);

            FileStream FS = new FileStream(FilePath, FileMode.Create, FileAccess.Write);
            DeflateStream CompressedStream = new DeflateStream(FS, CompressionLevel.Optimal);
            BinaryWriter BW = new BinaryWriter(CompressedStream, Encoding.UTF8);

            Write(BW);

            BW.Close();
            CompressedStream.Close();
            FS.Close();
        }

        public static void DeleteFile(string ReplayFilePath)
        {
            File.Delete(ReplayFilePath);
        }

        public static RaceReplayRecording LoadFile(string ReplayFilePath)
        {
            FileStream FS = new FileStream(ReplayFilePath, FileMode.Open, FileAccess.Read);
            DeflateStream DecompressedStream = new DeflateStream(FS, CompressionMode.Decompress);
            BinaryReader BR = new BinaryReader(DecompressedStream, Encoding.UTF8);

            RaceReplayRecording LoadedReplay = new RaceReplayRecording(BR, ReplayFilePath);

            BR.Close();
            DecompressedStream.Close();
            FS.Close();

            return LoadedReplay;
        }

        /// <summary>
        /// The files of the saved replays, the latest first, as their names begin with the time they were saved.
        /// </summary>
        public static List<string> GetListReplayFilePath()
        {
            List<string> ListReplayFilePath = new List<string>();
            string ReplaysPath = ContentPaths.GetUserPath(ReplaysFolder);
            if (Directory.Exists(ReplaysPath))
            {
                ListReplayFilePath.AddRange(Directory.GetFiles(ReplaysPath, "*" + ReplayExtension));
                ListReplayFilePath.Sort(StringComparer.Ordinal);
                ListReplayFilePath.Reverse();
            }

            return ListReplayFilePath;
        }

        /// <summary>
        /// The replay's name in the list: the time it was saved, its map and its mode, as its file name gives them.
        /// </summary>
        public static string GetLabel(string ReplayFilePath)
        {
            return Path.GetFileNameWithoutExtension(ReplayFilePath);
        }
    }
}
