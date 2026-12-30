using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Sends the pieces of the houses that share a model together: each solid part goes to the graphics card once, with the places of all its copies.
    /// The parts with holes or glass follow one by one, once every solid surface is drawn.
    /// </summary>
    public sealed class PlacedModelBatch : IDisposable
    {
        private const int FirstCapacity = 256;

        private readonly GraphicsDevice Device;
        private readonly Effect Shade;
        private readonly EffectPass CopiesPass;
        private readonly EffectPass DepthsPass;
        private readonly List<LifeSimModel> ListModel;
        private readonly List<LaterPiece> ListLaterPiece;
        private PlacedCopy[] ArrayCopy;
        private DynamicVertexBuffer Copies;
        private Structure Owner;
        private PlacedPiece Piece;
        private Vector3 Shift;
        private bool Gathers;
        // How many models have a place in the order they are drawn in.
        private int OrderedModels;

        public PlacedModelBatch(GraphicsDevice Device, ContentManager Content)
        {
            this.Device = Device;
            Shade = Content.Load<Effect>(LifeSimModelLighting.ShaderAsset).Clone();
            Shade.CurrentTechnique = Shade.Techniques["SolidCopies"];
            CopiesPass = Shade.CurrentTechnique.Passes[0];
            DepthsPass = Shade.Techniques["SolidCopyDepths"].Passes[0];
            ListModel = new List<LifeSimModel>();
            ListLaterPiece = new List<LaterPiece>();
            ArrayCopy = new PlacedCopy[FirstCapacity];
        }

        // From here to Draw, the pieces wait instead of being drawn at once.
        public void Begin()
        {
            Gathers = true;
        }

        public bool IsGathering()
        {
            return Gathers;
        }

        // The piece the next model belongs to.
        public void SelectPiece(Structure Owner, PlacedPiece Piece, Vector3 Shift)
        {
            this.Owner = Owner;
            this.Piece = Piece;
            this.Shift = Shift;
        }

        // Light is the one of its parts with holes or glass. The solid ones take LightShare of the light of the world. AuthoredLod is the level to show,
        // or GltfModel.AutomaticLod.
        public void Add(LifeSimModel Model, Matrix World, Matrix View, Matrix Projection, ModelLight Light, Vector3 LightShare, Vector3 Tint, int AuthoredLod, bool IsGlazed, float Volume)
        {
            // A copy too far to show adds nothing: the model joins the list with the first one that does.
            bool HadCopies = Model.HasCopies();
            Model.AddCopy(World, View, Projection, AuthoredLod, LightShare, Volume, WindowPanes.GetHouseNumber(Owner, Piece));
            if (!HadCopies && Model.HasCopies())
            {
                if (Model.CopyOrder == 0)
                {
                    OrderedModels++;
                    Model.CopyOrder = OrderedModels;
                }

                ListModel.Add(Model);
            }

            if (Model.HasOpenParts())
            {
                ListLaterPiece.Add(new LaterPiece(Model, World, Light, Tint, AuthoredLod, IsGlazed, Owner, Piece, Shift));
            }
        }

        public void Draw(LifeSimRenderResources Resources, Matrix View, Matrix Projection)
        {
            Gathers = false;
            if (ListModel.Count > 0)
            {
                // Where two pieces touch in the same plane, the last one drawn shows. Always the same order keeps it the same while the view turns.
                ListModel.Sort(CompareCopyOrder);
                SendCopies();
                PrepareShade(Resources, View, Projection);
                // Inside a house, most walls stand behind others. With the depth of them all drawn first, only what shows is lit.
                DepthsPass.Apply();
                foreach (LifeSimModel CopiedModel in ListModel)
                {
                    CopiedModel.DrawCopyDepths(Device, Copies);
                }

                foreach (LifeSimModel CopiedModel in ListModel)
                {
                    CopiedModel.DrawCopies(Device, Shade, CopiesPass, Copies);
                }

                ListModel.Clear();
            }

            foreach (LaterPiece OpenPiece in ListLaterPiece)
            {
                DrawOpenParts(Resources, OpenPiece, View, Projection);
            }

            ListLaterPiece.Clear();
            Resources.HouseLight.ClearLightmapPiece();
        }

        private static int CompareCopyOrder(LifeSimModel FirstModel, LifeSimModel SecondModel)
        {
            return FirstModel.CopyOrder.CompareTo(SecondModel.CopyOrder);
        }

        private void SendCopies()
        {
            int CopyCount = 0;
            foreach (LifeSimModel CopiedModel in ListModel)
            {
                CopyCount += CopiedModel.GetCopyCount();
            }

            if (ArrayCopy.Length < CopyCount)
            {
                ArrayCopy = new PlacedCopy[Math.Max(CopyCount, ArrayCopy.Length * 2)];
            }

            int First = 0;
            foreach (LifeSimModel CopiedModel in ListModel)
            {
                First = CopiedModel.TakeCopies(ArrayCopy, First);
            }

            if (Copies == null || Copies.VertexCount < ArrayCopy.Length)
            {
                if (Copies != null)
                {
                    Copies.Dispose();
                }

                Copies = new DynamicVertexBuffer(Device, PlacedCopy.Declaration, ArrayCopy.Length, BufferUsage.WriteOnly);
            }

            if (CopyCount > 0)
            {
                Copies.SetData(ArrayCopy, 0, CopyCount, SetDataOptions.Discard);
            }
        }

        // What every solid part shares.
        private void PrepareShade(LifeSimRenderResources Resources, Matrix View, Matrix Projection)
        {
            ModelLight Light = LifeSimModelLighting.World;
            Shade.Parameters["ViewProj"].SetValue(View * Projection);
            Shade.Parameters["EyePosition"].SetValue(Matrix.Invert(View).Translation);
            Shade.Parameters["LightingMode"].SetValue(2f);
            Shade.Parameters["ModelAmbient"].SetValue(Light.Ambient + Light.Emissive);
            Shade.Parameters["ModelLightDirection"].SetValue(new Vector3(Light.Direction.X, Light.Direction.Y, Light.Direction.Z));
            Shade.Parameters["ModelLightColor"].SetValue(Light.Color);
            Shade.Parameters["ModelFillDirection"].SetValue(Light.FillDirection);
            Shade.Parameters["ModelFillColor"].SetValue(Light.FillColor);
            Shade.Parameters["MaterialAlphaMode"].SetValue(1f);
            Shade.Parameters["DiffuseColor"].SetValue(Vector4.One);
            Shade.Parameters["FogEnabled"].SetValue(1f);
            Shade.Parameters["GroundShare"].SetValue(SkyDraw.GroundShare);
            Shade.Parameters["LitWindowRanks"].SetValue(WindowPanes.LitRankCount);
            Resources.Shadows.Apply(Shade);
            LampGlow.Apply(Shade);
            Resources.HouseLight.Apply(Shade);
        }

        private void DrawOpenParts(LifeSimRenderResources Resources, LaterPiece OpenPiece, Matrix View, Matrix Projection)
        {
            Resources.HouseLight.SelectLightmapPiece(OpenPiece.Owner, OpenPiece.Piece, OpenPiece.Shift);
            LifeSimModel Model = OpenPiece.Model;
            Model.Light = OpenPiece.Light;
            Model.Tint = OpenPiece.Tint;
            Model.LeavesOutSolidParts = true;
            if (OpenPiece.IsGlazed && Resources.TavernEffects.QueueGlazing(Model, OpenPiece.World, View, Projection, OpenPiece.Light))
            {
                Model.DrawPass(View, Projection, OpenPiece.World, false);
            }
            else
            {
                Model.Draw(View, Projection, OpenPiece.World, OpenPiece.AuthoredLod);
            }

            Model.LeavesOutSolidParts = false;
            Model.Tint = Vector3.One;
        }

        public void Dispose()
        {
            Shade.Dispose();
            if (Copies != null)
            {
                Copies.Dispose();
            }
        }
    }
}
