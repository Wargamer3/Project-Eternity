using System.ComponentModel;
using System.IO;
#if !WINDOWS_UAP
using System.Windows.Forms;
#endif
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.Core.Scene
{
    public abstract class SceneEvent
    {
        public readonly string SceneEventType;

        public abstract int Frame { get; set; }

        // The layer of a played scene the event belongs to: 0 for the scene itself, more for what an answer plays while the scene goes on.
        [Browsable(false)]
        public int LayerIndex { get; private set; }
        // The frame its layer ends on; the events of the scene itself never give way.
        [Browsable(false)]
        public int LayerEnd { get; private set; }

        public SceneEvent(string SceneEventType)
        {
            this.SceneEventType = SceneEventType;
            LayerEnd = int.MaxValue;
        }

        public void SetLayer(int LayerIndex, int LayerEnd)
        {
            this.LayerIndex = LayerIndex;
            this.LayerEnd = LayerEnd;
        }

        /// <summary>
        /// Whether the event started on that frame or before, and its layer still plays.
        /// </summary>
        public bool IsPlaying(double PlayedFrame)
        {
            return Frame <= PlayedFrame && PlayedFrame < LayerEnd;
        }

        /// <summary>
        /// Whether the event has the last word over another one, or over none: a higher layer hides what is under it, and in one layer the last event started does.
        /// </summary>
        public bool TakesOver(SceneEvent OtherEvent)
        {
            return OtherEvent == null || CompareLayers(this, OtherEvent) >= 0;
        }

        /// <summary>
        /// Puts the events of the scene before those of its layers, and those of one layer in the order they start.
        /// </summary>
        public static int CompareLayers(SceneEvent FirstEvent, SceneEvent SecondEvent)
        {
            if (FirstEvent.LayerIndex != SecondEvent.LayerIndex)
            {
                return FirstEvent.LayerIndex.CompareTo(SecondEvent.LayerIndex);
            }

            return FirstEvent.Frame.CompareTo(SecondEvent.Frame);
        }

        public abstract void Load(BinaryReader BR);

        public abstract void Save(BinaryWriter BW);

        public abstract SceneEvent Copy();

        public abstract void AddToScene(CinematicScene Scene);

        public virtual void Update(GameTime gameTime)
        {
        }

#if !WINDOWS_UAP
        public virtual void OnMouseDown(int MouseX, int MouseY, MouseButtons MouseButton)
        {
        }

        public virtual void OnMouseMove(int MouseX, int MouseY, MouseButtons MouseButton)
        {
        }

        public virtual void OnMouseUp(int MouseX, int MouseY, MouseButtons MouseButton)
        {
        }
#endif

        public virtual void Draw(CustomSpriteBatch g)
        {
        }

#if !WINDOWS_UAP
        public virtual Control GetTimelineEditor()
        {
            return null;
        }
#endif
    }
}
