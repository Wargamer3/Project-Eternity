using System;
using System.Collections.Generic;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Adds the motions of an export to another of the same model: the game loads several packs of motions on one character (_LOAD_MOTION).
    /// </summary>
    public static class ModelMotions
    {
        /// <summary>
        /// The motions of SourceRoot from FirstMotion, after the ones Root has. The nodes of both are the same, by their names.
        /// </summary>
        public static void Add(ModelRoot Root, ModelRoot SourceRoot, int FirstMotion)
        {
            Dictionary<string, Node> DicNodeByName = new Dictionary<string, Node>();
            foreach (Node ActiveNode in Root.LogicalNodes)
            {
                if (ActiveNode.Name != null && !DicNodeByName.ContainsKey(ActiveNode.Name))
                {
                    DicNodeByName.Add(ActiveNode.Name, ActiveNode);
                }
            }

            for (int M = FirstMotion; M < SourceRoot.LogicalAnimations.Count; ++M)
            {
                Animation SourceMotion = SourceRoot.LogicalAnimations[M];
                Animation NewMotion = Root.CreateAnimation(Root.LogicalAnimations.Count + " " + SourceMotion.Name);
                foreach (AnimationChannel SourceChannel in SourceMotion.Channels)
                {
                    Node TargetNode;
                    if (SourceChannel.TargetNode != null && SourceChannel.TargetNode.Name != null
                        && DicNodeByName.TryGetValue(SourceChannel.TargetNode.Name, out TargetNode))
                    {
                        AddChannel(NewMotion, SourceChannel, TargetNode);
                    }
                }
            }
        }

        private static void AddChannel(Animation NewMotion, AnimationChannel SourceChannel, Node TargetNode)
        {
            switch (SourceChannel.TargetNodePath)
            {
                case PropertyPath.translation:
                    Dictionary<float, System.Numerics.Vector3> DicTranslation = new Dictionary<float, System.Numerics.Vector3>();
                    foreach (ValueTuple<float, System.Numerics.Vector3> ActiveKey in SourceChannel.GetTranslationSampler().GetLinearKeys())
                    {
                        DicTranslation[ActiveKey.Item1] = ActiveKey.Item2;
                    }

                    NewMotion.CreateTranslationChannel(TargetNode, DicTranslation, true);
                    break;

                case PropertyPath.rotation:
                    Dictionary<float, System.Numerics.Quaternion> DicRotation = new Dictionary<float, System.Numerics.Quaternion>();
                    foreach (ValueTuple<float, System.Numerics.Quaternion> ActiveKey in SourceChannel.GetRotationSampler().GetLinearKeys())
                    {
                        DicRotation[ActiveKey.Item1] = ActiveKey.Item2;
                    }

                    NewMotion.CreateRotationChannel(TargetNode, DicRotation, true);
                    break;

                case PropertyPath.scale:
                    Dictionary<float, System.Numerics.Vector3> DicScale = new Dictionary<float, System.Numerics.Vector3>();
                    foreach (ValueTuple<float, System.Numerics.Vector3> ActiveKey in SourceChannel.GetScaleSampler().GetLinearKeys())
                    {
                        DicScale[ActiveKey.Item1] = ActiveKey.Item2;
                    }

                    NewMotion.CreateScaleChannel(TargetNode, DicScale, true);
                    break;
            }
        }
    }
}
