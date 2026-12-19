using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws a ship from the model parts of its layout. The parts are glTF, Y up with the nose toward +Z and the left on +X,
    /// in simulation units around the ship body's origin, as the original's parts share their reference pose; they are turned into the hull's frame
    /// (X forward, Y left, Z up) and moved by the hull's offset from the body. A part file that is missing is left out.
    /// Loaded parts are kept, so that switching back and forth between parts in the editor does not load them again.
    /// A part's empty nodes named Exhaust (ExhaustTail1, ExhaustL1...) are its thrusters, as the original attaches them to the part's sockets:
    /// the node places the thruster mesh its one child names, such as Thruster_square, which the thruster drawer draws from the Thrusters folder
    /// beside the ship types. A part's other empty nodes without a child are its sockets, named as in the original, such as SoundEngineThrust_Socket.
    /// </summary>
    public class ShipModelParts
    {
        /// <summary>
        /// Name of the white material that takes the ship's paint, as the Fatal Inertia Explorer writes it.
        /// </summary>
        public const string ShipPaintMaterialName = "ShipPaint";
        /// <summary>
        /// Category of the part the paint's decal goes on, as in the original.
        /// </summary>
        public const string DecalPartCategory = "Front";
        /// <summary>
        /// Start of the names of the nodes that place the thrusters, as the Fatal Inertia Explorer writes them from the original's sockets.
        /// </summary>
        public const string ExhaustNodePrefix = "Exhaust";
        /// <summary>
        /// Folder of the thruster meshes and textures, beside the ship type folders.
        /// </summary>
        public const string ThrusterFolder = "Thrusters";
        /// <summary>
        /// Folder of the paint's environment cube beside the ship type folders, one PNG per face in Unreal's axes.
        /// </summary>
        public const string EnvironmentFolder = "Environment";
        public const string ThrusterShaderPath = "Shaders/Racing Thruster";
        public const string GenericShaderPath = "Shaders/Racing Ship Part Generic";
        public const string GlowShaderPath = "Shaders/Racing Ship Part Glow";

        private static readonly Matrix GltfToHull = new Matrix(0f, 1f, 0f, 0f, 0f, 0f, 1f, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, 1f);
        /// <summary>
        /// The two lights of BasicEffect's default lighting, which the shapes use, over a brighter ambient for the parts' textures, made linear as the
        /// parts' effects light, for a ship shown without a level's lights.
        /// </summary>
        private static readonly ModelLight PartLight = CreatePartLight();

        private readonly GraphicsDevice PartGraphicsDevice;
        private readonly ContentManager Content;
        private readonly Dictionary<string, ShipPartModel> DicPartModelByPath;
        private readonly List<ShipPartModel> ListShownPart;
        /// <summary>
        /// The thrusters of each loaded part file.
        /// </summary>
        private readonly Dictionary<string, List<ShipPartThruster>> DicThrusterByPath;
        private readonly List<ShipPartThruster> ListShownThruster;
        /// <summary>
        /// The sockets of each loaded part file.
        /// </summary>
        private readonly Dictionary<string, List<ShipPartSocket>> DicSocketByPath;
        private readonly List<ShipPartSocket> ListShownSocket;
        /// <summary>
        /// Made when parts are first shown from a folder whose ship types have a Thrusters folder; null draws no thruster.
        /// </summary>
        private ShipThrusterDrawer ThrusterDrawer;
        /// <summary>
        /// Loaded with the thruster drawer when the ship types have an Environment folder; null reflects nothing.
        /// </summary>
        private TextureCube EnvironmentCube;
        /// <summary>
        /// The cube of the map the ship is shown in, which the scene owns; null reflects the paint's own.
        /// </summary>
        private TextureCube LevelEnvironment;
        /// <summary>
        /// Loaded with the thruster drawer when the ship types have a Wear folder; null leaves the ships clean.
        /// </summary>
        private ShipPartWear Wear;
        /// <summary>
        /// Loaded with the thruster drawer when the ship types have an Effect Layers folder; null shows no glow on the paint.
        /// </summary>
        private ShipEffectLayerMaps EffectLayerMaps;
        /// <summary>
        /// The maps of the loaded parts' metal materials, and the effect that draws them, made with the first part that has one.
        /// </summary>
        private readonly List<ShipPartSurface> ListSurface;
        private ShipPartGenericEffect GenericEffect;
        /// <summary>
        /// The loaded parts' unlit materials, such as their lamps and nozzles, and the effect that draws them, made with the first part that has one.
        /// </summary>
        private readonly List<ShipPartGlow> ListGlow;
        private ShipPartGlowEffect GlowEffect;
        private string ThrusterFolderPath;
        /// <summary>
        /// The light on the parts, PartLight until a scene gives its own.
        /// </summary>
        private ModelLight ShownLight;

        public ShipModelParts(GraphicsDevice PartGraphicsDevice, ContentManager Content)
        {
            this.PartGraphicsDevice = PartGraphicsDevice;
            this.Content = Content;
            DicPartModelByPath = new Dictionary<string, ShipPartModel>();
            ListShownPart = new List<ShipPartModel>();
            DicThrusterByPath = new Dictionary<string, List<ShipPartThruster>>();
            ListShownThruster = new List<ShipPartThruster>();
            DicSocketByPath = new Dictionary<string, List<ShipPartSocket>>();
            ListShownSocket = new List<ShipPartSocket>();
            ListSurface = new List<ShipPartSurface>();
            ListGlow = new List<ShipPartGlow>();
            ThrusterFolderPath = "";
            ShownLight = PartLight;
        }

        private static ModelLight CreatePartLight()
        {
            ModelLight NewPartLight = new ModelLight();
            NewPartLight.Ambient = LinearColor.FromDisplay(new Vector3(0.35f));
            NewPartLight.Direction = new Vector4(0.5265408f, 0.5735765f, 0.6275069f, 0f);
            NewPartLight.Color = LinearColor.FromDisplay(new Vector3(1f, 0.9607844f, 0.8078432f) * 0.8f);
            NewPartLight.FillDirection = new Vector3(-0.7198464f, -0.3420201f, -0.6040227f);
            NewPartLight.FillColor = LinearColor.FromDisplay(new Vector3(0.9647059f, 0.7607844f, 0.4078432f) * 0.5f);
            return NewPartLight;
        }

        /// <summary>
        /// The paint reflects the cube of the map it is shown in, as the original's vehicle takes its WorldInfo's FI_EnvironmentMapTexture; null keeps
        /// the paint's own.
        /// </summary>
        public void SetLevelEnvironment(TextureCube MapEnvironment)
        {
            LevelEnvironment = MapEnvironment;
        }

        /// <summary>
        /// Lights the loaded parts, and those loaded later, by the light of the scene they are shown in.
        /// </summary>
        public void SetLight(ModelLight SceneLight)
        {
            ShownLight = SceneLight;
            foreach (ShipPartModel LoadedPart in DicPartModelByPath.Values)
            {
                LoadedPart.Light = SceneLight;
            }
        }

        private TextureCube GetEnvironment()
        {
            if (LevelEnvironment != null)
            {
                return LevelEnvironment;
            }

            return EnvironmentCube;
        }

        public bool HasParts()
        {
            return ListShownPart.Count > 0;
        }

        /// <summary>
        /// Shows the model parts of the part folder, loading those not loaded yet. An empty part folder shows none.
        /// </summary>
        public void ShowParts(string PartFolder, List<string> ListModelPart)
        {
            ListShownPart.Clear();
            ListShownThruster.Clear();
            ListShownSocket.Clear();
            if (PartFolder.Length == 0 || ListModelPart.Count == 0)
            {
                return;
            }

            ShowThrusterFolder(PartFolder);

            foreach (string ActiveModelPart in ListModelPart)
            {
                string FilePath = GetPartFilePath(PartFolder, ActiveModelPart);
                ShipPartModel PartModel;
                if (!DicPartModelByPath.TryGetValue(FilePath, out PartModel))
                {
                    if (!File.Exists(FilePath))
                    {
                        continue;
                    }

                    bool HasDecal = ShipModelLayout.GetPartCategory(ActiveModelPart) == DecalPartCategory;
                    ModelRoot PartRoot = ModelRoot.Load(FilePath);
                    PartModel = new ShipPartModel(PartGraphicsDevice, Content, FilePath, GetPaintMaterialIndex(PartRoot), HasDecal, ReadSurfaces(PartRoot), GenericEffect,
                        ReadFixedPaints(PartRoot), ReadGlows(PartRoot), GlowEffect);
                    PartModel.Light = ShownLight;
                    DicPartModelByPath.Add(FilePath, PartModel);
                    DicThrusterByPath.Add(FilePath, GetThrusters(PartRoot));
                    DicSocketByPath.Add(FilePath, GetSockets(PartRoot));
                }

                ListShownPart.Add(PartModel);
                ListShownThruster.AddRange(DicThrusterByPath[FilePath]);
                ListShownSocket.AddRange(DicSocketByPath[FilePath]);
            }
        }

        /// <summary>
        /// Draws the shown parts at the hull's placement in the world, the paint parts in the paint color, all darkened to the brightness.
        /// A paint effect draws the paint with its metallic look and decal; null draws it plain. A vampire paint effect, set on a vampire, draws its paint instead.
        /// The nozzles and hover pads glow in the engine's thruster glow, the nozzles' cloud panned by the glow time.
        /// The device's blend, depth and rasterizer states are put back afterwards, as the shape drawers do.
        /// </summary>
        public void Draw(Matrix View, Matrix Projection, Matrix HullToWorld, PhysicsConstants Physics, Color PaintColor, float Brightness, ShipPartPaintEffect PaintEffect,
            ShipPartVampirePaintEffect VampirePaintEffect, Vector3 EngineGlow, float GlowTime)
        {
            BlendState PreviousBlendState = PartGraphicsDevice.BlendState;
            DepthStencilState PreviousDepthStencilState = PartGraphicsDevice.DepthStencilState;
            RasterizerState PreviousRasterizerState = PartGraphicsDevice.RasterizerState;
            Matrix PartToWorld = GltfToHull * Matrix.CreateTranslation(-Physics.HullForwardOffset, 0f, -Physics.HullUpOffset) * HullToWorld;
            if (PaintEffect != null)
            {
                PaintEffect.Environment = GetEnvironment();
                PaintEffect.Wear = Wear;
                PaintEffect.EffectLayerMaps = EffectLayerMaps;
            }

            if (VampirePaintEffect != null)
            {
                VampirePaintEffect.Environment = GetEnvironment();
                VampirePaintEffect.EffectLayerMaps = EffectLayerMaps;
            }

            if (GlowEffect != null)
            {
                GlowEffect.EngineGlow = EngineGlow;
                GlowEffect.Time = GlowTime;
            }

            foreach (ShipPartModel ActivePart in ListShownPart)
            {
                ActivePart.PaintColor = PaintColor.ToVector3();
                ActivePart.Tint = new Vector3(Brightness);
                ActivePart.PaintEffect = PaintEffect;
                ActivePart.VampirePaintEffect = VampirePaintEffect;
                ActivePart.Draw(View, Projection, PartToWorld);
            }

            PartGraphicsDevice.BlendState = PreviousBlendState;
            PartGraphicsDevice.DepthStencilState = PreviousDepthStencilState;
            PartGraphicsDevice.RasterizerState = PreviousRasterizerState;
        }

        /// <summary>
        /// Draws the shown parts' depth at the hull's placement in the world into the scene depth the drawer has bound.
        /// </summary>
        public void DrawSceneDepth(ShipSceneDepthDrawer DepthDrawer, Matrix HullToWorld, PhysicsConstants Physics)
        {
            Matrix PartToWorld = GltfToHull * Matrix.CreateTranslation(-Physics.HullForwardOffset, 0f, -Physics.HullUpOffset) * HullToWorld;
            foreach (ShipPartModel ActivePart in ListShownPart)
            {
                DepthDrawer.DrawModel(ActivePart, PartToWorld);
            }
        }

        /// <summary>
        /// Draws the shown parts' thrusters at the hull's placement in the world, each stretched back from its socket to the length share of its full length.
        /// </summary>
        /// <param name="GlowColor">The engine's thruster glow: the original's GlowColour times its alpha.</param>
        /// <param name="Time">Seconds the thrusters have run, which scrolls their cloud.</param>
        public void DrawThrusters(Matrix View, Matrix Projection, Matrix HullToWorld, PhysicsConstants Physics, Vector3 GlowColor, float LengthShare, float Time)
        {
            if (ThrusterDrawer == null || ListShownThruster.Count == 0)
            {
                return;
            }

            Matrix PartToWorld = GltfToHull * Matrix.CreateTranslation(-Physics.HullForwardOffset, 0f, -Physics.HullUpOffset) * HullToWorld;
            Matrix Stretch = Matrix.CreateScale(LengthShare, 1f, 1f);
            ThrusterDrawer.Begin(View, Projection, Time);
            foreach (ShipPartThruster ActiveThruster in ListShownThruster)
            {
                ShipThrusterMesh ThrusterMesh = ThrusterDrawer.GetMesh(ActiveThruster.MeshName);
                if (ThrusterMesh != null)
                {
                    ThrusterDrawer.Draw(ThrusterMesh, Stretch * ActiveThruster.Placement * PartToWorld, GlowColor);
                }
            }

            ThrusterDrawer.End();
        }

        /// <summary>
        /// The frame of each shown thruster's socket at the hull's placement in the world, without the thruster's size, where the original attaches
        /// the thruster's particle component.
        /// </summary>
        public List<Matrix> GetThrusterSockets(Matrix HullToWorld, PhysicsConstants Physics)
        {
            List<Matrix> ListSocketToWorld = new List<Matrix>();
            Matrix PartToWorld = GetPartToWorld(HullToWorld, Physics);
            foreach (ShipPartThruster ActiveThruster in ListShownThruster)
            {
                Matrix Socket = ActiveThruster.Placement;
                Socket.Right = Vector3.Normalize(Socket.Right);
                Socket.Up = Vector3.Normalize(Socket.Up);
                Socket.Backward = Vector3.Normalize(Socket.Backward);
                ListSocketToWorld.Add(Socket * PartToWorld);
            }

            return ListSocketToWorld;
        }

        public bool HasSocket(string SocketName)
        {
            foreach (ShipPartSocket ActiveSocket in ListShownSocket)
            {
                if (ActiveSocket.Name == SocketName)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The frame of the first shown socket of that name at the hull's placement in the world. The parts must have it.
        /// </summary>
        public Matrix GetSocketToWorld(string SocketName, Matrix HullToWorld, PhysicsConstants Physics)
        {
            Matrix Socket = Matrix.Identity;
            foreach (ShipPartSocket ActiveSocket in ListShownSocket)
            {
                if (ActiveSocket.Name == SocketName)
                {
                    Socket = ActiveSocket.Placement;
                    break;
                }
            }

            return Socket * GetPartToWorld(HullToWorld, Physics);
        }

        private static Matrix GetPartToWorld(Matrix HullToWorld, PhysicsConstants Physics)
        {
            return GltfToHull * Matrix.CreateTranslation(-Physics.HullForwardOffset, 0f, -Physics.HullUpOffset) * HullToWorld;
        }

        public void Unload()
        {
            foreach (ShipPartModel ActivePart in DicPartModelByPath.Values)
            {
                ActivePart.Dispose();
            }

            DicPartModelByPath.Clear();
            ListShownPart.Clear();
            foreach (ShipPartSurface ActiveSurface in ListSurface)
            {
                ActiveSurface.Dispose();
            }

            ListSurface.Clear();
            foreach (ShipPartGlow ActiveGlow in ListGlow)
            {
                ActiveGlow.Dispose();
            }

            ListGlow.Clear();
            DicThrusterByPath.Clear();
            ListShownThruster.Clear();
            DicSocketByPath.Clear();
            ListShownSocket.Clear();
            if (ThrusterDrawer != null)
            {
                ThrusterDrawer.Dispose();
                ThrusterDrawer = null;
            }

            ReleaseSharedTextures();
            ThrusterFolderPath = "";
        }

        /// <summary>
        /// Racing/Ships/A Type and Wings/A_wings_12 give Content/Racing/Ships/A Type/Wings/A_wings_12.glb.
        /// </summary>
        public static string GetPartFilePath(string PartFolder, string ModelPart)
        {
            return "Content/" + PartFolder + "/" + ModelPart + ".glb";
        }

        /// <summary>
        /// The maps of the part's metal materials, by material index; the generic effect is loaded with the first.
        /// </summary>
        private Dictionary<int, ShipPartSurface> ReadSurfaces(ModelRoot PartRoot)
        {
            Dictionary<int, ShipPartSurface> DicSurfaceByMaterial = new Dictionary<int, ShipPartSurface>();
            foreach (Material ActiveMaterial in PartRoot.LogicalMaterials)
            {
                ShipPartSurface Surface = ShipPartSurface.Read(PartGraphicsDevice, ActiveMaterial);
                if (Surface == null)
                {
                    continue;
                }

                if (GenericEffect == null)
                {
                    GenericEffect = new ShipPartGenericEffect(Content.Load<Effect>(GenericShaderPath));
                }

                ListSurface.Add(Surface);
                DicSurfaceByMaterial.Add(ActiveMaterial.LogicalIndex, Surface);
            }

            return DicSurfaceByMaterial;
        }

        /// <summary>
        /// The part's unlit materials, by material index; the glow effect is loaded with the first.
        /// </summary>
        private Dictionary<int, ShipPartGlow> ReadGlows(ModelRoot PartRoot)
        {
            Dictionary<int, ShipPartGlow> DicGlowByMaterial = new Dictionary<int, ShipPartGlow>();
            foreach (Material ActiveMaterial in PartRoot.LogicalMaterials)
            {
                ShipPartGlow Glow = ShipPartGlow.Read(PartGraphicsDevice, ActiveMaterial);
                if (Glow == null)
                {
                    continue;
                }

                if (GlowEffect == null)
                {
                    GlowEffect = new ShipPartGlowEffect(Content.Load<Effect>(GlowShaderPath));
                }

                ListGlow.Add(Glow);
                DicGlowByMaterial.Add(ActiveMaterial.LogicalIndex, Glow);
            }

            return DicGlowByMaterial;
        }

        /// <summary>
        /// The part's materials with their own paint, such as a canopy's glass, by material index.
        /// </summary>
        private static Dictionary<int, ShipPartFixedPaint> ReadFixedPaints(ModelRoot PartRoot)
        {
            Dictionary<int, ShipPartFixedPaint> DicFixedPaintByMaterial = new Dictionary<int, ShipPartFixedPaint>();
            foreach (Material ActiveMaterial in PartRoot.LogicalMaterials)
            {
                ShipPartFixedPaint FixedPaint = ShipPartFixedPaint.Read(ActiveMaterial);
                if (FixedPaint != null)
                {
                    DicFixedPaintByMaterial.Add(ActiveMaterial.LogicalIndex, FixedPaint);
                }
            }

            return DicFixedPaintByMaterial;
        }

        private static int GetPaintMaterialIndex(ModelRoot PartRoot)
        {
            foreach (Material ActiveMaterial in PartRoot.LogicalMaterials)
            {
                if (ActiveMaterial.Name == ShipPaintMaterialName)
                {
                    return ActiveMaterial.LogicalIndex;
                }
            }

            return -1;
        }

        /// <summary>
        /// Racing/Ships/A Type gives the content folder Racing/Ships/Thrusters. The drawer is made again only when the folder changes.
        /// </summary>
        private void ShowThrusterFolder(string PartFolder)
        {
            int SeparatorIndex = PartFolder.LastIndexOf('/');
            if (SeparatorIndex < 0)
            {
                return;
            }

            string ShipTypesFolder = PartFolder.Substring(0, SeparatorIndex);
            string FolderPath = ShipTypesFolder + "/" + ThrusterFolder;
            if (FolderPath == ThrusterFolderPath)
            {
                return;
            }

            if (ThrusterDrawer != null)
            {
                ThrusterDrawer.Dispose();
                ThrusterDrawer = null;
            }

            ReleaseSharedTextures();
            ThrusterFolderPath = FolderPath;
            string EnvironmentFolderPath = ShipTypesFolder + "/" + EnvironmentFolder;
            if (Directory.Exists("Content/" + EnvironmentFolderPath))
            {
                EnvironmentCube = RacingEnvironmentCube.Load(PartGraphicsDevice, Content, EnvironmentFolderPath);
            }

            Wear = ShipPartWear.Load(Content, ShipTypesFolder + "/" + ShipPartWear.WearFolder);
            EffectLayerMaps = ShipEffectLayerMaps.Load(Content, ShipTypesFolder + "/" + ShipEffectLayerMaps.EffectLayerFolder);

            if (Directory.Exists("Content/" + FolderPath))
            {
                ThrusterDrawer = new ShipThrusterDrawer(PartGraphicsDevice, Content.Load<Effect>(ThrusterShaderPath), Content, FolderPath);
            }
        }

        /// <summary>
        /// Disposes the environment cube and lets go of the wear layers and effect layer maps, which the content manager owns.
        /// </summary>
        private void ReleaseSharedTextures()
        {
            if (EnvironmentCube != null)
            {
                EnvironmentCube.Dispose();
                EnvironmentCube = null;
            }

            Wear = null;
            EffectLayerMaps = null;
        }

        /// <summary>
        /// Each empty Exhaust node with a child names a thruster mesh and places it in the part's glTF space.
        /// </summary>
        private static List<ShipPartThruster> GetThrusters(ModelRoot PartRoot)
        {
            List<ShipPartThruster> ListThruster = new List<ShipPartThruster>();
            foreach (Node ActiveNode in PartRoot.LogicalNodes)
            {
                if (ActiveNode.Mesh != null || ActiveNode.Name == null || !ActiveNode.Name.StartsWith(ExhaustNodePrefix))
                {
                    continue;
                }

                foreach (Node ActiveChild in ActiveNode.VisualChildren)
                {
                    System.Numerics.Matrix4x4 Placement = ActiveNode.WorldMatrix;
                    ListThruster.Add(new ShipPartThruster(ActiveChild.Name, new Matrix(Placement.M11, Placement.M12, Placement.M13, Placement.M14,
                        Placement.M21, Placement.M22, Placement.M23, Placement.M24, Placement.M31, Placement.M32, Placement.M33, Placement.M34,
                        Placement.M41, Placement.M42, Placement.M43, Placement.M44)));
                }
            }

            return ListThruster;
        }

        /// <summary>
        /// Each empty node of the scene's root without a child is a socket, placed in the part's glTF space.
        /// </summary>
        private static List<ShipPartSocket> GetSockets(ModelRoot PartRoot)
        {
            List<ShipPartSocket> ListSocket = new List<ShipPartSocket>();
            foreach (Node ActiveNode in PartRoot.DefaultScene.VisualChildren)
            {
                if (ActiveNode.Mesh != null || ActiveNode.Name == null || HasChild(ActiveNode))
                {
                    continue;
                }

                System.Numerics.Matrix4x4 Placement = ActiveNode.WorldMatrix;
                ListSocket.Add(new ShipPartSocket(ActiveNode.Name, new Matrix(Placement.M11, Placement.M12, Placement.M13, Placement.M14,
                    Placement.M21, Placement.M22, Placement.M23, Placement.M24, Placement.M31, Placement.M32, Placement.M33, Placement.M34,
                    Placement.M41, Placement.M42, Placement.M43, Placement.M44)));
            }

            return ListSocket;
        }

        private static bool HasChild(Node ParentNode)
        {
            foreach (Node ActiveChild in ParentNode.VisualChildren)
            {
                return true;
            }

            return false;
        }
    }

    /// <summary>
    /// A thruster of a model part: the name of its mesh and its placement in the part's glTF space.
    /// </summary>
    public class ShipPartThruster
    {
        public readonly string MeshName;
        public readonly Matrix Placement;

        public ShipPartThruster(string MeshName, Matrix Placement)
        {
            this.MeshName = MeshName;
            this.Placement = Placement;
        }
    }

    /// <summary>
    /// A socket of a model part: its name in the original and its frame in the part's glTF space.
    /// </summary>
    public class ShipPartSocket
    {
        public readonly string Name;
        public readonly Matrix Placement;

        public ShipPartSocket(string Name, Matrix Placement)
        {
            this.Name = Name;
            this.Placement = Placement;
        }
    }
}
