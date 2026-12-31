using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The grounds of a world: those the terrain is made of, and the layers laid over it. Each one has its own picture, size and color.
    public sealed class WorldGrounds
    {
        // What the terrain is made of. Height Triplanar.fx knows them by the same numbers.
        public enum Roles { Grass, Earth, MountainShapes, Sand, BeachSand, DampSand, Rock, Snow }

        public const int RoleCount = 8;
        // The shader has room for this many layers.
        public const int MostLayers = 7;

        // One for each of the roles, in their order.
        public readonly List<GroundMaterial> ListRole;
        public readonly List<GroundLayer> ListLayer;
        // Goes up each time one of them changes, for what was made from them.
        public int Revision { get; private set; }

        public WorldGrounds()
        {
            ListRole = new List<GroundMaterial>();
            ListRole.Add(new GroundMaterial("Grass", new Vector2(54f, 60f)));
            ListRole.Add(new GroundMaterial("Earth", new Vector2(96f)));
            ListRole.Add(new GroundMaterial("Mountain Shapes", new Vector2(1600f)));
            ListRole.Add(new GroundMaterial("Sand", new Vector2(80f)));
            ListRole.Add(new GroundMaterial("Beach Sand", new Vector2(80f)));
            ListRole.Add(new GroundMaterial("Damp Sand", new Vector2(80f)));
            ListRole.Add(new GroundMaterial("Rock", new Vector2(224f)));
            ListRole.Add(new GroundMaterial("Snow", new Vector2(64f)));
            ListLayer = new List<GroundLayer>();
            ListLayer.Add(new GroundLayer("Moss", GroundLayer.Blendings.Stains, new GroundMaterial("Moss", new Vector2(512f))));
            ListLayer.Add(new GroundLayer("Sand", GroundLayer.Blendings.Covers, new GroundMaterial("Sand", new Vector2(80f))));
            ListLayer.Add(new GroundLayer("Ash", GroundLayer.Blendings.Covers, new GroundMaterial("Ash", new Vector2(160f))));
            GroundMaterial Lava = new GroundMaterial("Lava", new Vector2(320f));
            Lava.Glow = 1f;
            ListLayer.Add(new GroundLayer("Lava", GroundLayer.Blendings.Covers, Lava));
        }

        public void NoteChange()
        {
            Revision++;
        }

        public GroundMaterial GetMaterial(Roles Role)
        {
            return ListRole[(int)Role];
        }

        public void Read(BinaryReader BR)
        {
            for (int R = 0; R < RoleCount; R++)
            {
                ListRole[R] = new GroundMaterial(BR);
            }

            ListLayer.Clear();
            int LayerCount = BR.ReadInt32();
            for (int L = 0; L < LayerCount; L++)
            {
                ListLayer.Add(new GroundLayer(BR));
            }

            NoteChange();
        }

        public void Write(BinaryWriter BW)
        {
            foreach (GroundMaterial SavedMaterial in ListRole)
            {
                SavedMaterial.Write(BW);
            }

            BW.Write(ListLayer.Count);
            foreach (GroundLayer SavedLayer in ListLayer)
            {
                SavedLayer.Write(BW);
            }
        }
    }
}
