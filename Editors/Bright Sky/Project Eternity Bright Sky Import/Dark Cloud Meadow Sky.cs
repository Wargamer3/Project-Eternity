using System.IO;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Schema2;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// The colours the opening gives the sky dome of the meadow Toan wakes on, over those of its file (SkyColor, game/title/op_d.cpp): blue above
    /// and white at the bottom. They are written over 255, where the game counts them over 128; the scene draws the dome that much brighter.
    /// </summary>
    public static class DarkCloudMeadowSky
    {
        public const string ModelPath = "opdat/norn4/seirei2.pak__e01s05_0.mds.glb";
        private const string PositionAttribute = "POSITION";
        private const string ColorAttribute = "COLOR_0";
        private const float MiddleHeight = 750f;

        private static readonly Vector4 TopColor = new Vector4(50f / 255f, 100f / 255f, 1f, 1f);
        private static readonly Vector4 BottomColor = Vector4.One;

        public static void Recolor(string SkyPath)
        {
            if (!File.Exists(SkyPath))
            {
                return;
            }

            ModelRoot Root = ModelRoot.Load(SkyPath);
            foreach (Mesh ActiveMesh in Root.LogicalMeshes)
            {
                foreach (MeshPrimitive ActivePrimitive in ActiveMesh.Primitives)
                {
                    IList<Vector3> ListPosition = ActivePrimitive.GetVertexAccessor(PositionAttribute).AsVector3Array();
                    IList<Vector4> ListColor = ActivePrimitive.GetVertexAccessor(ColorAttribute).AsColorArray();
                    for (int V = 0; V < ListPosition.Count; ++V)
                    {
                        if (ListPosition[V].Y > MiddleHeight)
                        {
                            ListColor[V] = TopColor;
                        }
                        else
                        {
                            ListColor[V] = BottomColor;
                        }
                    }
                }
            }

            Root.SaveGLB(SkyPath);
        }
    }
}
