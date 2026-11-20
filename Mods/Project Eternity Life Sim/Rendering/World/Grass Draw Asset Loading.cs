using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static partial class GrassDraw
    {
        static Tuft Load(string PathName, out byte[] Image)
        {
            Image = null;
            byte[] ArrayFileBytes = File.ReadAllBytes(PathName);
            if (ArrayFileBytes.Length < 20 || BitConverter.ToUInt32(ArrayFileBytes, 0) != 0x46546C67)
            {
                return null;
            }

            int Offset = 12;
            byte[] ArrayJson = null;
            byte[] ArrayBin = null;
            while (Offset + 8 <= ArrayFileBytes.Length)
            {
                int Length = BitConverter.ToInt32(ArrayFileBytes, Offset);
                int Kind = BitConverter.ToInt32(ArrayFileBytes, Offset + 4);
                Offset += 8;
                if (Length < 0 || Offset + Length > ArrayFileBytes.Length)
                {
                    break;
                }

                if (Kind == 0x4E4F534A)
                {
                    ArrayJson = new byte[Length];
                    Buffer.BlockCopy(ArrayFileBytes, Offset, ArrayJson, 0, Length);
                }
                else if (Kind == 0x004E4942)
                {
                    ArrayBin = new byte[Length];
                    Buffer.BlockCopy(ArrayFileBytes, Offset, ArrayBin, 0, Length);
                }

                Offset += Length;
            }

            if (ArrayJson == null || ArrayBin == null)
            {
                return null;
            }

            int End = ArrayJson.Length;
            while (End > 0 && ArrayJson[End - 1] == 0)
            {
                End--;
            }

            using (JsonDocument Document = JsonDocument.Parse(ArrayJson.AsMemory(0, End)))
            {
                JsonElement Root = Document.RootElement;
                JsonElement Prim = Root.GetProperty("meshes")[0].GetProperty("primitives")[0];
                JsonElement Attr = Prim.GetProperty("attributes");
                JsonElement Accessors = Root.GetProperty("accessors");
                JsonElement Views = Root.GetProperty("bufferViews");
                float[] ArrayPosition = ReadFloats(ArrayBin, Accessors, Views, Attr.GetProperty("POSITION").GetInt32(), 3);
                float[] ArrayNormal = ReadFloats(ArrayBin, Accessors, Views, Attr.GetProperty("NORMAL").GetInt32(), 3);
                float[] ArrayUv = ReadFloats(ArrayBin, Accessors, Views, Attr.GetProperty("TEXCOORD_0").GetInt32(), 2);
                int[] ArrayIndex = ReadIndices(ArrayBin, Accessors, Views, Prim.GetProperty("indices").GetInt32());
                if (ArrayPosition == null || ArrayNormal == null || ArrayUv == null || ArrayIndex == null)
                {
                    return null;
                }

                Tuft Mesh = new Tuft();
                int Count = ArrayPosition.Length / 3;
                Mesh.Position = new Vector3[Count];
                Mesh.Normal = new Vector3[Count];
                Mesh.Uv = new Vector2[Count];
                Mesh.Index = ArrayIndex;
                Mesh.MinY = float.MaxValue;
                Mesh.MaxY = float.MinValue;
                for (int P = 0; P < Count; P++)
                {
                    Vector3 Point = new Vector3(ArrayPosition[P * 3], ArrayPosition[P * 3 + 1], ArrayPosition[P * 3 + 2]);
                    Mesh.Position[P] = Point;
                    Mesh.Normal[P] = new Vector3(ArrayNormal[P * 3], ArrayNormal[P * 3 + 1], ArrayNormal[P * 3 + 2]);
                    Mesh.Uv[P] = new Vector2(ArrayUv[P * 2], ArrayUv[P * 2 + 1]);
                    if (Point.Y < Mesh.MinY)
                    {
                        Mesh.MinY = Point.Y;
                    }

                    if (Point.Y > Mesh.MaxY)
                    {
                        Mesh.MaxY = Point.Y;
                    }
                }

                Image = ReadImage(ArrayBin, Root, Views);
                return Mesh;
            }
        }

        static Texture2D WithMips(GraphicsDevice Device, Texture2D Source)
        {
            int LevelW = Source.Width;
            int LevelH = Source.Height;
            Texture2D Mipped = new Texture2D(Device, LevelW, LevelH, true, SurfaceFormat.Color);
            Color[] ArrayPixels = new Color[LevelW * LevelH];
            Source.GetData(ArrayPixels);
            Source.Dispose();
            int Level = 0;
            while (true)
            {
                Mipped.SetData(Level, null, ArrayPixels, 0, LevelW * LevelH);
                if (LevelW == 1 && LevelH == 1)
                {
                    return Mipped;
                }

                int NextW = Math.Max(1, LevelW / 2);
                int NextH = Math.Max(1, LevelH / 2);
                Color[] ArrayNext = new Color[NextW * NextH];
                for (int Y = 0; Y < NextH; Y++)
                {
                    int Y0 = Y * 2;
                    int Y1 = Math.Min(Y0 + 1, LevelH - 1);
                    for (int X = 0; X < NextW; X++)
                    {
                        int X0 = X * 2;
                        int X1 = Math.Min(X0 + 1, LevelW - 1);
                        Color A = ArrayPixels[Y0 * LevelW + X0];
                        Color B = ArrayPixels[Y0 * LevelW + X1];
                        Color C = ArrayPixels[Y1 * LevelW + X0];
                        Color D = ArrayPixels[Y1 * LevelW + X1];
                        ArrayNext[Y * NextW + X] = new Color((A.R + B.R + C.R + D.R) >> 2, (A.G + B.G + C.G + D.G) >> 2, (A.B + B.B + C.B + D.B) >> 2, (A.A + B.A + C.A + D.A) >> 2);
                    }
                }

                ArrayPixels = ArrayNext;
                LevelW = NextW;
                LevelH = NextH;
                Level++;
            }
        }

        static byte[] ReadImage(byte[] Bin, JsonElement Root, JsonElement Views)
        {
            if (!Root.TryGetProperty("images", out JsonElement Images))
            {
                return null;
            }

            byte[] ArrayFallback = null;
            for (int I = 0; I < Images.GetArrayLength(); I++)
            {
                JsonElement Image = Images[I];
                if (!Image.TryGetProperty("bufferView", out JsonElement ViewIndex))
                {
                    continue;
                }

                byte[] ArrayBytes = ViewBytes(Bin, Views[ViewIndex.GetInt32()]);
                string Name;
                if (Image.TryGetProperty("name", out JsonElement Named))
                {
                    Name = Named.GetString();
                }
                else
                {
                    Name = string.Empty;
                }
                if (!string.IsNullOrEmpty(Name) && Name.IndexOf("Normal", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                if (ArrayBytes != null && (ArrayFallback == null || ArrayBytes.Length > ArrayFallback.Length))
                {
                    ArrayFallback = ArrayBytes;
                }
            }

            return ArrayFallback;
        }

        static byte[] ViewBytes(byte[] Bin, JsonElement View)
        {
            int Offset;
            if (View.TryGetProperty("byteOffset", out JsonElement At))
            {
                Offset = At.GetInt32();
            }
            else
            {
                Offset = 0;
            }
            int Length = View.GetProperty("byteLength").GetInt32();
            if (Offset < 0 || Length <= 0 || Offset + Length > Bin.Length)
            {
                return null;
            }

            byte[] ArrayBytes = new byte[Length];
            Buffer.BlockCopy(Bin, Offset, ArrayBytes, 0, Length);
            return ArrayBytes;
        }

        static float[] ReadFloats(byte[] Bin, JsonElement Accessors, JsonElement Views, int Index, int Components)
        {
            JsonElement Accessor = Accessors[Index];
            if (Accessor.GetProperty("componentType").GetInt32() != 5126)
            {
                return null;
            }

            int Offset = AccessorOffset(Accessor, Views);
            int Count = Accessor.GetProperty("count").GetInt32();
            int Stride = StrideOf(Views[Accessor.GetProperty("bufferView").GetInt32()], Components * 4);
            float[] ArrayOut = new float[Count * Components];
            for (int I = 0; I < Count; I++)
            {
                int At = Offset + I * Stride;
                for (int C = 0; C < Components; C++)
                {
                    ArrayOut[I * Components + C] = BitConverter.ToSingle(Bin, At + C * 4);
                }
            }

            return ArrayOut;
        }

        static int[] ReadIndices(byte[] Bin, JsonElement Accessors, JsonElement Views, int Index)
        {
            JsonElement Accessor = Accessors[Index];
            int Type = Accessor.GetProperty("componentType").GetInt32();
            int Offset = AccessorOffset(Accessor, Views);
            int Count = Accessor.GetProperty("count").GetInt32();
            int Width;
            if (Type == 5125)
            {
                Width = 4;
            }
            else
            {
                Width = 2;
            }
            int Stride = StrideOf(Views[Accessor.GetProperty("bufferView").GetInt32()], Width);
            int[] ArrayOut = new int[Count];
            for (int O = 0; O < Count; O++)
            {
                int At = Offset + O * Stride;
                if (Type == 5125)
                {
                    ArrayOut[O] = BitConverter.ToInt32(Bin, At);
                }
                else if (Type == 5123)
                {
                    ArrayOut[O] = BitConverter.ToUInt16(Bin, At);
                }
                else
                {
                    ArrayOut[O] = Bin[At];
                }
            }

            return ArrayOut;
        }

        static int AccessorOffset(JsonElement Accessor, JsonElement Views)
        {
            JsonElement View = Views[Accessor.GetProperty("bufferView").GetInt32()];
            int Offset;
            if (View.TryGetProperty("byteOffset", out JsonElement At))
            {
                Offset = At.GetInt32();
            }
            else
            {
                Offset = 0;
            }
            if (Accessor.TryGetProperty("byteOffset", out JsonElement Extra))
            {
                Offset += Extra.GetInt32();
            }

            return Offset;
        }

        static int StrideOf(JsonElement View, int Packed)
        {
            if (View.TryGetProperty("byteStride", out JsonElement Stride) && Stride.GetInt32() > 0)
            {
                return Stride.GetInt32();
            }

            return Packed;
        }
    }
}
