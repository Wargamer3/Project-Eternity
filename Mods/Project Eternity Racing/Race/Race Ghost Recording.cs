using System.IO;
using System.Numerics;
using System.Text;
using System.Collections.Generic;
using BepuPhysics;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A ship's race as a ghost, the original's FIReplay ghost buffer: a frame of the ship from the race's start to its finish, at most MAX_FRAMES of
    /// them, the time of the finish and the craft the ship was. A time attack's best race is kept by its map, in the player's profiles folder with
    /// the original's ghost extension; a saved replay holds one for each ship of its race.
    /// </summary>
    public class RaceGhostRecording
    {
        public const int MaxFrameCount = 18000;
        /// <summary>
        /// Two frames further apart than this, in world units, are a reset or a teleport: the ship stays on the first until the second.
        /// </summary>
        private const float TeleportDistance = 60f;
        private const string GhostsFolder = "User data/Profiles/Racing/Ghosts/";
        private const string GhostExtension = ".gst";

        public readonly List<RaceGhostFrame> ListFrame;
        /// <summary>
        /// Seconds of the race the ghost was recorded from, the time of its finish.
        /// </summary>
        public float FinishTime;
        /// <summary>
        /// The craft the ghost flew, as RacingCraft.GetBytes keeps it.
        /// </summary>
        public byte[] ArrayCraftByte;
        /// <summary>
        /// Whether each frame holds the ship's state for a replay, which a ghost does not.
        /// </summary>
        public bool HasShipState;

        public RaceGhostRecording()
        {
            ListFrame = new List<RaceGhostFrame>();
            FinishTime = 0f;
            ArrayCraftByte = new byte[0];
            HasShipState = false;
        }

        public RaceGhostRecording(BinaryReader BR)
        {
            FinishTime = BR.ReadSingle();
            int CraftByteCount = BR.ReadInt32();
            ArrayCraftByte = BR.ReadBytes(CraftByteCount);
            HasShipState = BR.ReadBoolean();

            int FrameCount = BR.ReadInt32();
            ListFrame = new List<RaceGhostFrame>(FrameCount);
            for (int F = 0; F < FrameCount; ++F)
            {
                float FrameTime = BR.ReadSingle();
                Vector3 FramePosition = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
                Quaternion FrameOrientation = new Quaternion(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
                bool IsFrameHidden = BR.ReadBoolean();
                RaceShipState FrameState = null;
                if (HasShipState)
                {
                    FrameState = new RaceShipState(BR);
                }

                ListFrame.Add(new RaceGhostFrame(FrameTime, FramePosition, FrameOrientation, IsFrameHidden, FrameState));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(FinishTime);
            BW.Write(ArrayCraftByte.Length);
            BW.Write(ArrayCraftByte);
            BW.Write(HasShipState);

            BW.Write(ListFrame.Count);
            foreach (RaceGhostFrame SavedFrame in ListFrame)
            {
                BW.Write(SavedFrame.Time);
                BW.Write(SavedFrame.Position.X);
                BW.Write(SavedFrame.Position.Y);
                BW.Write(SavedFrame.Position.Z);
                BW.Write(SavedFrame.Orientation.X);
                BW.Write(SavedFrame.Orientation.Y);
                BW.Write(SavedFrame.Orientation.Z);
                BW.Write(SavedFrame.Orientation.W);
                BW.Write(SavedFrame.IsHidden);
                if (HasShipState)
                {
                    SavedFrame.State.Write(BW);
                }
            }
        }

        public static bool HasGhostFile(string MapPath)
        {
            return File.Exists(ContentPaths.GetUserPath(GetGhostFilePath(MapPath)));
        }

        public static RaceGhostRecording LoadFile(string MapPath)
        {
            FileStream FS = new FileStream(ContentPaths.GetUserPath(GetGhostFilePath(MapPath)), FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            RaceGhostRecording LoadedRecording = new RaceGhostRecording(BR);

            BR.Close();
            FS.Close();

            return LoadedRecording;
        }

        public void SaveFile(string MapPath)
        {
            Directory.CreateDirectory(ContentPaths.GetUserPath(GhostsFolder));
            FileStream FS = new FileStream(ContentPaths.GetUserPath(GetGhostFilePath(MapPath)), FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            Write(BW);

            BW.Close();
            FS.Close();
        }

        private static string GetGhostFilePath(string MapPath)
        {
            return GhostsFolder + MapPath.Replace('/', '-') + GhostExtension;
        }

        /// <summary>
        /// A race longer than the buffer stops recording at its end, and an update that did not move the race's time adds no frame.
        /// A frame is hidden while the ship is exploded.
        /// </summary>
        public void AddFrame(float Time, RigidPose ShipPose, bool IsHidden, RaceShipState State)
        {
            if (ListFrame.Count >= MaxFrameCount)
            {
                return;
            }

            if (ListFrame.Count == 0 || Time > ListFrame[ListFrame.Count - 1].Time)
            {
                ListFrame.Add(new RaceGhostFrame(Time, ShipPose.Position, ShipPose.Orientation, IsHidden, State));
            }
        }

        /// <summary>
        /// The ship's pose at the time, between the frames around it as the original's ghost bot does, held at the first frame before the race
        /// and at the last one after it.
        /// </summary>
        public RigidPose GetPoseAt(float Time)
        {
            RaceGhostFrame FirstFrame = ListFrame[0];
            RaceGhostFrame LastFrame = ListFrame[ListFrame.Count - 1];
            if (Time <= FirstFrame.Time)
            {
                return new RigidPose(FirstFrame.Position, FirstFrame.Orientation);
            }

            if (Time >= LastFrame.Time)
            {
                return new RigidPose(LastFrame.Position, LastFrame.Orientation);
            }

            int LowFrameIndex = GetLastPassedFrameIndex(Time);
            int HighFrameIndex = LowFrameIndex + 1;

            RaceGhostFrame LastPassedFrame = ListFrame[LowFrameIndex];
            RaceGhostFrame NextFrame = ListFrame[HighFrameIndex];
            if (Vector3.Distance(LastPassedFrame.Position, NextFrame.Position) > TeleportDistance)
            {
                return new RigidPose(LastPassedFrame.Position, LastPassedFrame.Orientation);
            }

            float FrameShare = (Time - LastPassedFrame.Time) / (NextFrame.Time - LastPassedFrame.Time);

            return new RigidPose(Vector3.Lerp(LastPassedFrame.Position, NextFrame.Position, FrameShare),
                Quaternion.Slerp(LastPassedFrame.Orientation, NextFrame.Orientation, FrameShare));
        }

        /// <summary>
        /// Whether the ship was hidden in the last frame taken at or before the time, the first frame before the race.
        /// </summary>
        public bool IsHiddenAt(float Time)
        {
            return ListFrame[GetLastPassedFrameIndex(Time)].IsHidden;
        }

        /// <summary>
        /// The ship's state in the last frame taken at or before the time, for a recording that holds it.
        /// </summary>
        public RaceShipState GetStateAt(float Time)
        {
            return ListFrame[GetLastPassedFrameIndex(Time)].State;
        }

        /// <summary>
        /// The index of the last frame taken at or before the time, stopping before the last frame, so the one after it exists.
        /// </summary>
        private int GetLastPassedFrameIndex(float Time)
        {
            int LowFrameIndex = 0;
            int HighFrameIndex = ListFrame.Count - 1;
            while (HighFrameIndex - LowFrameIndex > 1)
            {
                int MiddleFrameIndex = (LowFrameIndex + HighFrameIndex) / 2;
                if (ListFrame[MiddleFrameIndex].Time <= Time)
                {
                    LowFrameIndex = MiddleFrameIndex;
                }
                else
                {
                    HighFrameIndex = MiddleFrameIndex;
                }
            }

            return LowFrameIndex;
        }
    }
}
