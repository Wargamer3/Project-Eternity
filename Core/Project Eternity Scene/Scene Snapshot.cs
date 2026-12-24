using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A whole scene as bytes. Unlike a scene file, it also keeps the events placed past the end of the scene, and the order of those of a frame.
    /// </summary>
    public static class SceneSnapshot
    {
        public static byte[] Write(CinematicScene Scene)
        {
            using MemoryStream SnapshotStream = new MemoryStream();
            using BinaryWriter BW = new BinaryWriter(SnapshotStream);
            List<SceneEvent> ListSceneEvent = Scene.GetSceneEvents();
            BW.Write(Scene.FrameCount);
            BW.Write(ListSceneEvent.Count);
            foreach (SceneEvent SavedEvent in ListSceneEvent)
            {
                BW.Write(SavedEvent.SceneEventType);
                BW.Write(SavedEvent.Frame);
                SavedEvent.Save(BW);
            }

            BW.Flush();
            return SnapshotStream.ToArray();
        }

        public static CinematicScene Read(byte[] ArraySnapshotByte, Dictionary<string, SceneEvent> DicSceneEventByType)
        {
            using BinaryReader BR = new BinaryReader(new MemoryStream(ArraySnapshotByte));
            CinematicScene Scene = new CinematicScene();
            Scene.FrameCount = BR.ReadInt32();
            int EventCount = BR.ReadInt32();
            for (int E = 0; E < EventCount; E++)
            {
                SceneEvent LoadedEvent = DicSceneEventByType[BR.ReadString()].Copy();
                LoadedEvent.Frame = BR.ReadInt32();
                LoadedEvent.Load(BR);
                LoadedEvent.AddToScene(Scene);
            }

            Scene.GiveKeySettings();
            return Scene;
        }
    }
}
