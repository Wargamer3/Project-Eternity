using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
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
