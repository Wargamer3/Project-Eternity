using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The rings on the water (EffectHamon): each lies flat, grows from nothing to its full size over forty ticks and fades out, added to the
    /// picture.
    /// </summary>
    public class FishingRipples
    {
        public const int Life = 40;
        private static readonly Rectangle Source = new Rectangle(0, 0, 0x20, 0x20);

        private readonly List<Vector3> ListPosition;
        private readonly List<float> ListSize;
        private readonly List<int> ListAge;

        public FishingRipples()
        {
            ListPosition = new List<Vector3>();
            ListSize = new List<float>();
            ListAge = new List<int>();
        }

        public int Count
        {
            get
            {
                return ListPosition.Count;
            }
        }

        public void Add(Vector3 Position, float Size)
        {
            ListPosition.Add(Position);
            ListSize.Add(Size);
            ListAge.Add(0);
        }

        public void Clear()
        {
            ListPosition.Clear();
            ListSize.Clear();
            ListAge.Clear();
        }

        public void Step()
        {
            for (int R = ListAge.Count - 1; R >= 0; --R)
            {
                ++ListAge[R];
                if (ListAge[R] > Life)
                {
                    ListPosition.RemoveAt(R);
                    ListSize.RemoveAt(R);
                    ListAge.RemoveAt(R);
                }
            }
        }

        public void Draw(GraphicsDevice g, BillboardSprite Billboard, Matrix View, Matrix Projection, Texture2D Sheet)
        {
            if (Sheet == null)
            {
                return;
            }

            for (int R = 0; R < ListAge.Count; ++R)
            {
                float Growth = ListAge[R] / (float)Life;
                Billboard.DrawLevel(g, View, Projection, ListPosition[R], ListSize[R] * Growth, Sheet, Source, false, 1f - Growth);
            }
        }
    }
}
