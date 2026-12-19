using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Units;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static partial class PlacedBoxDraw
    {

        public static void Show(GraphicsDevice GraphicsDevice, FurnitureItem Box, Matrix View, Matrix Projection)
        {
            if (GraphicsDevice == null || Box == null)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
            BoxVolume Volume = Box.VisibleBody();
            if (Prop(Box.Model, Box.ModelMeters, Box.ModelShift, Volume, View, Projection, Vector3.Zero)
                || Mesh(Box.Model, Box.ModelMeters, Box.ModelShift, Volume, View, Projection, Vector3.Zero, false, SecretaryDeskInteraction.Opening(Box),
                    HangingLod(Box, Vector3.Zero, View, Projection, GraphicsDevice.Viewport.Height)))
            {
                LifeSimRenderResources.Get(GraphicsDevice).TavernEffects.Preview(GraphicsDevice, Box, View, Projection);
                return;
            }

            Vector3 Center = new Vector3(Box.Position.X, Box.Position.Z + Box.Height * 0.5f, Box.Position.Y);
            Solid(Center, Box.Width, Box.Height, Box.Length, Tint(Box), Box.Angle, 1f, View, Projection);
        }

        public static void Show(GraphicsDevice GraphicsDevice, BuildingItem Box, Matrix View, Matrix Projection)
        {
            if (GraphicsDevice == null || Box == null)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
            if (Prop(Box.Model, Box.ModelMeters, Box.ModelShift, Box.Body, View, Projection, Vector3.Zero)
                || Mesh(Box.Model, Box.ModelMeters, Box.ModelShift, Box.Body, View, Projection, Vector3.Zero, Box.Kind == BuildingKind.OverheadBeam))
            {
                return;
            }

            Vector3 Center = new Vector3(Box.Position.X, Box.Position.Z + Box.Height * 0.5f, Box.Position.Y);
            Solid(Center, Box.Width, Box.Height, Box.Length, Tint(Box), Box.Angle, 1f, View, Projection);
        }

        public static void Ghost(GraphicsDevice GraphicsDevice, FurnitureItem Box, bool Valid, Matrix View, Matrix Projection, Vector3 Shift)
        {
            Shift = ChunkOrigin.Shift(Box, Shift);
            BoxVolume SelectedBox;

            if (Box == null)
            {
                SelectedBox = new BoxVolume();
            }
            else
            {
                SelectedBox = Box.Body;
            }

            BoxVolume SelectedBoxBeforeSelection = SelectedBox;

            Vector3 SelectedInk;

            if (Box == null)
            {
                SelectedInk = Vector3.Zero;
            }
            else
            {
                SelectedInk = Tint(Box);
            }

            string SelectedModel;

            if (Box == null)
            {
                SelectedModel = null;
            }
            else
            {
                SelectedModel = Box.Model;
            }

            float SelectedModelMeters;

            if (Box == null)
            {
                SelectedModelMeters = 0f;
            }
            else
            {
                SelectedModelMeters = Box.ModelMeters;
            }

            Vector3 SelectedModelShift;

            if (Box == null)
            {
                SelectedModelShift = Vector3.Zero;
            }
            else
            {
                SelectedModelShift = Box.ModelShift;
            }

            int AuthoredLod = GltfModel.AutomaticLod;
            if (GraphicsDevice != null)
            {
                AuthoredLod = HangingLod(Box, Shift, View, Projection, GraphicsDevice.Viewport.Height);
            }
            Ghost(GraphicsDevice, SelectedBoxBeforeSelection, SelectedInk, SelectedModel, SelectedModelMeters, SelectedModelShift, Box != null, Valid, View, Projection, Shift, false,
                SecretaryDeskInteraction.Opening(Box), AuthoredLod);
        }

        public static void Ghost(GraphicsDevice GraphicsDevice, BuildingItem Box, bool Valid, Matrix View, Matrix Projection, Vector3 Shift)
        {
            Shift = ChunkOrigin.Shift(Box, Shift);
            BoxVolume SelectedBox2;

            if (Box == null)
            {
                SelectedBox2 = new BoxVolume();
            }
            else
            {
                SelectedBox2 = Box.Body;
            }

            BoxVolume SelectedBoxBeforeSelection2 = SelectedBox2;

            Vector3 SelectedInk2;

            if (Box == null)
            {
                SelectedInk2 = Vector3.Zero;
            }
            else
            {
                SelectedInk2 = Tint(Box);
            }

            string SelectedModel2;

            if (Box == null)
            {
                SelectedModel2 = null;
            }
            else
            {
                SelectedModel2 = Box.Model;
            }

            float SelectedModelMeters2;

            if (Box == null)
            {
                SelectedModelMeters2 = 0f;
            }
            else
            {
                SelectedModelMeters2 = Box.ModelMeters;
            }

            Vector3 SelectedModelShift2;

            if (Box == null)
            {
                SelectedModelShift2 = Vector3.Zero;
            }
            else
            {
                SelectedModelShift2 = Box.ModelShift;
            }

            Ghost(GraphicsDevice, SelectedBoxBeforeSelection2, SelectedInk2, SelectedModel2, SelectedModelMeters2, SelectedModelShift2, Box != null, Valid, View, Projection, Shift,
                Box != null && Box.Kind == BuildingKind.OverheadBeam);
        }

        static void Ghost(GraphicsDevice GraphicsDevice, BoxVolume Box, Vector3 Ink, string Model, float ModelMeters, Vector3 ModelShift, bool Present, bool Valid, Matrix View, Matrix Projection,
            Vector3 Shift, bool Overhead = false, float FurnitureOpening = -1f, int AuthoredLod = GltfModel.AutomaticLod)
        {
            if (GraphicsDevice == null || !Present)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            if (Valid && (Prop(Model, ModelMeters, ModelShift, Box, View, Projection, Shift) || Mesh(Model, ModelMeters, ModelShift, Box, View, Projection, Shift, Overhead, FurnitureOpening, AuthoredLod)))
            {
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
                return;
            }

            Vector3 Center = new Vector3(Box.Position.X, Box.Position.Z + Box.Height * 0.5f + 0.4f, Box.Position.Y) + Shift;
            Vector3 Color;
            if (Valid)
            {
                Color = Ink;
            }
            else
            {
                Color = new Vector3(0.85f, 0.15f, 0.15f);
            }
            Solid(Center, Box.Width, Box.Height, Box.Length, Color, Box.Angle, 0.55f, View, Projection);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
        }

        public static void HighlightPerson(GraphicsDevice GraphicsDevice, PlayerCharacter Person, Matrix View, Matrix Projection, Vector3 Shift)
        {
            Ensure(GraphicsDevice);
            BlendState PreviousBlend = Device.BlendState;
            DepthStencilState PreviousDepth = Device.DepthStencilState;
            RasterizerState PreviousRasterizer = Device.RasterizerState;
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            Vector3 Feet = Person.Rendering.GetBodyWorld(Shift).Translation + new Vector3(0f, 0.5f, 0f);
            Vector3 Pale = new Vector3(0.82f, 0.9f, 1f);
            Solid(Feet + new Vector3(-9f, 0f, 0f), 1f, 0.5f, 19f, Pale, 0f, 0.65f, View, Projection);
            Solid(Feet + new Vector3(9f, 0f, 0f), 1f, 0.5f, 19f, Pale, 0f, 0.65f, View, Projection);
            Solid(Feet + new Vector3(0f, 0f, -9f), 17f, 0.5f, 1f, Pale, 0f, 0.65f, View, Projection);
            Solid(Feet + new Vector3(0f, 0f, 9f), 17f, 0.5f, 1f, Pale, 0f, 0.65f, View, Projection);
            Device.BlendState = PreviousBlend;
            Device.DepthStencilState = PreviousDepth;
            Device.RasterizerState = PreviousRasterizer;
        }

        public static void Highlight(GraphicsDevice GraphicsDevice, IList<FurnitureItem> Boxes, Matrix View, Matrix Projection, Vector3 Shift)
        {
            if (GraphicsDevice == null || Boxes == null || Boxes.Count == 0)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            Vector3 Pale = new Vector3(0.82f, 0.9f, 1f);
            for (int B = 0; B < Boxes.Count; B++)
            {
                FurnitureItem Box = Boxes[B];
                if (Box == null)
                {
                    continue;
                }

                Vector3 Center = new Vector3(Box.Position.X, Box.Position.Z + Box.Height * 0.5f, Box.Position.Y) + ChunkOrigin.Shift(Box, Shift);
                Solid(Center, Box.Width + 3f, Box.Height + 3f, Box.Length + 3f, Pale, Box.Angle, 0.4f, View, Projection);
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
        }

        public static void UseMarks(GraphicsDevice GraphicsDevice, IList<Vector3> Tiles, float Tile, Matrix View, Matrix Projection, Vector3 Shift)
        {
            if (GraphicsDevice == null || Tiles == null || Tiles.Count == 0 || Tile <= 0f)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.None;
            Device.RasterizerState = RasterizerState.CullNone;
            float Span = Tile * 0.88f;
            Vector3 Ink = new Vector3(0.35f, 0.78f, 0.95f);
            for (int T = 0; T < Tiles.Count; T++)
            {
                Vector3 Mark = Tiles[T];
                Vector3 Center = new Vector3(Mark.X, Mark.Z + 1.2f, Mark.Y) + Shift;
                Solid(Center, Span, 2f, Span, Ink, 0f, 0.4f, View, Projection);
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullCounterClockwise;
        }

        public static void Marker(GraphicsDevice GraphicsDevice, Vector3 Feet, Matrix View, Matrix Projection)
        {
            if (GraphicsDevice == null)
            {
                return;
            }

            Ensure(GraphicsDevice);
            Vector3 Center = new Vector3(Feet.X, Feet.Z + 16f, Feet.Y);
            Solid(Center, 14f, 32f, 14f, new Vector3(0.25f, 0.75f, 0.35f), 0f, 1f, View, Projection);
        }

    }
}
