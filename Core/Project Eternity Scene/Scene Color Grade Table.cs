using System.ComponentModel;
using System.IO;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The color table of a color cue as a scene file stores it: on the frame of its cue and after it. Cues without a table don't have one.
    /// </summary>
    public sealed class SceneColorGradeTable : SceneEvent
    {
        private int _Frame;
        // The cue's place among those of its frame.
        private int GradeIndex;
        private string TablePath;
        private float TableStrength;

        public SceneColorGradeTable()
            : this(0, 0, string.Empty, 0)
        {
        }

        public SceneColorGradeTable(int Frame, int GradeIndex, string TablePath, float TableStrength)
            : base("ColorGradeTable")
        {
            _Frame = Frame;
            this.GradeIndex = GradeIndex;
            this.TablePath = TablePath;
            this.TableStrength = TableStrength;
        }

        public override void Load(BinaryReader BR)
        {
            GradeIndex = BR.ReadInt32();
            TablePath = BR.ReadString();
            TableStrength = BR.ReadSingle();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(GradeIndex);
            BW.Write(TablePath);
            BW.Write(TableStrength);
        }

        public override SceneEvent Copy()
        {
            return new SceneColorGradeTable();
        }

        public override void AddToScene(CinematicScene Scene)
        {
            SceneColorGrade ColorCue = Scene.GetColorGradeOnFrame(_Frame, GradeIndex);
            ColorCue.TablePath = TablePath;
            ColorCue.TableStrength = TableStrength;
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

        #endregion
    }
}
