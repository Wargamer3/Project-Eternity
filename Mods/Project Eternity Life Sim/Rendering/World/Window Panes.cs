using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The windows of the houses nobody sees into: at night, some of them shine as if a lamp burned behind their curtains. Each window of a model has a number,
    /// each placed house has one too, and both together say how late the window stays lit. Lit Windows.fxh reads them near the eye and far from it.
    /// </summary>
    public static class WindowPanes
    {
        // The numbers go from 0 to this one, without it. One fits in the alpha of a vertex color, which opaque glass has no use for.
        private const int NumberCount = 250;
        // What a pane without a number holds.
        private const int NoNumber = 255;
        // It shares no divisor with NumberCount, so that the windows of a house have numbers far apart.
        private const int NumberStep = 97;
        private const string GlassSuffix = "Glass";
        // The panes this close to each other, in the meters of the model, are the same window.
        private const float SameWindowGap = 0.15f;
        // The share of the windows that shine when everybody is home and awake.
        private const float EveningShare = 0.6f;
        // The share of those that are left late at night, and before the sunrise.
        private const float NightShare = 0.12f;
        private const float MorningShare = 0.45f;

        // The windows whose rank is under this one shine.
        public static float LitRankCount { get; private set; }

        public static void Follow(WorldClock Clock)
        {
            float Hour = Convert.ToSingle(Clock.Hour) * 24f / Math.Max(1f, Clock.HoursInDay);
            // The lamps come on one after the other from just before the sunset.
            float Darkness = MathHelper.Clamp((0.12f - SkyDraw.SunDirection.Y) / 0.24f, 0f, 1f);
            LitRankCount = NumberCount * EveningShare * GetWakingShare(Hour) * Darkness;
        }

        private static float GetWakingShare(float Hour)
        {
            if (Hour >= 12f)
            {
                return MathHelper.Lerp(1f, NightShare, MathHelper.Clamp((Hour - 21.5f) / 3.5f, 0f, 1f));
            }
            if (Hour < 1f)
            {
                return MathHelper.Lerp(1f, NightShare, MathHelper.Clamp((Hour + 2.5f) / 3.5f, 0f, 1f));
            }

            return MathHelper.Lerp(NightShare, MorningShare, MathHelper.Clamp((Hour - 4.5f) / 2f, 0f, 1f));
        }

        // Glass that lets nobody see through it stands for a closed room. Glass that shines by itself is a lamp.
        private static bool IsWindow(Material Glass)
        {
            if (Glass == null || Glass.Name == null || Glass.Alpha != AlphaMode.OPAQUE || !Glass.Name.EndsWith(GlassSuffix, StringComparison.Ordinal))
            {
                return false;
            }

            System.Nullable<MaterialChannel> Emission = Glass.FindChannel("Emissive");
            return !Emission.HasValue || Emission.Value.Color.X + Emission.Value.Color.Y + Emission.Value.Color.Z <= 0f;
        }

        // Whether NumberPanes gave a number to the vertices with this material.
        public static bool HasNumbers(GltfMaterialData Glass, bool HasTransparentColor)
        {
            return HasTransparentColor && Glass.Alpha == AlphaMode.OPAQUE && Glass.Name.EndsWith(GlassSuffix, StringComparison.Ordinal);
        }

        // Numbers the windows of a loaded model, not of its file. A window keeps its number in all the detail levels of the model.
        public static void NumberPanes(ModelRoot Root)
        {
            List<System.Numerics.Vector3> ListCenter = new List<System.Numerics.Vector3>();
            foreach (Node SceneNode in Node.Flatten(Root.DefaultScene))
            {
                foreach (MeshPrimitive Glass in GetGlass(SceneNode))
                {
                    foreach (WindowPaneGroup Window in WindowPaneGroup.Read(Glass, SceneNode.WorldMatrix, SameWindowGap))
                    {
                        ListCenter.Add(Window.GetCenter());
                    }
                }
            }

            if (ListCenter.Count == 0)
            {
                return;
            }

            foreach (Node MeshNode in Root.LogicalNodes)
            {
                foreach (MeshPrimitive Glass in GetGlass(MeshNode))
                {
                    List<WindowPaneGroup> ListWindow = WindowPaneGroup.Read(Glass, MeshNode.WorldMatrix, SameWindowGap);
                    foreach (WindowPaneGroup Window in ListWindow)
                    {
                        Window.Number = GetNearestIndex(ListCenter, Window.GetCenter()) * NumberStep % NumberCount;
                    }

                    WindowPaneGroup.WriteNumbers(Glass, ListWindow);
                }
            }
        }

        private static int GetNearestIndex(List<System.Numerics.Vector3> ListCenter, System.Numerics.Vector3 Center)
        {
            int Nearest = 0;
            float NearestDistance = float.MaxValue;
            for (int C = 0; C < ListCenter.Count; C++)
            {
                float Distance = System.Numerics.Vector3.DistanceSquared(ListCenter[C], Center);
                if (Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    Nearest = C;
                }
            }

            return Nearest;
        }

        private static List<MeshPrimitive> GetGlass(Node MeshNode)
        {
            List<MeshPrimitive> ListGlass = new List<MeshPrimitive>();
            if (MeshNode.Mesh == null)
            {
                return ListGlass;
            }

            foreach (MeshPrimitive Primitive in MeshNode.Mesh.Primitives)
            {
                if (IsWindow(Primitive.Material))
                {
                    ListGlass.Add(Primitive);
                }
            }

            return ListGlass;
        }

        // A number of its own for each placed house, the same each time the game reads it.
        public static int GetHouseNumber(Structure House, PlacedPiece Piece)
        {
            double PlaceX = Piece.Position.X;
            double PlaceZ = Piece.Position.Y;
            if (House != null)
            {
                PlaceX += House.OriginX;
                PlaceZ += House.OriginY;
            }

            unchecked
            {
                int Mixed = Convert.ToInt32(Math.Floor(PlaceX)) * 73856093 ^ Convert.ToInt32(Math.Floor(PlaceZ)) * 19349663;
                return ((Mixed >> 8) & 0xFFFFFF) % NumberCount;
            }
        }

        // The same as GetWindowRank in Lit Windows.fxh.
        public static int GetRank(int PaneNumber, int HouseNumber)
        {
            if (PaneNumber >= NumberCount)
            {
                return NoNumber;
            }

            // In some of the houses, people go to bed early.
            int Haste = Math.Max(1, HouseNumber % 4);
            return Math.Min((PaneNumber + HouseNumber) % NumberCount * Haste, NumberCount - 1);
        }
    }
}
