using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// One box of a scene: a part of it with its own timeline, counted from the box's first frame. The boxes of a scene play one after the other,
    /// each from where the one before it left the stage. A file stores them in order on its first frame.
    /// </summary>
    public sealed class SceneBox : SceneEvent
    {
        public const string EventType = "Box";

        // A box can hold any other kind of event, those a game adds included.
        private readonly Dictionary<string, SceneEvent> DicSceneEventByType;
        // What plays in the box. Its length is that of the box.
        public readonly CinematicScene Timeline;
        private int _Frame;
        private string _Name = "";

        public SceneBox()
            : this(new Dictionary<string, SceneEvent>())
        {
        }

        public SceneBox(Dictionary<string, SceneEvent> DicSceneEventByType)
            : base(EventType)
        {
            this.DicSceneEventByType = DicSceneEventByType;
            Timeline = new CinematicScene();
        }

        public override void Load(BinaryReader BR)
        {
            Name = BR.ReadString();
            Timeline.ReadTimeline(BR, DicSceneEventByType);
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Name);
            Timeline.WriteTimeline(BW, Timeline.GetHeldEvents());
        }

        public override SceneEvent Copy()
        {
            return new SceneBox(DicSceneEventByType);
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.ListBox.Add(this);
        }

        #region Properties

        [Browsable(false)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        [Category("Scene")]
        [Description("Name shown on the box. Empty: the box has a number.")]
        [DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        #endregion
    }
}
