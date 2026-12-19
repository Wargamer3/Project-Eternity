using System.IO;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One type of ship, as the original's ship classes: the constants of its simulation, the bot tuning that goes with it, where its weapons leave it,
    /// the layout of its model, its effects, and the parts it offers. Its style parts give its look, one per category, and its wings, engines, hulls and brakes
    /// scale the simulation as the original's part profiles. A craft (RacingCraft) is one ship of a type: the parts it picks and its paint.
    /// </summary>
    public class RacingVehicle
    {
        public const string VehiclesFolder = "Content/Racing/Vehicles/";
        public const string VehicleExtension = ".perv";

        /// <summary>
        /// The name of the one wing, engine, hull and brake a new vehicle offers.
        /// </summary>
        private const string StockPartName = "Stock";

        private PhysicsConstants _Physics;
        private CentripetalConstants _Centripetal;
        private AntiGravityConstants _AntiGravity;
        private ThrustConstants _Thrust;
        private AirDragConstants _AirDrag;
        private GroundCompensationTorqueConstants _GroundCompensationTorque;
        private HorizontalCompensationTorqueConstants _HorizontalCompensationTorque;
        private AngularDampTorqueConstants _AngularDampTorque;
        private UserTorqueConstants _UserTorque;
        private VerticalVelocityDampConstants _VerticalVelocityDamp;
        private UprightForceConstants _UprightForce;
        private LateralForceConstants _LateralForce;
        private BarrelRollConstants _BarrelRoll;
        private BarrelRollForceConstants _BarrelRollForce;
        private CrashConstants _Crash;
        private AIShipConstants _AIShip;
        private CableMountConstants _CableMount;
        private AttachedProjectileConstants _AttachedProjectile;
        private MagnetLauncherConstants _MagnetLauncher;
        private ForceShieldConstants _ForceShield;
        private DamageConstants _Damage;
        private WaterConstants _Water;
        private WreckConstants _Wreck;
        private ShipModelLayout _Model;
        private List<ShipStylePart> _ListStylePart;
        private List<WingPerformance> _ListWing;
        private List<EnginePerformance> _ListEngine;
        private List<HullPerformance> _ListHull;
        private List<BrakePerformance> _ListBrake;
        private ShipEffectSettings _Effects;
        private ShipSoundSettings _Sounds;
        private ShipImpactSettings _Impacts;

        public RacingVehicle()
        {
            _Physics = new PhysicsConstants();
            _Centripetal = new CentripetalConstants();
            _AntiGravity = new AntiGravityConstants();
            _Thrust = new ThrustConstants();
            _AirDrag = new AirDragConstants();
            _GroundCompensationTorque = new GroundCompensationTorqueConstants();
            _HorizontalCompensationTorque = new HorizontalCompensationTorqueConstants();
            _AngularDampTorque = new AngularDampTorqueConstants();
            _UserTorque = new UserTorqueConstants();
            _VerticalVelocityDamp = new VerticalVelocityDampConstants();
            _UprightForce = new UprightForceConstants();
            _LateralForce = new LateralForceConstants();
            _BarrelRoll = new BarrelRollConstants();
            _BarrelRollForce = new BarrelRollForceConstants();
            _Crash = new CrashConstants();
            _AIShip = new AIShipConstants();
            _CableMount = new CableMountConstants();
            _AttachedProjectile = new AttachedProjectileConstants();
            _MagnetLauncher = new MagnetLauncherConstants();
            _ForceShield = new ForceShieldConstants();
            _Damage = new DamageConstants();
            _Water = new WaterConstants();
            _Wreck = new WreckConstants();
            _Model = new ShipModelLayout();
            _ListStylePart = new List<ShipStylePart>();
            _ListWing = new List<WingPerformance>();
            _ListEngine = new List<EnginePerformance>();
            _ListHull = new List<HullPerformance>();
            _ListBrake = new List<BrakePerformance>();
            _Effects = new ShipEffectSettings();
            _Sounds = new ShipSoundSettings();
            _Impacts = new ShipImpactSettings();

            WingPerformance StockWing = new WingPerformance();
            StockWing.Name = StockPartName;
            _ListWing.Add(StockWing);
            EnginePerformance StockEngine = new EnginePerformance();
            StockEngine.Name = StockPartName;
            _ListEngine.Add(StockEngine);
            HullPerformance StockHull = new HullPerformance();
            StockHull.Name = StockPartName;
            _ListHull.Add(StockHull);
            BrakePerformance StockBrake = new BrakePerformance();
            StockBrake.Name = StockPartName;
            _ListBrake.Add(StockBrake);
        }

        /// <summary>
        /// VehiclePath is relative to Content/Racing/Vehicles, without the extension.
        /// </summary>
        public RacingVehicle(string VehiclePath)
        {
            FileStream FS = new FileStream(VehiclesFolder + VehiclePath + VehicleExtension, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            _Physics = new PhysicsConstants(BR);
            _Centripetal = new CentripetalConstants(BR);
            _AntiGravity = new AntiGravityConstants(BR);
            _Thrust = new ThrustConstants(BR);
            _AirDrag = new AirDragConstants(BR);
            _GroundCompensationTorque = new GroundCompensationTorqueConstants(BR);
            _HorizontalCompensationTorque = new HorizontalCompensationTorqueConstants(BR);
            _AngularDampTorque = new AngularDampTorqueConstants(BR);
            _UserTorque = new UserTorqueConstants(BR);
            _VerticalVelocityDamp = new VerticalVelocityDampConstants(BR);
            _UprightForce = new UprightForceConstants(BR);
            _LateralForce = new LateralForceConstants(BR);
            _BarrelRoll = new BarrelRollConstants(BR);
            _BarrelRollForce = new BarrelRollForceConstants(BR);
            _Crash = new CrashConstants(BR);
            _AIShip = new AIShipConstants(BR);
            _CableMount = new CableMountConstants(BR);
            _AttachedProjectile = new AttachedProjectileConstants(BR);
            _MagnetLauncher = new MagnetLauncherConstants(BR);
            _ForceShield = new ForceShieldConstants(BR);
            _Damage = new DamageConstants(BR);
            _Water = new WaterConstants(BR);
            _Wreck = new WreckConstants(BR);
            _Model = new ShipModelLayout(BR);

            int StylePartCount = BR.ReadInt32();
            _ListStylePart = new List<ShipStylePart>(StylePartCount);
            for (int S = 0; S < StylePartCount; ++S)
            {
                _ListStylePart.Add(new ShipStylePart(BR));
            }

            int WingCount = BR.ReadInt32();
            _ListWing = new List<WingPerformance>(WingCount);
            for (int W = 0; W < WingCount; ++W)
            {
                _ListWing.Add(new WingPerformance(BR));
            }

            int EngineCount = BR.ReadInt32();
            _ListEngine = new List<EnginePerformance>(EngineCount);
            for (int E = 0; E < EngineCount; ++E)
            {
                _ListEngine.Add(new EnginePerformance(BR));
            }

            int HullCount = BR.ReadInt32();
            _ListHull = new List<HullPerformance>(HullCount);
            for (int H = 0; H < HullCount; ++H)
            {
                _ListHull.Add(new HullPerformance(BR));
            }

            int BrakeCount = BR.ReadInt32();
            _ListBrake = new List<BrakePerformance>(BrakeCount);
            for (int B = 0; B < BrakeCount; ++B)
            {
                _ListBrake.Add(new BrakePerformance(BR));
            }

            _Effects = new ShipEffectSettings(BR);
            _Sounds = new ShipSoundSettings(BR);
            _Impacts = new ShipImpactSettings(BR);

            BR.Close();
            FS.Close();
        }

        public void Save(BinaryWriter BW)
        {
            _Physics.Save(BW);
            _Centripetal.Save(BW);
            _AntiGravity.Save(BW);
            _Thrust.Save(BW);
            _AirDrag.Save(BW);
            _GroundCompensationTorque.Save(BW);
            _HorizontalCompensationTorque.Save(BW);
            _AngularDampTorque.Save(BW);
            _UserTorque.Save(BW);
            _VerticalVelocityDamp.Save(BW);
            _UprightForce.Save(BW);
            _LateralForce.Save(BW);
            _BarrelRoll.Save(BW);
            _BarrelRollForce.Save(BW);
            _Crash.Save(BW);
            _AIShip.Save(BW);
            _CableMount.Save(BW);
            _AttachedProjectile.Save(BW);
            _MagnetLauncher.Save(BW);
            _ForceShield.Save(BW);
            _Damage.Save(BW);
            _Water.Save(BW);
            _Wreck.Save(BW);
            _Model.Save(BW);

            BW.Write(_ListStylePart.Count);
            foreach (ShipStylePart SavedStylePart in _ListStylePart)
            {
                SavedStylePart.Save(BW);
            }

            BW.Write(_ListWing.Count);
            foreach (WingPerformance SavedWing in _ListWing)
            {
                SavedWing.Save(BW);
            }

            BW.Write(_ListEngine.Count);
            foreach (EnginePerformance SavedEngine in _ListEngine)
            {
                SavedEngine.Save(BW);
            }

            BW.Write(_ListHull.Count);
            foreach (HullPerformance SavedHull in _ListHull)
            {
                SavedHull.Save(BW);
            }

            BW.Write(_ListBrake.Count);
            foreach (BrakePerformance SavedBrake in _ListBrake)
            {
                SavedBrake.Save(BW);
            }

            _Effects.Save(BW);
            _Sounds.Save(BW);
            _Impacts.Save(BW);
        }

        /// <summary>
        /// The style part of that name, or null when the vehicle offers none.
        /// </summary>
        public ShipStylePart GetStylePart(string Name)
        {
            foreach (ShipStylePart OfferedStylePart in _ListStylePart)
            {
                if (OfferedStylePart.Name == Name)
                {
                    return OfferedStylePart;
                }
            }

            return null;
        }

        /// <summary>
        /// The categories of the style parts, in the order the vehicle first offers them.
        /// </summary>
        public List<string> GetListStyleCategory()
        {
            List<string> ListStyleCategory = new List<string>();
            foreach (ShipStylePart OfferedStylePart in _ListStylePart)
            {
                string Category = OfferedStylePart.GetCategory();
                if (!ListStyleCategory.Contains(Category))
                {
                    ListStyleCategory.Add(Category);
                }
            }

            return ListStyleCategory;
        }

        public List<ShipStylePart> GetListStylePart(string Category)
        {
            List<ShipStylePart> ListCategoryStylePart = new List<ShipStylePart>();
            foreach (ShipStylePart OfferedStylePart in _ListStylePart)
            {
                if (OfferedStylePart.GetCategory() == Category)
                {
                    ListCategoryStylePart.Add(OfferedStylePart);
                }
            }

            return ListCategoryStylePart;
        }

        /// <summary>
        /// The wings of that name, or null when the vehicle offers none.
        /// </summary>
        public WingPerformance GetWing(string Name)
        {
            foreach (WingPerformance OfferedWing in _ListWing)
            {
                if (OfferedWing.Name == Name)
                {
                    return OfferedWing;
                }
            }

            return null;
        }

        /// <summary>
        /// The engine of that name, or null when the vehicle offers none.
        /// </summary>
        public EnginePerformance GetEngine(string Name)
        {
            foreach (EnginePerformance OfferedEngine in _ListEngine)
            {
                if (OfferedEngine.Name == Name)
                {
                    return OfferedEngine;
                }
            }

            return null;
        }

        /// <summary>
        /// The hull of that name, or null when the vehicle offers none.
        /// </summary>
        public HullPerformance GetHull(string Name)
        {
            foreach (HullPerformance OfferedHull in _ListHull)
            {
                if (OfferedHull.Name == Name)
                {
                    return OfferedHull;
                }
            }

            return null;
        }

        /// <summary>
        /// The brakes of that name, or null when the vehicle offers none.
        /// </summary>
        public BrakePerformance GetBrake(string Name)
        {
            foreach (BrakePerformance OfferedBrake in _ListBrake)
            {
                if (OfferedBrake.Name == Name)
                {
                    return OfferedBrake;
                }
            }

            return null;
        }

        #region Properties

        [Category("Simulation"),
        Description("Mass, inertia and rotation limit of the ship body.")]
        public PhysicsConstants Physics
        {
            get
            {
                return _Physics;
            }
            set
            {
                _Physics = value;
            }
        }

        [Category("Simulation"),
        Description("How fast the velocity turns toward the nose, and the roll it causes.")]
        public CentripetalConstants Centripetal
        {
            get
            {
                return _Centripetal;
            }
            set
            {
                _Centripetal = value;
            }
        }

        [Category("Simulation"),
        Description("Hover push and pull by height above the ground.")]
        public AntiGravityConstants AntiGravity
        {
            get
            {
                return _AntiGravity;
            }
            set
            {
                _AntiGravity = value;
            }
        }

        [Category("Simulation"),
        Description("Engine, brake and brake boost.")]
        public ThrustConstants Thrust
        {
            get
            {
                return _Thrust;
            }
            set
            {
                _Thrust = value;
            }
        }

        [Category("Simulation"),
        Description("Drag along each axis of the ship.")]
        public AirDragConstants AirDrag
        {
            get
            {
                return _AirDrag;
            }
            set
            {
                _AirDrag = value;
            }
        }

        [Category("Simulation"),
        Description("Torques that align the ship with the ground.")]
        public GroundCompensationTorqueConstants GroundCompensationTorque
        {
            get
            {
                return _GroundCompensationTorque;
            }
            set
            {
                _GroundCompensationTorque = value;
            }
        }

        [Category("Simulation"),
        Description("Torque that levels the ship far from the ground.")]
        public HorizontalCompensationTorqueConstants HorizontalCompensationTorque
        {
            get
            {
                return _HorizontalCompensationTorque;
            }
            set
            {
                _HorizontalCompensationTorque = value;
            }
        }

        [Category("Simulation"),
        Description("Torques against the rotation speed.")]
        public AngularDampTorqueConstants AngularDampTorque
        {
            get
            {
                return _AngularDampTorque;
            }
            set
            {
                _AngularDampTorque = value;
            }
        }

        [Category("Simulation"),
        Description("Torques from the steering.")]
        public UserTorqueConstants UserTorque
        {
            get
            {
                return _UserTorque;
            }
            set
            {
                _UserTorque = value;
            }
        }

        [Category("Simulation"),
        Description("Damping of the vertical velocity near the ground.")]
        public VerticalVelocityDampConstants VerticalVelocityDamp
        {
            get
            {
                return _VerticalVelocityDamp;
            }
            set
            {
                _VerticalVelocityDamp = value;
            }
        }

        [Category("Simulation"),
        Description("Upward push from steering while upside down.")]
        public UprightForceConstants UprightForce
        {
            get
            {
                return _UprightForce;
            }
            set
            {
                _UprightForce = value;
            }
        }

        [Category("Simulation"),
        Description("Sideways push of the roll input.")]
        public LateralForceConstants LateralForce
        {
            get
            {
                return _LateralForce;
            }
            set
            {
                _LateralForce = value;
            }
        }

        [Category("Simulation"),
        Description("Spin of a player's barrel roll, started by two quick full rolls to the same side.")]
        public BarrelRollConstants BarrelRoll
        {
            get
            {
                return _BarrelRoll;
            }
            set
            {
                _BarrelRoll = value;
            }
        }

        [Category("Simulation"),
        Description("Sideways push of a barrel roll.")]
        public BarrelRollForceConstants BarrelRollForce
        {
            get
            {
                return _BarrelRollForce;
            }
            set
            {
                _BarrelRollForce = value;
            }
        }

        [Category("Simulation"),
        Description("Engine stall after an overcharged brake boost.")]
        public CrashConstants Crash
        {
            get
            {
                return _Crash;
            }
            set
            {
                _Crash = value;
            }
        }

        [Category("AI"),
        Description("Desired speeds and controller gains of the bots that drive this ship.")]
        public AIShipConstants AIShip
        {
            get
            {
                return _AIShip;
            }
            set
            {
                _AIShip = value;
            }
        }

        [Category("Weapons"),
        Description("Where a cable leaves this ship.")]
        public CableMountConstants CableMount
        {
            get
            {
                return _CableMount;
            }
            set
            {
                _CableMount = value;
            }
        }

        [Category("Weapons"),
        Description("How projectiles attached to this ship push and turn it, and how its brake boost shakes them off.")]
        public AttachedProjectileConstants AttachedProjectile
        {
            get
            {
                return _AttachedProjectile;
            }
            set
            {
                _AttachedProjectile = value;
            }
        }

        [Category("Weapons"),
        Description("How many magnets each shot of this ship launches, and how they spread.")]
        public MagnetLauncherConstants MagnetLauncher
        {
            get
            {
                return _MagnetLauncher;
            }
            set
            {
                _MagnetLauncher = value;
            }
        }

        [Category("Weapons"),
        Description("Size of the force shield a barrier raises around this ship.")]
        public ForceShieldConstants ForceShield
        {
            get
            {
                return _ForceShield;
            }
            set
            {
                _ForceShield = value;
            }
        }

        [Category("Simulation"),
        Description("Damage the ship takes from impacts and weapons before it explodes.")]
        public DamageConstants Damage
        {
            get
            {
                return _Damage;
            }
            set
            {
                _Damage = value;
            }
        }

        [Category("Simulation"),
        Description("Lift and leveling of the ship in water volumes.")]
        public WaterConstants Water
        {
            get
            {
                return _Water;
            }
            set
            {
                _Water = value;
            }
        }

        [Category("Simulation"),
        Description("Size of the wreck the ship leaves when it splodes.")]
        public WreckConstants Wreck
        {
            get
            {
                return _Wreck;
            }
            set
            {
                _Wreck = value;
            }
        }

        [Category("Model"),
        Description("The shapes the ship's model is built from, as shares of the hull box, and the size of its engine flames.")]
        public ShipModelLayout Model
        {
            get
            {
                return _Model;
            }
            set
            {
                _Model = value;
            }
        }

        [Category("Parts"),
        Description("The parts offered for the ship's look, such as its bodies, fronts and tails. A craft picks one of each category. Each name is unique.")]
        public List<ShipStylePart> ListStylePart
        {
            get
            {
                return _ListStylePart;
            }
            set
            {
                _ListStylePart = value;
            }
        }

        [Category("Parts"),
        Description("The wings offered: the model drawn for each and its thrust, maneuverability and air resistance scales. A craft picks one by name.")]
        public List<WingPerformance> ListWing
        {
            get
            {
                return _ListWing;
            }
            set
            {
                _ListWing = value;
            }
        }

        [Category("Parts"),
        Description("The engines offered: thrust and hover scales and the color of the flames. A craft picks one by name.")]
        public List<EnginePerformance> ListEngine
        {
            get
            {
                return _ListEngine;
            }
            set
            {
                _ListEngine = value;
            }
        }

        [Category("Parts"),
        Description("The hulls offered: strength and mass scales, which set the damage the ship takes before it explodes. A craft picks one by name.")]
        public List<HullPerformance> ListHull
        {
            get
            {
                return _ListHull;
            }
            set
            {
                _ListHull = value;
            }
        }

        [Category("Parts"),
        Description("The brakes offered: braking force scale and upgrade level. A craft picks one by name.")]
        public List<BrakePerformance> ListBrake
        {
            get
            {
                return _ListBrake;
            }
            set
            {
                _ListBrake = value;
            }
        }

        [Category("Effects"),
        Description("Particle systems the ship plays on its thrusters.")]
        public ShipEffectSettings Effects
        {
            get
            {
                return _Effects;
            }
            set
            {
                _Effects = value;
            }
        }

        [Category("Sounds"),
        Description("Sounds the ship plays: its engine loops, brake boost, moves and damage.")]
        public ShipSoundSettings Sounds
        {
            get
            {
                return _Sounds;
            }
            set
            {
                _Sounds = value;
            }
        }

        [Category("Impacts"),
        Description("What the ship's physical material gives its hits: its impact type, what another ship hitting it plays and spawns, and the sparks it spawns on terrain.")]
        public ShipImpactSettings Impacts
        {
            get
            {
                return _Impacts;
            }
            set
            {
                _Impacts = value;
            }
        }

        #endregion
    }
}
