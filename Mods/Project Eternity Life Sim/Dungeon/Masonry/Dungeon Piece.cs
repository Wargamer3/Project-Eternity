using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A model dungeons are built with. Its bounds, in the model's own meters, are what takes the size of the place it fills; the model may reach past them.
    public sealed class DungeonPiece
    {
        // Seen only where the model is missing.
        static readonly Vector3 StoneColor = new Vector3(0.36f, 0.35f, 0.34f);

        readonly string ModelPath;
        readonly BoundingBox Bounds;
        // The boxes that stop people, in the model's meters. Empty for the bounds themselves.
        readonly List<BoundingBox> ListBarrier;

        public DungeonPiece(string ModelPath, BoundingBox Bounds)
        {
            this.ModelPath = ModelPath;
            this.Bounds = Bounds;
            ListBarrier = new List<BoundingBox>();
        }

        // Centered on its place, from its foot up.
        public DungeonPiece(string ModelPath, float Width, float Height, float Length)
            : this(ModelPath, new BoundingBox(new Vector3(Width * -0.5f, 0f, Length * -0.5f), new Vector3(Width * 0.5f, Height, Length * 0.5f)))
        {
        }

        public DungeonPiece AddBarrier(Vector3 Min, Vector3 Max)
        {
            ListBarrier.Add(new BoundingBox(Min, Max));
            return this;
        }

        public void Register(Dictionary<string, SurfaceItem> DicFittedModels)
        {
            SurfaceItem Surface = new SurfaceItem();
            Surface.ModelSize = Bounds.Max - Bounds.Min;
            if (ListBarrier.Count > 0)
            {
                Surface.CollisionBounds = ListBarrier.ToArray();
            }

            DicFittedModels.Add(ModelPath, Surface);
        }

        // At the size of the model's bounds.
        public BuildingItem Create(BuildingKind Kind, Vector2 Center, float Level, float Angle)
        {
            BuildingItem Stone = new BuildingItem();
            Stone.Kind = Kind;
            Stone.FitModel(ModelPath, Vector3.Zero, Bounds.Min, Bounds.Max, Angle, StoneColor);
            Stone.Position = new Vector3(Center, Level);
            return Stone;
        }

        public BuildingItem Create(BuildingKind Kind, Vector2 Center, float Level, float Angle, float Width, float Height, float Length)
        {
            BuildingItem Stone = Create(Kind, Center, Level, Angle);
            Stone.Width = Width;
            Stone.Height = Height;
            Stone.Length = Length;
            return Stone;
        }

        // Behind the line people see its front on.
        public BuildingItem CreateBehind(BuildingKind Kind, Vector2 FrontCenter, Vector2 Facing, float Level, float Width, float Height, float Length)
        {
            return Create(Kind, FrontCenter - Facing * Length * 0.5f, Level, DungeonKit.GetAngle(Facing), Width, Height, Length);
        }
    }
}
