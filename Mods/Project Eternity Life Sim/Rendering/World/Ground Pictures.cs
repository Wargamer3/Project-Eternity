using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The pictures of the grounds a world shows, and the table that tells Height Triplanar.fx which one each ground takes. A picture is a folder with three
    // square images of 1024 texels or more: its color, its relief as a normal map, and its surface, with how rough it is in red, what glows in blue and how
    // high it stands in alpha. Any folder added there can be chosen in the editor.
    public sealed class GroundPictures : IDisposable
    {
        public const string Folder = "Life Sim/Assets/Textures/Ground";
        public const string ColorFile = "Color";
        public const string NormalFile = "Normal";
        public const string SurfaceFile = "Surface";
        private const int Side = 1024;

        // The places of the grounds in the table of the shader: those every world has, its layers, the bed and the gravel of each of its waters, its roads.
        private const int FirstLayerGround = 8;
        private const int FirstBedGround = 16;
        private const int FirstGravelGround = 24;
        private const int FirstRoadGround = 32;
        private const int GroundCount = 40;

        // For a map without a saved world.
        private static readonly WorldGrounds CommonGrounds = new WorldGrounds();
        private static readonly WorldRoads CommonRoads = new WorldRoads();

        private readonly PictureArray Colors;
        private readonly PictureArray Normals;
        private readonly PictureArray Surfaces;
        // Every picture read so far, by its layer.
        private readonly List<GroundPicture> ListPicture;
        private readonly Vector4[] ArrayRepeat;
        private readonly Vector4[] ArrayTint;
        private readonly Vector4[] ArrayRoadEarth;
        // What the table was last made for.
        private Effect AppliedEffect;
        private WorldGrounds AppliedGrounds;
        private WorldWater AppliedWater;
        private int AppliedRevision;

        public GroundPictures()
        {
            Colors = new PictureArray(Side);
            Normals = new PictureArray(Side);
            Surfaces = new PictureArray(Side);
            ListPicture = new List<GroundPicture>();
            ArrayRepeat = new Vector4[GroundCount];
            ArrayTint = new Vector4[GroundCount];
            ArrayRoadEarth = new Vector4[GroundCount - FirstRoadGround];
        }

        public static string GetAsset(string Picture, string PictureFile)
        {
            return Folder + "/" + Picture + "/" + PictureFile;
        }

        // The pictures a ground can take, by name.
        public static List<string> GetPictureNames()
        {
            List<string> ListName = new List<string>();
            foreach (string PicturePath in Directory.GetDirectories(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", Folder)))
            {
                ListName.Add(Path.GetFileName(PicturePath));
            }

            ListName.Sort(StringComparer.OrdinalIgnoreCase);
            return ListName;
        }

        // The grounds of the open world.
        public static WorldGrounds GetGrounds()
        {
            if (WorldStream.Slot == null)
            {
                return CommonGrounds;
            }

            return WorldStream.Slot.Grounds;
        }

        public static WorldRoads GetRoads()
        {
            if (WorldStream.Slot == null)
            {
                return CommonRoads;
            }

            return WorldStream.Slot.Roads;
        }

        // How many times the grounds, the waters and the roads of the open world changed, and which layers it uses.
        public static int GetRevision()
        {
            int Revision = GetGrounds().Revision + WorldWater.GetCurrent().Revision + GetRoads().Revision;
            if (WorldStream.Slot != null)
            {
                Revision += WorldStream.Slot.Meadows.LayerRevision;
            }

            return Revision;
        }

        public GroundPicture GetPicture(string Name)
        {
            foreach (GroundPicture ReadPicture in ListPicture)
            {
                if (ReadPicture.Name == Name)
                {
                    return ReadPicture;
                }
            }

            PicturePixels ColorPixels = new PicturePixels(GetAsset(Name, ColorFile));
            PicturePixels SurfacePixels = new PicturePixels(GetAsset(Name, SurfaceFile));
            GroundPicture NewPicture = new GroundPicture(Name, Colors.AddPicture(ColorPixels), ColorPixels, SurfacePixels);
            Normals.AddPicture(new PicturePixels(GetAsset(Name, NormalFile)));
            Surfaces.AddPicture(SurfacePixels);
            ListPicture.Add(NewPicture);
            return NewPicture;
        }

        // The color a ground has from far away.
        public Vector3 GetAverageColor(GroundMaterial Material)
        {
            return GetPicture(Material.Picture).AverageColor * Material.Tint;
        }

        // Gives the shader the grounds of the open world, once after each change.
        public void Apply(Effect Shade)
        {
            WorldGrounds Grounds = GetGrounds();
            WorldWater Water = WorldWater.GetCurrent();
            int Revision = GetRevision();
            if (Shade == AppliedEffect && Grounds == AppliedGrounds && Water == AppliedWater && Revision == AppliedRevision)
            {
                return;
            }

            AppliedEffect = Shade;
            AppliedGrounds = Grounds;
            AppliedWater = Water;
            AppliedRevision = Revision;
            FillTable(Grounds, Water, GetRoads());
            Shade.Parameters["GroundColors"].SetValue(Colors.GetTexture(Shade.GraphicsDevice));
            Shade.Parameters["GroundNormals"].SetValue(Normals.GetTexture(Shade.GraphicsDevice));
            Shade.Parameters["GroundSurfaces"].SetValue(Surfaces.GetTexture(Shade.GraphicsDevice));
            Shade.Parameters["GroundRepeat"].SetValue(ArrayRepeat);
            Shade.Parameters["GroundTint"].SetValue(ArrayTint);
            Shade.Parameters["RoadEarth"].SetValue(ArrayRoadEarth);
            Shade.Parameters["LayerCount"].SetValue(Grounds.ListLayer.Count);
        }

        private void FillTable(WorldGrounds Grounds, WorldWater Water, WorldRoads Roads)
        {
            GroundPicture[] ArrayReliefPicture = new GroundPicture[WorldGrounds.RoleCount];
            Vector2[] ArrayReliefRepeat = new Vector2[WorldGrounds.RoleCount];
            for (int R = 0; R < WorldGrounds.RoleCount; R++)
            {
                SetGround(R, Grounds.ListRole[R], 0f);
                ArrayReliefPicture[R] = GetPicture(Grounds.ListRole[R].Picture);
                ArrayReliefRepeat[R] = Grounds.ListRole[R].Repeat;
            }

            TerrainMaterials.HoldRelief(ArrayReliefPicture, ArrayReliefRepeat);
            for (int L = 0; L < Grounds.ListLayer.Count; L++)
            {
                // A layer that no place of the world has is not read. The brush asks for it before it paints with it.
                if (WorldStream.Slot == null || !WorldStream.Slot.Meadows.UsesLayer(L))
                {
                    continue;
                }

                SetGround(FirstLayerGround + L, Grounds.ListLayer[L].Material, Convert.ToSingle(Grounds.ListLayer[L].Blending));
            }

            for (int W = 0; W < Water.ListLook.Count; W++)
            {
                SetGround(FirstBedGround + W, Water.ListLook[W].Bed, Water.ListLook[W].BedShare);
                SetGround(FirstGravelGround + W, Water.ListLook[W].Gravel, 0f);
            }

            for (int K = 0; K < WorldRoads.KindCount; K++)
            {
                SetGround(FirstRoadGround + K, Roads.ListLook[K].Material, Roads.ListLook[K].MiddleGrass);
                ArrayRoadEarth[K] = new Vector4(Roads.ListLook[K].EarthLevel, 0f, 0f, 0f);
            }
        }

        private void SetGround(int Ground, GroundMaterial Material, float Share)
        {
            ArrayRepeat[Ground] = new Vector4(1f / Material.Repeat.X, 1f / Material.Repeat.Y, GetPicture(Material.Picture).Layer, Material.Glow);
            ArrayTint[Ground] = new Vector4(Material.Tint, Share);
        }

        public void Dispose()
        {
            Colors.Dispose();
            Normals.Dispose();
            Surfaces.Dispose();
            ListPicture.Clear();
            AppliedEffect = null;
        }
    }
}
