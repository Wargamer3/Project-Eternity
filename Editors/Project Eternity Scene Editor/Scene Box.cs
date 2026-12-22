using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// A part of a scene on the main timeline: what plays until the scene waits for the player, or one of those waits.
    /// </summary>
    public sealed class SceneBox
    {
        private readonly SceneBoxes Boxes;
        // The dialogue or signal the scene waits on; null for a part that plays.
        public SceneEvent Stop;
        // What the box comes after: the scene itself, a dialogue, a signal or a cut. The box stays the same one while its frames change.
        public object Anchor;
        // The cut or the name set by hand on the start of the box.
        public SceneSection Section;
        public string Title;
        public string Detail;
        // The box plays from the frame after Start when something stops the scene on Start.
        public int Start;
        public int End;
        public bool StartsAfterStop;
        public bool EndsOnStop;
        // Too short to hold anything: two dialogues follow each other.
        public bool Hidden;
        // What still moves or fades when the box ends.
        public readonly List<string> ListCrossing;

        public SceneBox(SceneBoxes Boxes, object Anchor, int Start)
        {
            this.Boxes = Boxes;
            this.Anchor = Anchor;
            this.Start = Start;
            End = Start;
            Title = string.Empty;
            Detail = string.Empty;
            ListCrossing = new List<string>();
        }

        public int GetLastFrame()
        {
            if (EndsOnStop)
            {
                return End;
            }

            return End - 1;
        }

        public void CopyFrom(SceneBox ReadBox)
        {
            Stop = ReadBox.Stop;
            Anchor = ReadBox.Anchor;
            Section = ReadBox.Section;
            Title = ReadBox.Title;
            Detail = ReadBox.Detail;
            Start = ReadBox.Start;
            End = ReadBox.End;
            StartsAfterStop = ReadBox.StartsAfterStop;
            EndsOnStop = ReadBox.EndsOnStop;
            Hidden = ReadBox.Hidden;
            ListCrossing.Clear();
            ListCrossing.AddRange(ReadBox.ListCrossing);
        }

        #region Properties

        [Category("Box")]
        [Description("Name shown on the box and its tab. Empty: the box has a number.")]
        [DefaultValue("")]
        public string Name
        {
            get
            {
                if (Section == null)
                {
                    return string.Empty;
                }

                return Section.Name;
            }
            set
            {
                Boxes.SetName(this, value);
            }
        }

        [Category("Box")]
        [Description("Frames the box plays. Everything after the box moves with its end. A box can't get shorter than the last entry it holds.")]
        public int Length
        {
            get
            {
                return End - Start;
            }
            set
            {
                Boxes.SetLength(this, value);
            }
        }

        [Category("Box")]
        [Description("First scene frame the box plays.")]
        public int FirstFrame
        {
            get
            {
                if (StartsAfterStop)
                {
                    return Start + 1;
                }

                return Start;
            }
        }

        #endregion
    }
}
