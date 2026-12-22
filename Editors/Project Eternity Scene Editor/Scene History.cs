using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// A whole scene as bytes. Unlike a scene file, it also keeps the events placed past the end of the scene.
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

    /// <summary>
    /// The edits made to one scene since it was opened, to undo and redo them.
    /// </summary>
    public sealed class SceneHistory
    {
        private readonly SnapshotHistory History;
        private readonly Dictionary<string, SceneEvent> DicSceneEventByType;

        public bool CanUndo
        {
            get
            {
                return History.CanUndo;
            }
        }

        public bool CanRedo
        {
            get
            {
                return History.CanRedo;
            }
        }

        public bool IsSaved
        {
            get
            {
                return History.IsSaved;
            }
        }

        public SceneHistory(CinematicScene Scene, Dictionary<string, SceneEvent> DicSceneEventByType)
        {
            this.DicSceneEventByType = DicSceneEventByType;
            History = new SnapshotHistory(SceneSnapshot.Write(Scene));
        }

        public void Record(CinematicScene Scene)
        {
            History.Record(SceneSnapshot.Write(Scene));
        }

        public void MarkSaved()
        {
            History.MarkSaved();
        }

        public CinematicScene Undo()
        {
            return SceneSnapshot.Read(History.Undo(), DicSceneEventByType);
        }

        public CinematicScene Redo()
        {
            return SceneSnapshot.Read(History.Redo(), DicSceneEventByType);
        }
    }
}
