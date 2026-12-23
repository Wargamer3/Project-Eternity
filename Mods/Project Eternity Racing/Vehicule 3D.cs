using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using BepuPhysics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Draws the ship as the model of its vehicle's layout at the body's current pose, painted in the ship's paint with its decal, or in the vampire colors without a decal once it is one.
    /// A layout with model parts draws them instead of its shapes, their paint slots in the body color, with the metallic paint and the decal on the front.
    /// A metallic paint draws its painted shapes with the metallic paint drawer; the canopy and a vampire stay plain.
    /// The model shrinks with the build progress, which stands in for the native ship's dissolving material, and darkens with the hull's burn.
    /// While the engine runs, the model parts' thrusters glow in the engine's color, the original's thruster meshes stretched with the thrust;
    /// a ship drawn from shapes instead has a flame cone out of each nozzle.
    /// As in the original (AFIVehicle's thruster update, 82D556E8 and 82D559A8 in the Xbox 360 executable), a thrust that jumps up kicks the thrusters
    /// to their longest and, unless the brake boost is charging, flares each thruster with PS_thruster_flare, the boost state EBOOST_BOOST.
    /// The same thruster update (82D559A8) steps the boost state the thrusters' particle components play, and 82D557C0 sets each component's
    /// system and scale as the state starts.
    /// </summary>
    public class Vehicule3D : Vehicule
    {
        /// <summary>
        /// The original's boost states of the thrusters' effects, in its order. A state that starts an effect lasts one update.
        /// </summary>
        public enum ThrusterEffectStates { None, ChargeStarted, Charging, Stopped, Boosted, ThrustKicked, OverHeatStarted, OverHeating }

        /// <summary>
        /// Brightness the hull loses on turning medium damaged, then high damaged, then sploding, as the original's burn adjustments.
        /// </summary>
        private const float BurnAdjustMedium = 0.2f;
        private const float BurnAdjustHigh = 0.4f;
        private const float BurnAdjustSplode = 0.45f;
        /// <summary>
        /// Flame length with no thrust and at full thrust, as shares of the hull's length.
        /// </summary>
        private const float IdleFlameShare = 0.1f;
        private const float FullFlameShare = 0.5f;
        private const float FlameOpacity = 0.8f;
        /// <summary>
        /// The original's thruster length: the thrust follows the input, kicked to KickedThrust when the input jumps up by more than the square root
        /// of KickThrustJumpSquared, and falls back at ThrustFallRate a second; the thrusters stretch to the thrust times ThrusterLengthPerThrust,
        /// at most MaxThrusterLength. Their glow is the engine's thruster color times its alpha, as the original's GlowColour.
        /// </summary>
        public const float KickedThrust = 4f;
        public const float KickThrustJumpSquared = 0.125f;
        public const float ThrustFallRate = 5f;
        public const float ThrusterLengthPerThrust = 2.5f;
        public const float MaxThrusterLength = 4f;

        private readonly ShipPaint Paint;
        private readonly ShipModelLayout ModelLayout;
        /// <summary>
        /// The model parts the craft picks from the layout's part folder.
        /// </summary>
        private readonly List<string> ListModelPart;
        private readonly SolidShapeDrawer HullDrawer;
        private readonly DecalShapeDrawer DecalDrawer;
        private readonly TranslucentShapeDrawer FlameDrawer;
        private readonly ShapeMesh FlameShape;
        private readonly Matrix DefaultProjection;
        /// <summary>
        /// Built at load from the model layout, in the hull of the ship's physics.
        /// </summary>
        private ShipModel Model;
        /// <summary>
        /// Loaded with the model when the paint has a decal.
        /// </summary>
        private Texture2D DecalTexture;
        /// <summary>
        /// Made at load when the paint is metallic.
        /// </summary>
        private MetallicPaintDrawer PaintDrawer;
        /// <summary>
        /// Made at load, for the model parts' paint: its metallic look, decal and environment reflection.
        /// </summary>
        private ShipPartPaintEffect PartPaintEffect;
        /// <summary>
        /// The paint of a vampire, which a ship becomes when the vampire race converts it.
        /// </summary>
        private ShipPartVampirePaintEffect PartVampirePaintEffect;
        /// <summary>
        /// How dirty the model parts look, from 0 for clean to 1, as the original dirties ships on its dirty tracks. Nothing dirties them yet.
        /// </summary>
        public float DirtShare;
        /// <summary>
        /// Loaded with the model; it has no part when the layout draws shapes.
        /// </summary>
        private ShipModelParts PartModels;
        /// <summary>
        /// Seconds the ship has run, which scrolls the thrusters' cloud.
        /// </summary>
        private float ThrusterTime;
        private readonly ShipDamageEffects DamageEffects;
        private readonly ShipImpactEffects ImpactEffects;
        private readonly ShipWaterEffects WaterEffects;
        private readonly ShipHoverEffects HoverEffects;
        private readonly ShipWingTrailEffects WingTrailEffects;

        /// <summary>
        /// The system each thruster's particle component plays, by thruster, null before its first or once killed.
        /// </summary>
        private readonly List<SceneryParticleSystem> ListThrusterSystem;

        /// <summary>
        /// The scale of the thrusters' particle components, set with their system.
        /// </summary>
        private float ThrusterSystemScale;
        private ThrusterEffectStates ThrusterEffectState;

        /// <summary>
        /// Set when the thrust jumps up, until the next effects update.
        /// </summary>
        private bool HasThrustKicked;
        /// <summary>
        /// The thrust the thrusters show, which follows the input with the original's kick and fall.
        /// </summary>
        private float ThrusterThrust;

        public Vehicule3D(GraphicsDevice g, Vector3 Position, ShipPaint Paint, ShipModelLayout ModelLayout, List<string> ListModelPart, ShipEffectSettings EffectSettings)
            : base(g, Matrix.Identity)
        {
            this.Paint = Paint;
            this.ModelLayout = ModelLayout;
            this.ListModelPart = ListModelPart;
            this.EffectSettings = EffectSettings;
            ListThrusterSystem = new List<SceneryParticleSystem>();
            DamageEffects = new ShipDamageEffects(EffectSettings);
            ImpactEffects = new ShipImpactEffects();
            WaterEffects = new ShipWaterEffects(EffectSettings);
            HoverEffects = new ShipHoverEffects();
            WingTrailEffects = new ShipWingTrailEffects(EffectSettings);

            HullDrawer = new SolidShapeDrawer(g);
            DecalDrawer = new DecalShapeDrawer(g);
            FlameDrawer = new TranslucentShapeDrawer(g);
            FlameShape = ShapeMesh.CreateUnitCone();
            DefaultProjection = Matrix.CreatePerspectiveFieldOfView(Camera3D.DefaultFieldOfView, g.Viewport.AspectRatio, Camera3D.DefaultNearPlane, Camera3D.DefaultFarPlane);
            TeleportRelative(Position);
        }

        /// <summary>
        /// The ship must already be in the ship world, so that its hull is known.
        /// </summary>
        public override void Load(ContentManager Content, GraphicsDevice g)
        {
            Model = new ShipModel(Simulation.Physics, ModelLayout, Paint);
            PartModels = new ShipModelParts(g, Content);
            PartModels.ShowParts(ModelLayout.PartFolder, ListModelPart);
            if (Paint.HasDecal())
            {
                DecalTexture = Content.Load<Texture2D>(Paint.DecalPath);
            }

            if (Paint.IsMetallic)
            {
                PaintDrawer = new MetallicPaintDrawer(g, Content.Load<Effect>("Shaders/Racing Metallic Paint"));
            }

            Texture2D CustomTexture = null;
            if (Paint.HasCustomTexture())
            {
                CustomTexture = Content.Load<Texture2D>(Paint.CustomTexturePath);
            }

            PartPaintEffect = new ShipPartPaintEffect(Content.Load<Effect>("Shaders/Racing Ship Part Paint"), Paint, DecalTexture, CustomTexture);
            PartVampirePaintEffect = new ShipPartVampirePaintEffect(Content);
        }

        /// <summary>
        /// Frees the model parts' buffers and textures and their environment cube, which the content manager does not own.
        /// </summary>
        public override void Unload()
        {
            PartModels.Unload();
        }

        protected override void DoUpdate(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            ThrusterTime += DeltaTime;
            UpdateThrusterThrust(DeltaTime);
            if (!Simulation.IsReplayed)
            {
                Simulation.EffectLayer.Update(DeltaTime);
            }
        }

        public override void Draw(CustomSpriteBatch g, Matrix View)
        {
            Draw(g, View, DefaultProjection);
        }

        public override void Draw(CustomSpriteBatch g, Matrix View, Matrix Projection)
        {
            Matrix HullToWorld = GetHullToWorld();
            float Brightness = GetBurnBrightness();

            if (PartModels.HasParts())
            {
                PartPaintEffect.WearColor = ShipPartWear.GetWearColor(Simulation.Damage.GetDamageShare(), DirtShare);
                PartVampirePaintEffect.VertexValue = Brightness;
                PartVampirePaintEffect.Time = ThrusterTime;
                SetPaintEffectLayer();
                PartModels.Draw(View, Projection, HullToWorld, Simulation.Physics, GetPaintColor(ShipModelPart.Paints.Body), Brightness, PartPaintEffect,
                    GetPartVampirePaintEffect(), Simulation.Engine.GetThrusterGlow(), ThrusterTime);
            }
            else
            {
                DrawShapes(View, Projection, HullToWorld, Brightness);
            }

            float FlameShare = GetFlameShare();
            if (FlameShare <= 0f)
            {
                return;
            }

            Vector3 ThrusterGlow = Simulation.Engine.GetThrusterGlow();
            if (PartModels.HasParts())
            {
                float ThrusterLength = Math.Min(ThrusterThrust * ThrusterLengthPerThrust, MaxThrusterLength);
                PartModels.DrawThrusters(View, Projection, HullToWorld, Simulation.Physics, ThrusterGlow, ThrusterLength, ThrusterTime);
                return;
            }

            Color FlameColor = new Color(ThrusterGlow);

            FlameDrawer.Begin(View, Projection);
            foreach (Vector3 Nozzle in Model.ListNozzle)
            {
                FlameDrawer.Draw(FlameShape, Model.GetFlamePlacement(Nozzle, FlameShare) * HullToWorld, FlameColor, FlameOpacity);
            }

            FlameDrawer.End();
        }

        public override void SetLight(ModelLight ShipLight)
        {
            PartModels.SetLight(ShipLight);
        }

        public override void SetLevelEnvironment(TextureCube MapEnvironment)
        {
            PartModels.SetLevelEnvironment(MapEnvironment);
        }

        /// <summary>
        /// The model parts, or the layout's shapes when it has none. The decals lie on the shapes and the thrusters are see-through, so neither is drawn.
        /// </summary>
        public override void DrawSceneDepth(ShipSceneDepthDrawer DepthDrawer)
        {
            Matrix HullToWorld = GetHullToWorld();
            if (PartModels.HasParts())
            {
                PartModels.DrawSceneDepth(DepthDrawer, HullToWorld, Simulation.Physics);
                return;
            }

            foreach (ShipModelPart ActivePart in Model.ListPart)
            {
                DepthDrawer.DrawShape(ActivePart.Shape, ActivePart.HullPlacement * HullToWorld);
            }
        }

        /// <summary>
        /// The layout's shapes in their paint, the metallic ones with the metallic paint drawer, and the decal over the decal parts.
        /// The brightness is linear, as the model parts take it; the shape drawers take display colours, so it is raised to the display's.
        /// </summary>
        private void DrawShapes(Matrix View, Matrix Projection, Matrix HullToWorld, float Brightness)
        {
            float DisplayBrightness = Convert.ToSingle(Math.Pow(Brightness, 1f / LinearColor.DisplayGamma));
            HullDrawer.Begin(View, Projection);
            foreach (ShipModelPart ActivePart in Model.ListPart)
            {
                if (!HasMetallicPaint(ActivePart.Paint))
                {
                    Color PartColor = new Color(GetPaintColor(ActivePart.Paint).ToVector3() * DisplayBrightness);
                    HullDrawer.Draw(ActivePart.Shape, ActivePart.HullPlacement * HullToWorld, PartColor);
                }
            }

            HullDrawer.End();

            if (Paint.IsMetallic && !IsVampire)
            {
                PaintDrawer.Begin(View, Projection, Paint);
                foreach (ShipModelPart ActivePart in Model.ListPart)
                {
                    if (HasMetallicPaint(ActivePart.Paint))
                    {
                        Color PartColor = new Color(GetPaintColor(ActivePart.Paint).ToVector3() * DisplayBrightness);
                        PaintDrawer.Draw(ActivePart.Shape, ActivePart.HullPlacement * HullToWorld, PartColor);
                    }
                }

                PaintDrawer.End();
            }

            if (!IsVampire && Paint.HasDecal())
            {
                DecalDrawer.Begin(View, Projection, DecalTexture);
                foreach (ShipModelPart ActiveDecalPart in Model.ListDecalPart)
                {
                    DecalDrawer.Draw(ActiveDecalPart.Shape, ActiveDecalPart.HullPlacement * HullToWorld, DisplayBrightness);
                }

                DecalDrawer.End();
            }
        }

        /// <summary>
        /// Plays the ship's damage, magnets, hits, collisions, hover, wing trail and water effects, then steps the thrusters' boost state, sets the system of every thruster's particle component
        /// as a state starts, and moves the components with the thrusters. A ship drawn with shapes has no thruster to play them on.
        /// </summary>
        public override void UpdateEffects(RaceEffects Effects, float DeltaTime)
        {
            UpdateDamageEffects(Effects, DeltaTime);
            Matrix BodyToSimulation = RaceEffects.ToSimulationFrame(GetBodyToWorld());
            ImpactEffects.Update(Effects, Simulation, ImpactSettings, BodyToSimulation, DeltaTime);
            HoverEffects.Update(Effects, Simulation, ImpactSettings, BodyToSimulation, DeltaTime);
            Vector3 LeftWingLocation = GetSocketSimulationLocation(EffectSettings.LeftWingSocket);
            Vector3 RightWingLocation = GetSocketSimulationLocation(EffectSettings.RightWingSocket);
            WingTrailEffects.Update(Effects, Simulation, BodyToSimulation, LeftWingLocation, RightWingLocation, DeltaTime);
            WaterEffects.Update(Effects, Simulation, ListNewWaterSplash, BodyToSimulation, DeltaTime);
            ListNewWaterSplash.Clear();
            if (!PartModels.HasParts())
            {
                return;
            }

            UpdateThrusterEffectState();
            List<Matrix> ListSocketToSimulation = GetThrusterSockets();
            while (ListThrusterSystem.Count < ListSocketToSimulation.Count)
            {
                ListThrusterSystem.Add(null);
            }

            switch (ThrusterEffectState)
            {
                case ThrusterEffectStates.ChargeStarted:
                    SetThrusterSystems(Effects, EffectSettings.ChargeBoostEffect, EffectSettings.ChargeBoostScale, ListSocketToSimulation);
                    break;

                case ThrusterEffectStates.Stopped:
                    KillThrusterSystems(Effects);
                    break;

                case ThrusterEffectStates.Boosted:
                    SetThrusterSystems(Effects, EffectSettings.BrakeBoostEffect, EffectSettings.BrakeBoostScale, ListSocketToSimulation);
                    break;

                case ThrusterEffectStates.ThrustKicked:
                    SetThrusterSystems(Effects, EffectSettings.ThrustBoostEffect, EffectSettings.ThrustBoostScale, ListSocketToSimulation);
                    break;

                case ThrusterEffectStates.OverHeatStarted:
                    SetThrusterSystems(Effects, EffectSettings.OverHeatBoostEffect, EffectSettings.OverHeatBoostScale, ListSocketToSimulation);
                    break;
            }

            for (int T = 0; T < ListSocketToSimulation.Count; T++)
            {
                if (ListThrusterSystem[T] != null)
                {
                    ListThrusterSystem[T].MoveTo(GetComponentToSimulation(ListSocketToSimulation[T]), DeltaTime);
                }
            }
        }

        /// <summary>
        /// The damage smoke follows its socket of the model parts, or the ship's origin without it; the other damage systems and the hits follow the origin.
        /// </summary>
        public override Vector3 GetSocketSimulationLocation(string SocketName)
        {
            if (PartModels.HasSocket(SocketName))
            {
                return RaceEffects.ToSimulationFrame(PartModels.GetSocketToWorld(SocketName, GetHullToWorld(), Simulation.Physics)).Translation;
            }

            return RaceEffects.ToSimulationFrame(GetBodyToWorld()).Translation;
        }

        private void UpdateDamageEffects(RaceEffects Effects, float DeltaTime)
        {
            Matrix BodyToSimulation = RaceEffects.ToSimulationFrame(GetBodyToWorld());
            Matrix SmokeToSimulation = BodyToSimulation;
            if (PartModels.HasSocket(EffectSettings.DamageSmokeSocket))
            {
                SmokeToSimulation = RaceEffects.ToSimulationFrame(PartModels.GetSocketToWorld(EffectSettings.DamageSmokeSocket, GetHullToWorld(), Simulation.Physics));
            }

            DamageEffects.UpdateDamage(Effects, Simulation.Damage, SmokeToSimulation, BodyToSimulation, DeltaTime);
            DamageEffects.UpdateMagnets(Effects, Simulation.MagnetStage, BodyToSimulation, DeltaTime);
            if (HasNewWeaponHit)
            {
                DamageEffects.PlayWeaponHit(Effects, BodyToSimulation);
                HasNewWeaponHit = false;
            }

            if (HasNewEMPHit)
            {
                DamageEffects.PlayEMPHit(Effects, BodyToSimulation);
                HasNewEMPHit = false;
            }

            DamageEffects.MoveHits(BodyToSimulation, DeltaTime);
        }

        /// <summary>
        /// The original's step of the boost state: a charge starts from rest, ahead of a thrust jump; a charge let go with the thrust held boosts,
        /// let go otherwise stops, and past the overheat share of the most charge overheats. An overheat stops once the charge is let go with the thrust
        /// held, or once the engine is no longer charging nor stalled by the overcharge. A state that starts an effect returns to rest the next update.
        /// </summary>
        private void UpdateThrusterEffectState()
        {
            ShipBrakeBoost ActiveBrakeBoost = Simulation.BrakeBoost;
            switch (ThrusterEffectState)
            {
                case ThrusterEffectStates.None:
                    if (ActiveBrakeBoost.IsCharging)
                    {
                        ThrusterEffectState = ThrusterEffectStates.ChargeStarted;
                    }
                    else if (HasThrustKicked)
                    {
                        ThrusterEffectState = ThrusterEffectStates.ThrustKicked;
                    }

                    break;

                case ThrusterEffectStates.ChargeStarted:
                    ThrusterEffectState = ThrusterEffectStates.Charging;
                    break;

                case ThrusterEffectStates.Charging:
                    if (ActiveBrakeBoost.IsDischarging)
                    {
                        ThrusterEffectState = ThrusterEffectStates.Boosted;
                    }
                    else if (!ActiveBrakeBoost.IsCharging)
                    {
                        ThrusterEffectState = ThrusterEffectStates.Stopped;
                    }
                    else if (ActiveBrakeBoost.BrakeBoostTime / Simulation.Thrust.BrakeBoostMaxTime > EffectSettings.OverHeatChargeShare)
                    {
                        ThrusterEffectState = ThrusterEffectStates.OverHeatStarted;
                    }

                    break;

                case ThrusterEffectStates.Stopped:
                case ThrusterEffectStates.Boosted:
                case ThrusterEffectStates.ThrustKicked:
                    ThrusterEffectState = ThrusterEffectStates.None;
                    break;

                case ThrusterEffectStates.OverHeatStarted:
                    ThrusterEffectState = ThrusterEffectStates.OverHeating;
                    break;

                case ThrusterEffectStates.OverHeating:
                    if (ActiveBrakeBoost.IsDischarging || (!ActiveBrakeBoost.IsCharging && Simulation.State != ShipSimulation.ShipSimulationStates.Stalled))
                    {
                        ThrusterEffectState = ThrusterEffectStates.Stopped;
                    }

                    break;
            }

            HasThrustKicked = false;
        }

        /// <summary>
        /// Gives every thruster's particle component the system at that scale, which drops the particles of the one it played, as the original's
        /// SetTemplate does, its glow parameter set to the engine's thruster glow, as the original sets the current thrust color.
        /// </summary>
        private void SetThrusterSystems(RaceEffects Effects, string SystemName, float SystemScale, List<Matrix> ListSocketToSimulation)
        {
            KillThrusterSystems(Effects);
            ThrusterSystemScale = SystemScale;
            Vector3 GlowColor = Simulation.Engine.GetThrusterGlow();
            for (int T = 0; T < ListSocketToSimulation.Count; T++)
            {
                SceneryParticleSystem StartedSystem = Effects.StartSystem(SystemName, GetComponentToSimulation(ListSocketToSimulation[T]));
                if (StartedSystem != null && !string.IsNullOrEmpty(EffectSettings.GlowColorParameter))
                {
                    StartedSystem.SetParameter(EffectSettings.GlowColorParameter, GlowColor);
                }

                ListThrusterSystem[T] = StartedSystem;
            }
        }

        /// <summary>
        /// Stops every thruster's particle component and kills its particles.
        /// </summary>
        private void KillThrusterSystems(RaceEffects Effects)
        {
            for (int T = 0; T < ListThrusterSystem.Count; T++)
            {
                if (ListThrusterSystem[T] != null)
                {
                    Effects.RemoveSystem(ListThrusterSystem[T]);
                    ListThrusterSystem[T] = null;
                }
            }
        }

        private Matrix GetComponentToSimulation(Matrix SocketToSimulation)
        {
            Matrix ComponentToSimulation = SocketToSimulation;
            ComponentToSimulation.Right = SocketToSimulation.Right * ThrusterSystemScale;
            ComponentToSimulation.Up = SocketToSimulation.Up * ThrusterSystemScale;
            ComponentToSimulation.Backward = SocketToSimulation.Backward * ThrusterSystemScale;
            return ComponentToSimulation;
        }

        /// <summary>
        /// Each thruster's socket frame in simulation space, unscaled, where its particle component is attached.
        /// </summary>
        private List<Matrix> GetThrusterSockets()
        {
            List<Matrix> ListSocketToSimulation = new List<Matrix>();
            foreach (Matrix SocketToWorld in PartModels.GetThrusterSockets(GetHullToWorld(), Simulation.Physics))
            {
                ListSocketToSimulation.Add(RaceEffects.ToSimulationFrame(SocketToWorld));
            }

            return ListSocketToSimulation;
        }

        /// <summary>
        /// Takes the hull's frame, in simulation units from the hull's center, to the world at the body's current pose.
        /// The build progress scales the ship around the hull's center.
        /// </summary>
        private Matrix GetHullToWorld()
        {
            PhysicsConstants Physics = Simulation.Physics;
            Matrix HullToBody = Matrix.CreateScale(BuildProgress) * Matrix.CreateTranslation(Physics.HullForwardOffset, 0f, Physics.HullUpOffset);
            return HullToBody * GetBodyToWorld();
        }

        /// <summary>
        /// Takes the body's frame, in simulation units from its origin, to the world at its current pose.
        /// </summary>
        private Matrix GetBodyToWorld()
        {
            RigidPose BodyPose = Simulation.GetBodyPose();

            Matrix SimulationToWorldAxes = Matrix.Identity;
            SimulationToWorldAxes.Right = ToXna(ShipSimulationSpace.ToWorldAxes(System.Numerics.Vector3.UnitX));
            SimulationToWorldAxes.Up = ToXna(ShipSimulationSpace.ToWorldAxes(System.Numerics.Vector3.UnitY));
            SimulationToWorldAxes.Backward = ToXna(ShipSimulationSpace.ToWorldAxes(System.Numerics.Vector3.UnitZ));

            Matrix BodyToWorld = Matrix.CreateScale(1f / ShipSimulationSpace.UnitsPerWorldUnit) * SimulationToWorldAxes;
            Quaternion Orientation = new Quaternion(BodyPose.Orientation.X, BodyPose.Orientation.Y, BodyPose.Orientation.Z, BodyPose.Orientation.W);

            return BodyToWorld * Matrix.CreateFromQuaternion(Orientation) * Matrix.CreateTranslation(ToXna(BodyPose.Position));
        }

        /// <summary>
        /// The canopy is glass, and a vampire wears its own colors.
        /// </summary>
        private bool HasMetallicPaint(ShipModelPart.Paints PartPaint)
        {
            return Paint.IsMetallic && !IsVampire && PartPaint != ShipModelPart.Paints.Canopy;
        }

        /// <summary>
        /// The paint shows the glow of the ship's effect layer, black when it shows none, the vampire's paint as the others'.
        /// </summary>
        private void SetPaintEffectLayer()
        {
            ShipEffectLayer EffectLayer = Simulation.EffectLayer;
            if (EffectLayer.ShownLayer == ShipEffectLayer.Layers.None)
            {
                PartPaintEffect.EffectLayerColor = Vector3.Zero;
                PartVampirePaintEffect.EffectLayerColor = Vector3.Zero;
                return;
            }

            ShipEffectLayerSettings ShownLayerSettings = EffectLayer.GetShownSettings();
            PartPaintEffect.EffectLayerColor = ShownLayerSettings.GetColor() * EffectLayer.Fade;
            PartPaintEffect.EffectLayerMap1 = ShownLayerSettings.Map1;
            PartPaintEffect.EffectLayerMap2 = ShownLayerSettings.Map2;
            PartPaintEffect.EffectLayerAnimation = EffectLayer.Animation;
            PartVampirePaintEffect.EffectLayerColor = PartPaintEffect.EffectLayerColor;
            PartVampirePaintEffect.EffectLayerMap1 = ShownLayerSettings.Map1;
            PartVampirePaintEffect.EffectLayerMap2 = ShownLayerSettings.Map2;
        }

        private ShipPartVampirePaintEffect GetPartVampirePaintEffect()
        {
            if (IsVampire)
            {
                return PartVampirePaintEffect;
            }

            return null;
        }

        private Color GetPaintColor(ShipModelPart.Paints PartPaint)
        {
            if (IsVampire)
            {
                return ShipPaintColors.GetVampirePartColor(PartPaint);
            }

            return ShipPaintColors.GetPartColor(PartPaint, Paint.GetBaseColor());
        }

        /// <summary>
        /// Each damage state from medium on takes its burn adjustment away from the hull's brightness, down to black.
        /// </summary>
        private float GetBurnBrightness()
        {
            switch (Simulation.Damage.State)
            {
                case ShipDamage.DamageStates.MediumDamage:
                    return 1f - BurnAdjustMedium;

                case ShipDamage.DamageStates.HighDamage:
                    return 1f - BurnAdjustMedium - BurnAdjustHigh;

                case ShipDamage.DamageStates.Sploding:
                case ShipDamage.DamageStates.Sploded:
                    return Math.Max(0f, 1f - BurnAdjustMedium - BurnAdjustHigh - BurnAdjustSplode);

                default:
                    return 1f;
            }
        }

        /// <summary>
        /// The original's thrust for the thrusters: a jump up in the input kicks it and flares the thrusters, unless the brake boost is charging;
        /// it falls back to a lower input at ThrustFallRate a second and follows a higher one at once. A stopped engine gives no thrust.
        /// </summary>
        private void UpdateThrusterThrust(float DeltaTime)
        {
            float TargetThrust = Simulation.Input.ThrustAmount;
            if (GetFlameShare() <= 0f)
            {
                TargetThrust = 0f;
            }

            float Jump = ThrusterThrust - TargetThrust;
            if (TargetThrust > ThrusterThrust && Jump * Jump > KickThrustJumpSquared)
            {
                ThrusterThrust = KickedThrust;
                if (!Simulation.BrakeBoost.IsCharging)
                {
                    HasThrustKicked = true;
                }
            }
            else if (TargetThrust < ThrusterThrust)
            {
                ThrusterThrust += (TargetThrust - ThrusterThrust) * Math.Min(DeltaTime * ThrustFallRate, 1f);
            }
            else
            {
                ThrusterThrust = TargetThrust;
            }
        }

        /// <summary>
        /// The engine runs unless the ship tumbles, is shut down, is disabled or is being reset.
        /// </summary>
        private float GetFlameShare()
        {
            if (Simulation.IsDisabled || Simulation.IsTumbling() || Simulation.IsBeingReset)
            {
                return 0f;
            }

            return MathHelper.Lerp(IdleFlameShare, FullFlameShare, Simulation.Input.ThrustAmount);
        }

        private static Vector3 ToXna(System.Numerics.Vector3 Value)
        {
            return new Vector3(Value.X, Value.Y, Value.Z);
        }
    }
}
