using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground maps of the chunks nearest the camera, side by side in one texture, for draws that cover many chunks at once, such as
    // the instanced trees in Foliage.fx. Each slot holds one chunk's map from its corner. GroundAtlasRects gives each slot's chunk
    // corner in render space in xy, its texels per world unit in z, and its span in w, 0 for an empty slot.
    public sealed class GroundMapAtlas : IDisposable
    {
        public const int SlotsPerSide = 4;
        // The side of a slot, the largest map side GroundMapScene makes.
        public const int SlotTexels = 129;
        const int SlotCount = SlotsPerSide * SlotsPerSide;

        readonly MapInfo[] ArraySlotChunk;
        readonly GroundMap[] ArraySlotMap;
        readonly Vector4[] ArrayRect;
        readonly List<MapInfo> ListChosen;
        readonly List<float> ListChosenDistance;
        Texture2D Light;
        Texture2D Sun;
        Texture2D Tint;

        public GroundMapAtlas()
        {
            ArraySlotChunk = new MapInfo[SlotCount];
            ArraySlotMap = new GroundMap[SlotCount];
            ArrayRect = new Vector4[SlotCount];
            ListChosen = new List<MapInfo>();
            ListChosenDistance = new List<float>();
        }

        // Keeps the maps of the shown chunks nearest the eye in the slots, and their corners in step with the render frame.
        public void Update(GraphicsDevice Device, Dictionary<MapInfo, GroundMapTextures> DicTexturesByChunk, Vector3 Eye)
        {
            ChooseNearest(DicTexturesByChunk, Eye);
            for (int S = 0; S < SlotCount; S++)
            {
                MapInfo SlotChunk = ArraySlotChunk[S];
                GroundMapTextures ShownMap;
                if (SlotChunk != null && (!ListChosen.Contains(SlotChunk) || !DicTexturesByChunk.TryGetValue(SlotChunk, out ShownMap) || ShownMap.Map != ArraySlotMap[S]))
                {
                    ArraySlotChunk[S] = null;
                    ArraySlotMap[S] = null;
                }
            }

            foreach (MapInfo ChosenChunk in ListChosen)
            {
                if (Array.IndexOf(ArraySlotChunk, ChosenChunk) < 0)
                {
                    FillSlot(Device, Array.IndexOf(ArraySlotChunk, null), ChosenChunk, DicTexturesByChunk[ChosenChunk].Map);
                }
            }

            for (int S = 0; S < SlotCount; S++)
            {
                if (ArraySlotChunk[S] == null)
                {
                    ArrayRect[S] = Vector4.Zero;
                    continue;
                }

                GroundMap SlotMap = ArraySlotMap[S];
                Vector3 Corner = ChunkOrigin.Near(ArraySlotChunk[S]);
                ArrayRect[S] = new Vector4(Corner.X, Corner.Z, 1f / SlotMap.TexelUnits, SlotMap.TexelUnits * (SlotMap.Resolution - 1));
            }
        }

        // Binds the slots to Foliage.fx. Lamps scales the baked lamps, for the lamp option and the night.
        public void Apply(Effect Shade, float Lamps)
        {
            if (Light == null)
            {
                ApplyNone(Shade);
                return;
            }

            Shade.Parameters["GroundAtlasRects"].SetValue(ArrayRect);
            Shade.Parameters["GroundAtlasLight"].SetValue(Light);
            Shade.Parameters["GroundAtlasSun"].SetValue(Sun);
            Shade.Parameters["GroundAtlasTint"].SetValue(Tint);
            Shade.Parameters["GroundAtlasSunWeights"].SetValue(BakedSun.Weights(SkyDraw.SunDirection));
            Shade.Parameters["GroundAtlasLamps"].SetValue(Lamps);
        }

        public static void ApplyNone(Effect Shade)
        {
            Shade.Parameters["GroundAtlasRects"].SetValue(new Vector4[SlotCount]);
        }

        void ChooseNearest(Dictionary<MapInfo, GroundMapTextures> DicTexturesByChunk, Vector3 Eye)
        {
            ListChosen.Clear();
            ListChosenDistance.Clear();
            foreach (KeyValuePair<MapInfo, GroundMapTextures> ShownMap in DicTexturesByChunk)
            {
                float Span = ShownMap.Value.Map.TexelUnits * (ShownMap.Value.Map.Resolution - 1);
                Vector3 Center = ChunkOrigin.Near(ShownMap.Key) + new Vector3(Span * 0.5f, 0f, Span * 0.5f);
                float Distance = Vector2.Distance(new Vector2(Center.X, Center.Z), new Vector2(Eye.X, Eye.Z));
                int Place = 0;
                while (Place < ListChosenDistance.Count && ListChosenDistance[Place] <= Distance)
                {
                    Place++;
                }

                if (Place >= SlotCount)
                {
                    continue;
                }

                ListChosen.Insert(Place, ShownMap.Key);
                ListChosenDistance.Insert(Place, Distance);
                if (ListChosen.Count > SlotCount)
                {
                    ListChosen.RemoveAt(SlotCount);
                    ListChosenDistance.RemoveAt(SlotCount);
                }
            }
        }

        void FillSlot(GraphicsDevice Device, int Slot, MapInfo Chunk, GroundMap Map)
        {
            if (Light == null)
            {
                int Side = SlotsPerSide * SlotTexels;
                Light = new Texture2D(Device, Side, Side, false, SurfaceFormat.HalfVector4);
                Sun = new Texture2D(Device, Side, Side, false, SurfaceFormat.HalfVector4);
                Tint = new Texture2D(Device, Side, Side, false, SurfaceFormat.HalfVector4);
            }

            Rectangle Area = new Rectangle((Slot % SlotsPerSide) * SlotTexels, (Slot / SlotsPerSide) * SlotTexels, Map.Resolution, Map.Resolution);
            Light.SetData(0, Area, Map.ArrayLight, 0, Map.ArrayLight.Length);
            Sun.SetData(0, Area, Map.ArraySun, 0, Map.ArraySun.Length);
            Tint.SetData(0, Area, Map.ArrayTint, 0, Map.ArrayTint.Length);
            ArraySlotChunk[Slot] = Chunk;
            ArraySlotMap[Slot] = Map;
        }

        public void Dispose()
        {
            if (Light != null)
            {
                Light.Dispose();
                Sun.Dispose();
                Tint.Dispose();
            }
        }
    }
}
