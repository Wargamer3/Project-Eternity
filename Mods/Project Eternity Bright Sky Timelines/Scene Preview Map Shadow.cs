using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The shadows of the houses, trees and walls of a preview's map, from the file next to the map's model: "Map shadow.glb" for "Map.glb". Each of its nodes
    /// is a part of the map at its place, named "shadow" for what it drops away from the light and "shade" for what it always darkens.
    /// </summary>
    public class ScenePreviewMapShadow
    {
        private const string FileEnd = " shadow";
        private const string ShadeName = "shade";

        /// <summary>
        /// As the game draws all of a map at once.
        /// </summary>
        private const float NoLimit = 100000f;

        public readonly string MapModelPath;
        private readonly List<Vector3> ListPlace;
        private readonly List<bool> ListIsShade;
        private readonly List<List<Vector3>> ListCorner;

        /// <summary>
        /// What each part drops along BuiltDirection.
        /// </summary>
        private readonly List<List<Vector3>> ListVolumeCorner;
        private Vector3 BuiltDirection;

        /// <summary>
        /// MapModelPath is the map's model, from the content folder. A map without such a file casts none.
        /// </summary>
        public ScenePreviewMapShadow(string MapModelPath)
        {
            this.MapModelPath = MapModelPath;
            ListPlace = new List<Vector3>();
            ListIsShade = new List<bool>();
            ListCorner = new List<List<Vector3>>();
            ListVolumeCorner = new List<List<Vector3>>();
            BuiltDirection = Vector3.Zero;
            string ShadowPath = EditedScene.ContentFolder + Path.ChangeExtension(MapModelPath, null) + FileEnd + BrightSkyContent.ModelExtension;
            if (!File.Exists(ShadowPath))
            {
                return;
            }

            foreach (Node ActiveNode in ModelRoot.Load(ShadowPath).LogicalNodes)
            {
                if (ActiveNode.Mesh != null)
                {
                    AddPart(ActiveNode);
                }
            }
        }

        /// <summary>
        /// Draws them as the game does for that map: the near parts', then the far ones', fainter.
        /// </summary>
        public void Draw(DungeonShadows Shadows, DungeonPartSet MapSet, Vector3 Direction, Matrix View, Matrix Projection)
        {
            if (ListPlace.Count == 0)
            {
                return;
            }

            if (BuiltDirection != Direction)
            {
                Build(Direction);
            }

            if (MapSet.ShadowLevel > 0)
            {
                Draw(Shadows, View, Projection, -NoLimit, MapSet.ShadowNear, MapSet.ShadowNearShade);
            }

            if (MapSet.ShadowLevel > 1)
            {
                Draw(Shadows, View, Projection, MapSet.ShadowNear, MapSet.ShadowFar, MapSet.ShadowFarShade);
            }
        }

        private void Draw(DungeonShadows Shadows, Matrix View, Matrix Projection, float Near, float Far, int TakenShade)
        {
            Shadows.Begin();
            for (int P = 0; P < ListPlace.Count; ++P)
            {
                float Depth = -Vector3.Transform(ListPlace[P], View).Z;
                if (Depth <= Near || Depth >= Far)
                {
                    continue;
                }

                if (ListIsShade[P])
                {
                    Shadows.AddShade(ListCorner[P]);
                }
                else
                {
                    Shadows.AddVolume(ListVolumeCorner[P]);
                }
            }

            Shadows.DrawMap(View, Projection, DungeonShadows.GetKeptColor(TakenShade));
        }

        private void Build(Vector3 Direction)
        {
            BuiltDirection = Direction;
            for (int P = 0; P < ListPlace.Count; ++P)
            {
                ListVolumeCorner[P].Clear();
                if (!ListIsShade[P])
                {
                    DungeonShadows.AddFarSidePrisms(ListCorner[P], Direction, ListPlace[P].Y - PlacedPartShadow.ShadowDrop, ListVolumeCorner[P]);
                }
            }
        }

        private void AddPart(Node PartNode)
        {
            Matrix World = ShadowMesh.ToXna(PartNode.WorldMatrix);
            List<Vector3> ListPartCorner = new List<Vector3>();
            foreach (MeshPrimitive ActivePrimitive in PartNode.Mesh.Primitives)
            {
                IList<System.Numerics.Vector3> ListPosition = ActivePrimitive.GetVertexAccessor("POSITION").AsVector3Array();
                foreach (uint Corner in ActivePrimitive.GetIndices())
                {
                    System.Numerics.Vector3 Position = ListPosition[(int)Corner];
                    ListPartCorner.Add(Vector3.Transform(new Vector3(Position.X, Position.Y, Position.Z), World));
                }
            }

            ListPlace.Add(World.Translation);
            ListIsShade.Add(PartNode.Name == ShadeName);
            ListCorner.Add(ListPartCorner);
            ListVolumeCorner.Add(new List<Vector3>());
        }
    }
}
