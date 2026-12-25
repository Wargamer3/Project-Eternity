using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The snap points authored in each model: the nodes whose name starts with "Socket", such as an empty named "Socket Lid" placed
    // in Blender. A model is read the first time the editor snaps to one of its pieces.
    public static class ModelSockets
    {
        public const string Prefix = "Socket";

        static readonly Dictionary<string, List<ModelSocket>> DicSocketsByModel;

        static ModelSockets()
        {
            DicSocketsByModel = new Dictionary<string, List<ModelSocket>>(StringComparer.OrdinalIgnoreCase);
        }

        public static List<ModelSocket> GetSockets(string Model)
        {
            List<ModelSocket> ListSockets;
            if (DicSocketsByModel.TryGetValue(Model, out ListSockets))
            {
                return ListSockets;
            }

            ListSockets = new List<ModelSocket>();
            string PathToModel = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Model);
            string Extension = Path.GetExtension(PathToModel);
            bool IsGltf = string.Equals(Extension, ".gltf", StringComparison.OrdinalIgnoreCase) || string.Equals(Extension, ".glb", StringComparison.OrdinalIgnoreCase);
            if (IsGltf && File.Exists(PathToModel))
            {
                ModelRoot Root = ModelShapeReader.Read(PathToModel);
                foreach (Node ActiveNode in Root.LogicalNodes)
                {
                    if (!string.IsNullOrEmpty(ActiveNode.Name) && ActiveNode.Name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        System.Numerics.Vector3 Point = ActiveNode.WorldMatrix.Translation;
                        ListSockets.Add(new ModelSocket(ActiveNode.Name, new Vector3(Point.X, Point.Y, Point.Z)));
                    }
                }
            }
            DicSocketsByModel.Add(Model, ListSockets);
            return ListSockets;
        }
    }
}
