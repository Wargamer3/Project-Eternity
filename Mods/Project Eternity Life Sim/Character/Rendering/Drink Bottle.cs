using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class DrinkBottle
    {
        internal const float MouthpieceHeight = .104f;
        const string ModelPath = "Content/Life Sim/Characters/Props/Drink Bottle.glb";

        internal static void Draw(GraphicsDevice Device, PlayerCharacter Owner, Matrix View, Matrix Projection, Matrix BodyWorld)
        {
            if (!Owner.Inventory.IsCarrying(OrderAleAction.Ale))
            {
                return;
            }

            GltfModel Body = Owner.Animation.BodyModel;
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device, Body.ModelContent);
            if (!Resources.DicPlacedModel.TryGetValue(ModelPath, out LifeSimModel Bottle))
            {
                if (!File.Exists(ModelPath))
                {
                    return;
                }

                Bottle = new LifeSimModel(Device, Resources.Content, ModelPath, false);
                Resources.DicPlacedModel.Add(ModelPath, Bottle);
                Resources.PlacedModelLoads++;
            }

            Bottle.Light = Body.Light;
            Bottle.Draw(View, Projection, GetWorld(Body, BodyWorld));
        }

        // Bottle dimensions are metres; the palm landmarks supply the character's scale.
        public static Matrix GetWorld(GltfModel Body, Matrix BodyWorld)
        {
            IReadOnlyList<NodeInstance> ListNodes = Body.Armature.LogicalNodes;
            Vector3 Hand = Point(ListNodes, "RightHand");
            Vector3 Forward = Point(ListNodes, "RightHandMiddle1") - Hand;
            float Scale = Forward.Length() / .10987182f;
            Forward.Normalize();
            Vector3 Up = Point(ListNodes, "RightHandIndex1") - Point(ListNodes, "RightHandPinky1");
            Up -= Forward * Vector3.Dot(Up, Forward);
            Up.Normalize();
            Vector3 Right = Vector3.Cross(-Forward, Up);
            Matrix Grip = Matrix.Identity;
            Grip.Right = Right;
            Grip.Up = Up;
            Grip.Backward = Forward;
            Grip.Translation = Hand + (Right * .035f + Forward * .085f) * Scale;
            return Matrix.CreateScale(Scale) * Grip * BodyWorld;
        }

        static Vector3 Point(IReadOnlyList<NodeInstance> ListNodes, string Name)
        {
            System.Numerics.Vector3 Position = ListNodes[SeatMotion.Find(ListNodes, Name)].ModelMatrix.Translation;
            return new Vector3(Position.X, Position.Y, Position.Z);
        }
    }
}
