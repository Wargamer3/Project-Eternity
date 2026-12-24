using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The sphere that holds a map model whichever way its nodes turn on themselves (CMapParts::InsideScreen's box): a part out of the view is not
    /// drawn. It goes with its model.
    /// </summary>
    public class ModelBounds
    {
        private static readonly ConditionalWeakTable<Animated3DModel, ModelBounds> TableBoundsByModel = new ConditionalWeakTable<Animated3DModel, ModelBounds>();

        private readonly BoundingSphere Bounds;

        private ModelBounds(BoundingSphere Bounds)
        {
            this.Bounds = Bounds;
        }

        /// <summary>
        /// Keeps the bounds of a model made from Root.
        /// </summary>
        public static void Add(Animated3DModel Model, ModelRoot Root)
        {
            TableBoundsByModel.AddOrUpdate(Model, new ModelBounds(TownModelLight.GetBounds(Root)));
        }

        /// <summary>
        /// The bounds kept for the model.
        /// </summary>
        public static ModelBounds Get(Animated3DModel Model)
        {
            ModelBounds Bounds;
            TableBoundsByModel.TryGetValue(Model, out Bounds);
            return Bounds;
        }

        /// <summary>
        /// The sphere of the model placed at World.
        /// </summary>
        public BoundingSphere GetPlaced(Matrix World)
        {
            return Bounds.Transform(World);
        }

        /// <summary>
        /// Whether the model placed at World can show in the picture.
        /// </summary>
        public bool IsInView(Matrix World, Matrix View, Matrix Projection)
        {
            return TownModelLight.IsInView(Bounds, World, View, Projection);
        }
    }
}
