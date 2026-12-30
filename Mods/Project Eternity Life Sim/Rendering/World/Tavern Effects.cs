using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class TavernEffects : IDisposable
    {
        private struct WorldEffect
        {
            public string Animation;
            public Matrix World;
        }

        private struct Glazing
        {
            public GltfModel Model;
            public Matrix World;
            public Matrix View;
            public Matrix Projection;
            public ModelLight Light;
            public float Depth;
        }

        // The nodes of a model its flames burn on start with this.
        private const string FlameNode = "Flame Origin";

        private readonly ContentManager Content;
        private readonly List<WorldEffect> ListFlames;
        private readonly List<WorldEffect> ListPreviewFlames;
        private readonly List<WorldEffect> ListInspectedEffects;
        private readonly Dictionary<string, WorldAnimation> DicAnimations;
        private readonly Dictionary<string, DateTime> DicLoadedWriteTimeByAnimation;
        private readonly Dictionary<string, DateTime> DicPendingWriteTimeByAnimation;
        private readonly Dictionary<string, Matrix[]> DicFireOutlets;
        private readonly List<WorldEffect> ListSmoke;
        private readonly List<Glazing> ListGlazing;
        private readonly Dictionary<string, Matrix[]> DicSmokeOutlets;
        private bool Collecting;
        public double Seconds;

        public TavernEffects(ContentManager Content)
        {
            this.Content = Content;
            ListFlames = new List<WorldEffect>();
            ListPreviewFlames = new List<WorldEffect>();
            ListInspectedEffects = new List<WorldEffect>();
            DicAnimations = new Dictionary<string, WorldAnimation>(StringComparer.OrdinalIgnoreCase);
            DicLoadedWriteTimeByAnimation = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            DicPendingWriteTimeByAnimation = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
            DicFireOutlets = new Dictionary<string, Matrix[]>(StringComparer.OrdinalIgnoreCase);
            ListSmoke = new List<WorldEffect>();
            ListGlazing = new List<Glazing>();
            DicSmokeOutlets = new Dictionary<string, Matrix[]>(StringComparer.OrdinalIgnoreCase);
        }

        // Loads the flames and the smokes while the world loads, so the first house met in a town waits for no file.
        public void Warm()
        {
            foreach (CatalogItem Lamp in BuildCatalog.GetPointLights())
            {
                if (string.IsNullOrEmpty(Lamp.FireAnimation))
                {
                    continue;
                }

                WarmAnimation(Lamp.FireAnimation);
                if (!DicFireOutlets.ContainsKey(Lamp.Model))
                {
                    DicFireOutlets.Add(Lamp.Model, Outlets(Lamp.Model, FlameNode));
                }
            }

            foreach (string SmokeAnimation in ChimneySmoke.GetSmokeAnimations())
            {
                WarmAnimation(SmokeAnimation);
            }
        }

        private void WarmAnimation(string Name)
        {
            WorldAnimation Animation = null;
            if (!DicAnimations.ContainsKey(Name) && Load(ref Animation, Name))
            {
                DicAnimations.Add(Name, Animation);
            }
        }

        public void Begin()
        {
            ListFlames.Clear();
            ListSmoke.Clear();
            ListGlazing.Clear();
            Collecting = true;
        }

        public bool End()
        {
            Collecting = false;
            return ListFlames.Count > 0 || ListSmoke.Count > 0 || ListGlazing.Count > 0;
        }

        public void Add(FurnitureItem Item, Vector3 Shift)
        {
            if (Collecting)
            {
                CollectFlames(Item, Shift, ListFlames);
            }
        }

        public void Add(BuildingItem Item, Vector3 Shift)
        {
            if (Collecting)
            {
                CollectSmoke(Item, Shift, ListSmoke);
            }
        }

        // The effects the piece plays and the world pose of each attachment, in step, for the editor to show where they leave the model.
        public void CollectPieceEffects(FurnitureItem Item, Vector3 Shift, List<string> ListAnimationNames, List<Matrix> ListAttachments)
        {
            ListInspectedEffects.Clear();
            CollectFlames(Item, Shift, ListInspectedEffects);
            CopyInspectedEffects(ListAnimationNames, ListAttachments);
        }

        public void CollectPieceEffects(BuildingItem Item, Vector3 Shift, List<string> ListAnimationNames, List<Matrix> ListAttachments)
        {
            ListInspectedEffects.Clear();
            CollectSmoke(Item, Shift, ListInspectedEffects);
            CopyInspectedEffects(ListAnimationNames, ListAttachments);
        }

        private void CopyInspectedEffects(List<string> ListAnimationNames, List<Matrix> ListAttachments)
        {
            foreach (WorldEffect InspectedEffect in ListInspectedEffects)
            {
                ListAnimationNames.Add(InspectedEffect.Animation);
                ListAttachments.Add(InspectedEffect.World);
            }
            ListInspectedEffects.Clear();
        }

        private void CollectSmoke(BuildingItem Item, Vector3 Shift, List<WorldEffect> ListOutput)
        {
            if (Item.ModelMeters <= 0f)
            {
                return;
            }

            string SmokeAnimation = ChimneySmoke.GetSmokeAnimation(Item.Model);
            if (string.IsNullOrEmpty(SmokeAnimation))
            {
                return;
            }

            Matrix[] ArrayOutlets;
            if (!DicSmokeOutlets.TryGetValue(Item.Model, out ArrayOutlets))
            {
                ArrayOutlets = ChimneySmoke.GetOutlets(Item.Model);
                DicSmokeOutlets.Add(Item.Model, ArrayOutlets);
            }

            // The pose the piece is drawn with, so the smoke leaves its outlet at any floor, size or tilt.
            Matrix Piece = PlacedBoxDraw.ModelPose(Item.Model, Item.ModelMeters, Item.ModelShift, Item.Body, Shift, Item.Kind == BuildingKind.OverheadBeam);
            foreach (Matrix Outlet in ArrayOutlets)
            {
                AddEffect(ListOutput, SmokeAnimation, ChimneySmoke.GetPlumeWorld(Outlet, Piece));
            }
        }

        public bool QueueGlazing(GltfModel Model, Matrix World, Matrix View, Matrix Projection, ModelLight Light)
        {
            if (!Collecting)
            {
                return false;
            }

            Glazing Pane = new Glazing();
            Pane.Model = Model;
            Pane.World = World;
            Pane.View = View;
            Pane.Projection = Projection;
            Pane.Light = Light;
            Pane.Depth = Vector3.Transform(World.Translation, View).Z;
            ListGlazing.Add(Pane);
            return true;
        }

        public void Draw(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            DrawEffects(ListFlames, Device, View, Projection);

            DrawEffects(ListSmoke, Device, View, Projection);

            ListGlazing.Sort(CompareGlazing);
            foreach (Glazing Pane in ListGlazing)
            {
                Pane.Model.Light = Pane.Light;
                Pane.Model.DrawPass(Pane.View, Pane.Projection, Pane.World, true);
            }
        }

        private static int CompareGlazing(Glazing A, Glazing B)
        {
            return A.Depth.CompareTo(B.Depth);
        }

        public void Preview(GraphicsDevice Device, FurnitureItem Item, Matrix View, Matrix Projection)
        {
            ListPreviewFlames.Clear();
            CollectFlames(Item, Vector3.Zero, ListPreviewFlames);
            DrawEffects(ListPreviewFlames, Device, View, Projection);
        }

        private void CollectFlames(FurnitureItem Item, Vector3 Shift, List<WorldEffect> ListOutput)
        {
            CatalogItem Card = BuildCatalog.Find(Item.Interaction);
            if (Card == null || string.IsNullOrEmpty(Card.FireAnimation) || string.IsNullOrEmpty(Item.Model) || Item.ModelMeters <= 0f)
            {
                return;
            }

            Matrix[] ArrayOutlets;
            if (!DicFireOutlets.TryGetValue(Item.Model, out ArrayOutlets))
            {
                ArrayOutlets = Outlets(Item.Model, FlameNode);
                DicFireOutlets.Add(Item.Model, ArrayOutlets);
            }

            if (ArrayOutlets.Length > 0)
            {
                Matrix Model = PlacedBoxDraw.ModelPose(Item.Model, Item.ModelMeters, Item.ModelShift, Item.VisibleBody(), Shift, false);
                // The Animation Editor sizes its sprites in world units while the model uses metres.
                Matrix AnimationScale = Matrix.CreateScale(1f / PracticeMath.UnitsPerMeter);
                foreach (Matrix Outlet in ArrayOutlets)
                {
                    AddEffect(ListOutput, Card.FireAnimation, AnimationScale * Outlet * Model);
                }
                return;
            }

            Vector4 Lamp = LampGlow.ModelLight(Item, Shift);
            if (Lamp.W > 0f)
            {
                AddEffect(ListOutput, Card.FireAnimation, Matrix.CreateTranslation(Lamp.X, Lamp.Y, Lamp.Z));
            }
        }

        private static void AddEffect(List<WorldEffect> ListOutput, string Animation, Matrix World)
        {
            WorldEffect Entry = new WorldEffect { Animation = Animation, World = World };
            if (!ListOutput.Contains(Entry))
            {
                ListOutput.Add(Entry);
            }
        }

        private void DrawEffects(List<WorldEffect> ListSource, GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            foreach (WorldEffect ActiveEffect in ListSource)
            {
                WorldAnimation Animation;
                if (!DicAnimations.TryGetValue(ActiveEffect.Animation, out Animation))
                {
                    if (!Load(ref Animation, ActiveEffect.Animation))
                    {
                        continue;
                    }
                    DicAnimations.Add(ActiveEffect.Animation, Animation);
                }
                DrawAnimation(Animation, Device, ActiveEffect.World, View, Projection);
            }
        }

        private static Matrix[] Outlets(string FilePath, string NodePrefix)
        {
            if (!File.Exists(FilePath))
            {
                return Array.Empty<Matrix>();
            }

            List<Matrix> ListOutlets = new List<Matrix>();
            ModelRoot Model = ModelShapeReader.ReadNodes(FilePath);
            foreach (Node Outlet in Node.Flatten(Model.DefaultScene))
            {
                if (Outlet.Name == null || !Outlet.Name.StartsWith(NodePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                System.Numerics.Matrix4x4 World = Outlet.WorldMatrix;
                ListOutlets.Add(new Matrix(World.M11, World.M12, World.M13, World.M14, World.M21, World.M22, World.M23, World.M24,
                    World.M31, World.M32, World.M33, World.M34, World.M41, World.M42, World.M43, World.M44));
            }
            return ListOutlets.ToArray();
        }

        private bool Load(ref WorldAnimation Animation, string Name)
        {
            if (Animation == null)
            {
                string FilePath = GetAnimationPath(Name);
                if (File.Exists(FilePath))
                {
                    DicLoadedWriteTimeByAnimation[Name] = File.GetLastWriteTimeUtc(FilePath);
                    Animation = new WorldAnimation(FilePath, Content);
                }
            }
            return Animation != null && Animation.Duration > 0d;
        }

        public string GetAnimationPath(string Name)
        {
            return GetAnimationFile(Name);
        }

        // The animation file of a world effect such as a fire or chimney smoke, under the game folder. The content root is always Content.
        public static string GetAnimationFile(string Name)
        {
            return Path.Combine("Content", "Animations", "Life Sim", Name + ".pea");
        }

        // Replaces each cached animation whose file changed since it was loaded. A new write time must be seen on two calls in a row,
        // so a file the Animation Editor is still writing is not read. Returns a status line, or an empty string when nothing changed.
        public string ReloadChangedAnimations()
        {
            List<string> ListChangedAnimation = new List<string>();
            foreach (string LoadedAnimation in DicAnimations.Keys)
            {
                string FilePath = GetAnimationPath(LoadedAnimation);
                if (!File.Exists(FilePath))
                {
                    continue;
                }

                DateTime WriteTime = File.GetLastWriteTimeUtc(FilePath);
                DateTime PendingWriteTime;
                if (WriteTime == DicLoadedWriteTimeByAnimation[LoadedAnimation])
                {
                    DicPendingWriteTimeByAnimation.Remove(LoadedAnimation);
                }
                else if (DicPendingWriteTimeByAnimation.TryGetValue(LoadedAnimation, out PendingWriteTime) && PendingWriteTime == WriteTime)
                {
                    ListChangedAnimation.Add(LoadedAnimation);
                }
                else
                {
                    DicPendingWriteTimeByAnimation[LoadedAnimation] = WriteTime;
                }
            }

            string ReloadedNames = "";
            string KeptNames = "";
            foreach (string ChangedAnimation in ListChangedAnimation)
            {
                DicPendingWriteTimeByAnimation.Remove(ChangedAnimation);
                WorldAnimation ReloadedAnimation = null;
                if (Load(ref ReloadedAnimation, ChangedAnimation))
                {
                    DicAnimations[ChangedAnimation].Unload();
                    DicAnimations[ChangedAnimation] = ReloadedAnimation;
                    ReloadedNames = JoinName(ReloadedNames, ChangedAnimation);
                }
                else
                {
                    if (ReloadedAnimation != null)
                    {
                        ReloadedAnimation.Unload();
                    }
                    KeptNames = JoinName(KeptNames, ChangedAnimation);
                }
            }

            string Status = "";
            if (ReloadedNames.Length > 0)
            {
                Status = "Reloaded " + ReloadedNames + ".";
            }
            if (KeptNames.Length > 0)
            {
                if (Status.Length > 0)
                {
                    Status += " ";
                }
                Status += "Kept the previous version of " + KeptNames + ": the saved file has no loop length.";
            }
            return Status;
        }

        private static string JoinName(string Names, string AddedName)
        {
            if (Names.Length == 0)
            {
                return AddedName;
            }
            return Names + ", " + AddedName;
        }

        private void DrawAnimation(WorldAnimation Animation, GraphicsDevice Device, Matrix World, Matrix View, Matrix Projection)
        {
            Vector3 Position = World.Translation;
            double Phase = Math.Abs(Position.X * .079d + Position.Z * .113d);
            Animation.AdvanceLoopTo((Seconds + Phase) % Animation.Duration);
            Animation.Draw(Device, World, View, Projection);
        }

        public void Dispose()
        {
            foreach (WorldAnimation Animation in DicAnimations.Values)
            {
                Animation.Unload();
            }
            DicAnimations.Clear();
            DicLoadedWriteTimeByAnimation.Clear();
            DicPendingWriteTimeByAnimation.Clear();
        }
    }
}

