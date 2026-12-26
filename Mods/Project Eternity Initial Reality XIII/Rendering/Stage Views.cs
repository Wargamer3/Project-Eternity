using System;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// What the scenery of a place reflects. The place was looked at from many spots, each one in the middle of a box: the scenery shows what is seen from the box of the camera,
    /// mixed with the next one around their edges.
    /// </summary>
    public sealed class StageViews
    {
        // Each box: its middle, half of its size, then which picture it shows.
        private const int BoxNumberCount = 7;
        // The camera looks for the boxes at that many places on each side of a square, that far from it in metres.
        private const int SideCount = 5;
        private const float MixDistance = 1.5f;

        private readonly Texture[] ArrayView;
        // The smallest boxes come first, and hide the others.
        private readonly BoundingBox[] ArrayBox;
        private readonly int[] ArrayBoxView;
        private readonly int[] ArrayFoundCount;

        #region Properties

        public Texture First { get; private set; }
        public Texture Second { get; private set; }
        // How much of the first one is seen.
        public Vector4 Mix { get; private set; }

        #endregion

        public StageViews(JsonNode Textures, JsonNode Values, string FolderPath, StagePictures Pictures)
        {
            JsonArray ListView = Textures["Views"].AsArray();
            ArrayView = new Texture[ListView.Count];
            for (int V = 0; V < ArrayView.Length; V++)
            {
                ArrayView[V] = Pictures.Read(Path.Combine(FolderPath, ListView[V].GetValue<string>()));
            }

            float[] ArrayNumber = StagePlace.ReadNumbers(Values, "ViewPlaces");
            ArrayBox = new BoundingBox[ArrayNumber.Length / BoxNumberCount];
            ArrayBoxView = new int[ArrayBox.Length];
            for (int B = 0; B < ArrayBox.Length; B++)
            {
                int FirstNumber = B * BoxNumberCount;
                Vector3 Middle = new Vector3(ArrayNumber[FirstNumber], ArrayNumber[FirstNumber + 1], ArrayNumber[FirstNumber + 2]);
                Vector3 HalfSize = new Vector3(ArrayNumber[FirstNumber + 3], ArrayNumber[FirstNumber + 4], ArrayNumber[FirstNumber + 5]);
                ArrayBox[B] = new BoundingBox(Middle - HalfSize, Middle + HalfSize);
                ArrayBoxView[B] = Convert.ToInt32(ArrayNumber[FirstNumber + 6]);
            }

            ArrayFoundCount = new int[ArrayView.Length];
            Read(Vector3.Zero);
        }

        /// <summary>
        /// Finds what the scenery shows. It only depends on where the camera is, so that a scene looks the same each time it is played.
        /// </summary>
        public void Read(Vector3 CameraPosition)
        {
            Array.Clear(ArrayFoundCount, 0, ArrayFoundCount.Length);
            for (int X = 0; X < SideCount; X++)
            {
                for (int Z = 0; Z < SideCount; Z++)
                {
                    Vector3 Offset = new Vector3(X - SideCount / 2, 0, Z - SideCount / 2) * MixDistance / (SideCount / 2);
                    int BoxIndex = FindBox(CameraPosition + Offset);
                    if (BoxIndex >= 0)
                    {
                        ArrayFoundCount[ArrayBoxView[BoxIndex]]++;
                    }
                }
            }

            int FirstView = FindMost(-1);
            int SecondView = FindMost(FirstView);
            First = ArrayView[FirstView];
            Second = ArrayView[SecondView];
            float FoundCount = Math.Max(1, ArrayFoundCount[FirstView] + ArrayFoundCount[SecondView]);
            Mix = new Vector4(Math.Max(1, ArrayFoundCount[FirstView]) / FoundCount, 0, 0, 0);
        }

        private int FindBox(Vector3 Position)
        {
            for (int B = 0; B < ArrayBox.Length; B++)
            {
                if (ArrayBox[B].Contains(Position) != ContainmentType.Disjoint)
                {
                    return B;
                }
            }

            return -1;
        }

        // The view that was found the most often beside another one; the last one, which is the widest, when there is no other.
        private int FindMost(int LeftOutView)
        {
            int MostView = ArrayView.Length - 1;
            int MostCount = 0;
            for (int V = 0; V < ArrayView.Length; V++)
            {
                if (V != LeftOutView && ArrayFoundCount[V] > MostCount)
                {
                    MostView = V;
                    MostCount = ArrayFoundCount[V];
                }
            }

            return MostView;
        }
    }
}
