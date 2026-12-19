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

        public SceneEvent(string SceneEventType)
        {
            this.SceneEventType = SceneEventType;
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
