using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    // A character that makes the motion of a gesture on a flat ground, with another one within its reach. The mouse turns around it and the wheel comes closer.
    // It can also show how wide a blow goes.
    public sealed class GesturePreviewControl : GraphicsDeviceControl
    {
        public enum TargetPoses { None, Standing, OnGround }

        private const string ModelFolder = "Content/Life Sim/Characters/Models/";
        private const string ModelExtension = ".glb";
        private const float GroundSize = 1024f;
        private const int GroundLineCount = 6;
        // How far the one that is struck stands, 5 feet.
        private const float TargetMeters = 1.524f;
        private const float RadiansPerPixel = .01f;
        private const float SteepestPitch = 1.4f;
        private const int ArcSideCount = 24;
        private const float ArcHeight = .4f;

        private MapInfo Ground;
        private PlayerCharacter Performer;
        private PlayerCharacter Target;
        private BasicEffect GroundEffect;
        private VertexPositionColor[] ArrayGroundVertex;
        private GestureMotion ShownMotion;
        private System.Drawing.Point PreviousMouse;
        private float CameraYaw = 1.2f;
        private float CameraPitch = .15f;
        private float CameraMeters = 4.2f;
        private double PosedSeconds;
        private double ElapsedSeconds;
        private double TotalSeconds;
        // The slice of circle a blow covers, 0 for none.
        private float ArcRadians;
        private float ArcMeters;
        private TargetPoses _TargetPose = TargetPoses.Standing;

        // What the one in front of the character does.
        public TargetPoses TargetPose
        {
            get
            {
                return _TargetPose;
            }
            set
            {
                _TargetPose = value;
                Target.Combat.Prone = value == TargetPoses.OnGround;
            }
        }

        // Every body, by its file under Characters/Models: those of the characters first, then those of the creatures.
        public static List<string> GetBodyNames()
        {
            List<string> ListBodyName = new List<string>();
            foreach (string FolderName in new string[] { string.Empty, "Creatures" })
            {
                string[] ArrayBodyPath = Directory.GetFiles(ModelFolder + FolderName, "*" + ModelExtension);
                Array.Sort(ArrayBodyPath, StringComparer.OrdinalIgnoreCase);
                foreach (string BodyPath in ArrayBodyPath)
                {
                    ListBodyName.Add(Path.ChangeExtension(Path.GetRelativePath(ModelFolder, BodyPath), null).Replace('\\', '/'));
                }
            }

            return ListBodyName;
        }

        protected override void Initialize()
        {
            Ground = new MapInfo(new MapContainer("Gesture preview", null), null, null);
            Ground.Kind = GroundKind.Heightmap;
            Ground.Heights = HeightField.Create(GroundSize, 16f, 0f);
            Ground.ViewReady = true;
            Ground.MapMapContainer.SpanX = GroundSize;
            Ground.MapMapContainer.SpanY = GroundSize;
            Vector3 Middle = new Vector3(GroundSize * .5f, GroundSize * .5f, 0f);
            Performer = CreateCharacter(Middle, 0f);
            Target = CreateCharacter(Middle + new Vector3(0f, TargetMeters * PracticeMath.UnitsPerMeter, 0f), MathHelper.Pi);
            GroundEffect = new BasicEffect(GraphicsDevice);
            GroundEffect.VertexColorEnabled = true;
            CreateGround();
        }

        private PlayerCharacter CreateCharacter(Vector3 Position, float Yaw)
        {
            PlayerCharacter NewCharacter = new PlayerCharacter(null, Ground, Position);
            NewCharacter.AI.AIControlled = false;
            NewCharacter.MaxHP = 100;
            NewCharacter.CurrentHP = 100;
            NewCharacter.RotationMatrix = Matrix.CreateRotationY(Yaw);
            return NewCharacter;
        }

        // A line every half meter, for the eye to see whether the feet hold.
        private void CreateGround()
        {
            float Step = PracticeMath.UnitsPerMeter * .5f;
            float Reach = Step * GroundLineCount;
            List<VertexPositionColor> ListVertex = new List<VertexPositionColor>();
            for (int L = -GroundLineCount; L <= GroundLineCount; L++)
            {
                Color LineColor = new Color(110, 118, 130);
                if (L == 0)
                {
                    LineColor = new Color(170, 178, 190);
                }

                ListVertex.Add(new VertexPositionColor(new Vector3(L * Step, 0f, -Reach), LineColor));
                ListVertex.Add(new VertexPositionColor(new Vector3(L * Step, 0f, Reach), LineColor));
                ListVertex.Add(new VertexPositionColor(new Vector3(-Reach, 0f, L * Step), LineColor));
                ListVertex.Add(new VertexPositionColor(new Vector3(Reach, 0f, L * Step), LineColor));
            }

            ArrayGroundVertex = ListVertex.ToArray();
        }

        public void ShowBody(string BodyName)
        {
            Wear(Performer, BodyName);
            if (Target.Animation.BodyModel == null)
            {
                Wear(Target, BodyName);
            }
        }

        private void Wear(PlayerCharacter Wearer, string BodyName)
        {
            Wearer.Model3DPath = ModelFolder + BodyName + ModelExtension;
            Wearer.Animation.WearSelectedBodyModel(GraphicsDevice);
        }

        // HeldWeapon: null for empty hands.
        public void ShowWeapon(Weapon HeldWeapon)
        {
            Performer.Combat.Equip(HeldWeapon);
            // The next frame starts the motion again, with these hands.
            Performer.Animation.EndActionMotion();
        }

        public void ShowMotion(GestureMotion ShownMotion)
        {
            this.ShownMotion = ShownMotion;
            Performer.Animation.EndActionMotion();
        }

        // What the body does when it doesn't have the animation of a blow: the usual one of the weapon.
        public GestureMotion GetKnownMotion(Weapon AttackWeapon, GestureMotion WantedMotion)
        {
            return Performer.Animation.GetKnownMotion(AttackWeapon, WantedMotion);
        }

        // How wide the blow goes, as far as it reaches the target.
        public void ShowArc(float ArcDegrees, Weapon AttackWeapon)
        {
            ArcRadians = MathHelper.ToRadians(ArcDegrees);
            ArcMeters = OverworldEncounter.GetMeleeReachUnits(Performer, Target, AttackWeapon) / PracticeMath.UnitsPerMeter;
        }

        public bool KnowsMotion()
        {
            return ShownMotion != null && Performer.Animation.BodyModel != null && new List<string>(Performer.Animation.BodyModel.AnimationNames).Contains(ShownMotion.ClipName);
        }

        // The length of the animation, 0 when the body doesn't have it.
        public float GetMotionSeconds()
        {
            if (!KnowsMotion())
            {
                return 0f;
            }

            return Convert.ToSingle(Performer.Animation.BodyModel.AnimationDuration(ShownMotion.ClipName));
        }

        // MotionSeconds: where the motion is. ElapsedSeconds: since the frame before, for the hair and the clothes.
        public void ShowMoment(double MotionSeconds, double ElapsedSeconds)
        {
            PosedSeconds = MotionSeconds;
            this.ElapsedSeconds += ElapsedSeconds;
            Invalidate();
        }

        private void PoseBodies()
        {
            TotalSeconds += ElapsedSeconds;
            GameTime Frame = new GameTime(TimeSpan.FromSeconds(TotalSeconds), TimeSpan.FromSeconds(ElapsedSeconds));
            ElapsedSeconds = 0d;
            if (KnowsMotion())
            {
                if (!Performer.Animation.IsPlayingCombatClip(ShownMotion.ClipName))
                {
                    Performer.Animation.PlayActionAttack(Performer.Combat.CurrentWeapon(), ShownMotion);
                }

                // The body goes back to its legs at the very end.
                Performer.Animation.SetActionClipSeconds(Math.Min(PosedSeconds, GetMotionSeconds() - .001d));
            }

            Performer.Animation.PoseBody(Frame);
            Target.Animation.PoseBody(Frame);
        }

        protected override void Draw()
        {
            GraphicsDevice.Clear(new Color(70, 80, 95));
            if (Performer.Animation.BodyModel == null)
            {
                return;
            }

            PoseBodies();
            float UnitsPerMeter = PracticeMath.UnitsPerMeter;
            Vector3 Center = new Vector3(Performer.Position.X, .9f * UnitsPerMeter, Performer.Position.Y + .4f * UnitsPerMeter);
            Vector3 Away = new Vector3(MathF.Sin(CameraYaw) * MathF.Cos(CameraPitch), MathF.Sin(CameraPitch), MathF.Cos(CameraYaw) * MathF.Cos(CameraPitch));
            Matrix View = Matrix.CreateLookAt(Center + Away * CameraMeters * UnitsPerMeter, Center, Vector3.Up);
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(40f), ClientSize.Width / (float)ClientSize.Height, 1f, 4000f);
            GraphicsDevice.BlendState = BlendState.Opaque;
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            GroundEffect.World = Matrix.CreateTranslation(Performer.Position.X, 0f, Performer.Position.Y);
            GroundEffect.View = View;
            GroundEffect.Projection = Projection;
            DrawLines(ArrayGroundVertex);
            if (ArcRadians > 0f)
            {
                DrawLines(CreateArc());
            }

            DrawCharacters(View, Projection, Away);
        }

        private void DrawLines(VertexPositionColor[] ArrayVertex)
        {
            foreach (EffectPass GroundPass in GroundEffect.CurrentTechnique.Passes)
            {
                GroundPass.Apply();
                GraphicsDevice.DrawUserPrimitives(PrimitiveType.LineList, ArrayVertex, 0, ArrayVertex.Length / 2);
            }
        }

        // The edge of the slice, just over the ground.
        private VertexPositionColor[] CreateArc()
        {
            Color ArcColor = new Color(255, 190, 90);
            List<Vector3> ListPoint = new List<Vector3>();
            ListPoint.Add(new Vector3(0f, ArcHeight, 0f));
            for (int S = 0; S <= ArcSideCount; S++)
            {
                float Yaw = ArcRadians * (S / (float)ArcSideCount - .5f);
                ListPoint.Add(new Vector3(MathF.Sin(Yaw), 0f, MathF.Cos(Yaw)) * ArcMeters * PracticeMath.UnitsPerMeter + new Vector3(0f, ArcHeight, 0f));
            }

            List<VertexPositionColor> ListVertex = new List<VertexPositionColor>();
            for (int P = 0; P < ListPoint.Count; P++)
            {
                ListVertex.Add(new VertexPositionColor(ListPoint[P], ArcColor));
                ListVertex.Add(new VertexPositionColor(ListPoint[(P + 1) % ListPoint.Count], ArcColor));
            }

            return ListVertex.ToArray();
        }

        // The game lights them by its sky. Here the light comes from the eye, a little from above.
        private void DrawCharacters(Matrix View, Matrix Projection, Vector3 Away)
        {
            Vector3 SkyDirection = SkyDraw.KeyDirection;
            Vector3 SkyColor = SkyDraw.KeyColor;
            Vector3 SkyAmbient = SkyDraw.SkyAmbient;
            SkyDraw.KeyDirection = Vector3.Normalize(Away + new Vector3(0f, .8f, 0f));
            SkyDraw.KeyColor = new Vector3(.9f);
            SkyDraw.SkyAmbient = new Vector3(.55f);
            if (TargetPose != TargetPoses.None)
            {
                Target.Rendering.Draw3DOnMap(GraphicsDevice, View, Projection, Vector3.Zero, true);
            }

            Performer.Rendering.Draw3DOnMap(GraphicsDevice, View, Projection, Vector3.Zero, true);
            SkyDraw.KeyDirection = SkyDirection;
            SkyDraw.KeyColor = SkyColor;
            SkyDraw.SkyAmbient = SkyAmbient;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            // The wheel goes to the control that has the focus.
            Focus();
            PreviousMouse = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (e.Button != MouseButtons.None)
            {
                CameraYaw -= (e.X - PreviousMouse.X) * RadiansPerPixel;
                CameraPitch = Math.Clamp(CameraPitch + (e.Y - PreviousMouse.Y) * RadiansPerPixel, -.1f, SteepestPitch);
            }

            PreviousMouse = e.Location;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            CameraMeters = Math.Clamp(CameraMeters * MathF.Pow(.9f, e.Delta / 120f), 1.2f, 15f);
        }

        private static void TakeOff(PlayerCharacter Wearer)
        {
            if (Wearer.Animation.BodyModel != null)
            {
                Wearer.Animation.BodyModel.Dispose();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && Performer != null)
            {
                TakeOff(Performer);
                TakeOff(Target);
                GroundEffect.Dispose();
                Performer = null;
            }

            base.Dispose(disposing);
        }
    }
}
