using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A character a game lends to the scene the Scene Workbench edits: where it stood when the scene took it, and what its body can play and wear.
    /// </summary>
    public sealed class SceneViewCharacter
    {
        public readonly string WorldName;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly Vector3 Scale;
        public readonly List<string> ListClip;
        public readonly Dictionary<string, double> DicSecondsByClip;
        public readonly List<string> ListMaterialName;
        // Each name followed by those attached to it, as IPosedModel gives them, and the node each one stands for.
        public readonly List<string> ListNodeName;
        public readonly Dictionary<string, int> DicNodeIndexByName;
        // The node each node is attached to; -1 for one of its own.
        public readonly List<int> ListHoldingNode;

        // Nobody answers to that name yet: a body without anything to pose.
        public SceneViewCharacter(string WorldName)
        {
            this.WorldName = WorldName;
            Rotation = Quaternion.Identity;
            Scale = Vector3.One;
            ListClip = new List<string>();
            DicSecondsByClip = new Dictionary<string, double>();
            ListMaterialName = new List<string>();
            ListNodeName = new List<string>();
            DicNodeIndexByName = new Dictionary<string, int>();
            ListHoldingNode = new List<int>();
        }

        // Read before the scene moves the character.
        public SceneViewCharacter(CinematicWorldCharacter LentCharacter)
        {
            WorldName = LentCharacter.Name;
            Position = LentCharacter.Position;
            Rotation = LentCharacter.Rotation;
            Scale = LentCharacter.Scale;
            IPosedModel Body = LentCharacter.Model;
            ListClip = new List<string>(Body.AnimationNames);
            DicSecondsByClip = new Dictionary<string, double>();
            foreach (string Clip in ListClip)
            {
                DicSecondsByClip[Clip] = Body.AnimationDuration(Clip);
            }

            ListMaterialName = Body.GetMaterialNames();
            ListNodeName = Body.GetNodeNames();
            DicNodeIndexByName = new Dictionary<string, int>();
            foreach (string NodeName in ListNodeName)
            {
                DicNodeIndexByName.Add(NodeName, Body.GetAttachedNodes(new List<string> { NodeName })[0]);
            }

            ListHoldingNode = new List<int>();
            foreach (int NodeIndex in Body.GetAttachedNodes(new List<string>()))
            {
                ListHoldingNode.Add(Body.GetHoldingNode(NodeIndex));
            }
        }

        public SceneViewCharacter(BinaryReader BR)
        {
            WorldName = BR.ReadString();
            Position = SceneViewRequest.ReadVector(BR);
            Vector3 RotationAxis = SceneViewRequest.ReadVector(BR);
            Rotation = new Quaternion(RotationAxis, BR.ReadSingle());
            Scale = SceneViewRequest.ReadVector(BR);
            ListClip = new List<string>();
            DicSecondsByClip = new Dictionary<string, double>();
            int ClipCount = BR.ReadInt32();
            for (int C = 0; C < ClipCount; C++)
            {
                string Clip = BR.ReadString();
                ListClip.Add(Clip);
                DicSecondsByClip[Clip] = BR.ReadDouble();
            }

            ListMaterialName = new List<string>();
            int MaterialCount = BR.ReadInt32();
            for (int M = 0; M < MaterialCount; M++)
            {
                ListMaterialName.Add(BR.ReadString());
            }

            ListNodeName = new List<string>();
            DicNodeIndexByName = new Dictionary<string, int>();
            int NodeNameCount = BR.ReadInt32();
            for (int N = 0; N < NodeNameCount; N++)
            {
                string NodeName = BR.ReadString();
                ListNodeName.Add(NodeName);
                DicNodeIndexByName.Add(NodeName, BR.ReadInt32());
            }

            ListHoldingNode = new List<int>();
            int NodeCount = BR.ReadInt32();
            for (int N = 0; N < NodeCount; N++)
            {
                ListHoldingNode.Add(BR.ReadInt32());
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(WorldName);
            SceneViewRequest.WriteVector(BW, Position);
            SceneViewRequest.WriteVector(BW, new Vector3(Rotation.X, Rotation.Y, Rotation.Z));
            BW.Write(Rotation.W);
            SceneViewRequest.WriteVector(BW, Scale);
            BW.Write(ListClip.Count);
            foreach (string Clip in ListClip)
            {
                BW.Write(Clip);
                BW.Write(DicSecondsByClip[Clip]);
            }

            BW.Write(ListMaterialName.Count);
            foreach (string MaterialName in ListMaterialName)
            {
                BW.Write(MaterialName);
            }

            BW.Write(ListNodeName.Count);
            foreach (string NodeName in ListNodeName)
            {
                BW.Write(NodeName);
                BW.Write(DicNodeIndexByName[NodeName]);
            }

            BW.Write(ListHoldingNode.Count);
            foreach (int HoldingNode in ListHoldingNode)
            {
                BW.Write(HoldingNode);
            }
        }
    }
}
