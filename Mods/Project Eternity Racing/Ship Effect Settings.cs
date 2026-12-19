using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The particle systems a ship plays on its thrusters, as the original's vehicle keeps them, named as the race's effects file names them.
    /// Each thruster has one particle component at its socket, which plays one system at a time at that system's scale: a flare as the thrust jumps up,
    /// a charge as the brake boost starts charging, a burst as the charge is let go and an overheat once the charge passes OverHeatChargeShare.
    /// Letting the charge go overheated, or without the thrust, stops the component and kills its particles. The flame color of the engine goes
    /// to the effects' glow parameter.
    /// It also keeps the glows the paint shows as the ship picks up a weapon, is EMPed, fires a barrier or takes part in a vampire race,
    /// and the systems of its damage, as the original's vehicle attaches them to itself: the smoke from medium damage, the electricity from high damage,
    /// the electricity of the magnets stuck to it, the flash of an EMP or of a blast that hits it, and the broken body, explosion and smoke of its wreck.
    /// It also keeps the wake it trails on the water, the bubbles it trails under it and the parameters it gives the splashes and ripples of the water volumes,
    /// and the trails its wings leave at speed, with the parameters that fade them in and color them.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class ShipEffectSettings
    {
        private string _ThrustBoostEffect = "";
        private float _ThrustBoostScale = 0.06f;
        private string _ChargeBoostEffect = "";
        private float _ChargeBoostScale = 1.2f;
        private string _BrakeBoostEffect = "";
        private float _BrakeBoostScale = 0.4f;
        private string _OverHeatBoostEffect = "";
        private float _OverHeatBoostScale = 1f;
        private float _OverHeatChargeShare = 0.6f;
        private string _GlowColorParameter = "";
        private ShipEffectLayerSettings _WeaponPickupLayer;
        private ShipEffectLayerSettings _EMPedLayer;
        private ShipEffectLayerSettings _BarrierLayer;
        private ShipEffectLayerSettings _VampireHitLayer;
        private ShipEffectLayerSettings _VampirePreyLayer;
        private string _DamageSmokeEffect = "";
        private string _DamageSmokeSocket = "";
        private string _ExtremeDamageEffect = "";
        private string _EMPDamageEffect = "";
        private string _MagnetDamageEffect = "";
        private string _MagnetCountParameter = "";
        private string _MagnetColorParameter = "";
        private float _MagnetColorRed = 5f;
        private float _MagnetColorGreen = 5f;
        private float _MagnetColorBlue = 10f;
        private string _WeaponHitEffect = "";
        private float _WeaponHitScale = 2f;
        private string _ExplosionEffect = "";
        private string _WreckSmokeSpawnParameter = "";
        private float _WreckSmokeSpawn = 50f;
        private string _WreckSmokeColorParameter = "";
        private float _WreckSmokeColor = 0.02f;
        private string _WreckMesh = "";
        private string _WaterWakeEffect = "";
        private string _WaterSplashVelocityParameter = "";
        private string _WaterRippleSizeParameter = "";
        private string _WaterBubbleEffect = "";
        private string _WingTrailEffect = "";
        private string _LeftWingSocket = "";
        private string _RightWingSocket = "";
        private string _WingTrailAlphaParameter = "";
        private string _WingTrailColorParameter = "";

        public ShipEffectSettings()
        {
            _WeaponPickupLayer = new ShipEffectLayerSettings();
            _EMPedLayer = new ShipEffectLayerSettings();
            _BarrierLayer = new ShipEffectLayerSettings();
            _VampireHitLayer = new ShipEffectLayerSettings();
            _VampirePreyLayer = new ShipEffectLayerSettings();
        }

        public ShipEffectSettings(BinaryReader BR)
        {
            _ThrustBoostEffect = BR.ReadString();
            _ThrustBoostScale = BR.ReadSingle();
            _ChargeBoostEffect = BR.ReadString();
            _ChargeBoostScale = BR.ReadSingle();
            _BrakeBoostEffect = BR.ReadString();
            _BrakeBoostScale = BR.ReadSingle();
            _OverHeatBoostEffect = BR.ReadString();
            _OverHeatBoostScale = BR.ReadSingle();
            _OverHeatChargeShare = BR.ReadSingle();
            _GlowColorParameter = BR.ReadString();
            _WeaponPickupLayer = new ShipEffectLayerSettings(BR);
            _EMPedLayer = new ShipEffectLayerSettings(BR);
            _BarrierLayer = new ShipEffectLayerSettings(BR);
            _VampireHitLayer = new ShipEffectLayerSettings(BR);
            _VampirePreyLayer = new ShipEffectLayerSettings(BR);
            _DamageSmokeEffect = BR.ReadString();
            _DamageSmokeSocket = BR.ReadString();
            _ExtremeDamageEffect = BR.ReadString();
            _EMPDamageEffect = BR.ReadString();
            _MagnetDamageEffect = BR.ReadString();
            _MagnetCountParameter = BR.ReadString();
            _MagnetColorParameter = BR.ReadString();
            _MagnetColorRed = BR.ReadSingle();
            _MagnetColorGreen = BR.ReadSingle();
            _MagnetColorBlue = BR.ReadSingle();
            _WeaponHitEffect = BR.ReadString();
            _WeaponHitScale = BR.ReadSingle();
            _ExplosionEffect = BR.ReadString();
            _WreckSmokeSpawnParameter = BR.ReadString();
            _WreckSmokeSpawn = BR.ReadSingle();
            _WreckSmokeColorParameter = BR.ReadString();
            _WreckSmokeColor = BR.ReadSingle();
            _WreckMesh = BR.ReadString();
            _WaterWakeEffect = BR.ReadString();
            _WaterSplashVelocityParameter = BR.ReadString();
            _WaterRippleSizeParameter = BR.ReadString();
            _WaterBubbleEffect = BR.ReadString();
            _WingTrailEffect = BR.ReadString();
            _LeftWingSocket = BR.ReadString();
            _RightWingSocket = BR.ReadString();
            _WingTrailAlphaParameter = BR.ReadString();
            _WingTrailColorParameter = BR.ReadString();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_ThrustBoostEffect);
            BW.Write(_ThrustBoostScale);
            BW.Write(_ChargeBoostEffect);
            BW.Write(_ChargeBoostScale);
            BW.Write(_BrakeBoostEffect);
            BW.Write(_BrakeBoostScale);
            BW.Write(_OverHeatBoostEffect);
            BW.Write(_OverHeatBoostScale);
            BW.Write(_OverHeatChargeShare);
            BW.Write(_GlowColorParameter);
            _WeaponPickupLayer.Save(BW);
            _EMPedLayer.Save(BW);
            _BarrierLayer.Save(BW);
            _VampireHitLayer.Save(BW);
            _VampirePreyLayer.Save(BW);
            BW.Write(_DamageSmokeEffect);
            BW.Write(_DamageSmokeSocket);
            BW.Write(_ExtremeDamageEffect);
            BW.Write(_EMPDamageEffect);
            BW.Write(_MagnetDamageEffect);
            BW.Write(_MagnetCountParameter);
            BW.Write(_MagnetColorParameter);
            BW.Write(_MagnetColorRed);
            BW.Write(_MagnetColorGreen);
            BW.Write(_MagnetColorBlue);
            BW.Write(_WeaponHitEffect);
            BW.Write(_WeaponHitScale);
            BW.Write(_ExplosionEffect);
            BW.Write(_WreckSmokeSpawnParameter);
            BW.Write(_WreckSmokeSpawn);
            BW.Write(_WreckSmokeColorParameter);
            BW.Write(_WreckSmokeColor);
            BW.Write(_WreckMesh);
            BW.Write(_WaterWakeEffect);
            BW.Write(_WaterSplashVelocityParameter);
            BW.Write(_WaterRippleSizeParameter);
            BW.Write(_WaterBubbleEffect);
            BW.Write(_WingTrailEffect);
            BW.Write(_LeftWingSocket);
            BW.Write(_RightWingSocket);
            BW.Write(_WingTrailAlphaParameter);
            BW.Write(_WingTrailColorParameter);
        }

        public Vector3 GetMagnetColor()
        {
            return new Vector3(_MagnetColorRed, _MagnetColorGreen, _MagnetColorBlue);
        }

        public ShipEffectLayerSettings GetLayer(ShipEffectLayer.Layers Layer)
        {
            switch (Layer)
            {
                case ShipEffectLayer.Layers.WeaponPickup:
                    return _WeaponPickupLayer;

                case ShipEffectLayer.Layers.EMPed:
                    return _EMPedLayer;

                case ShipEffectLayer.Layers.Barrier:
                    return _BarrierLayer;

                case ShipEffectLayer.Layers.VampireHit:
                    return _VampireHitLayer;

                default:
                    return _VampirePreyLayer;
            }
        }

        #region Properties

        [Category("Effects"),
        Description("Particle system the thrusters play as the thrust jumps up, from the effects file. Empty plays none."),
        DefaultValue("")]
        public string ThrustBoostEffect
        {
            get
            {
                return _ThrustBoostEffect;
            }
            set
            {
                _ThrustBoostEffect = value;
            }
        }

        [Category("Effects"),
        Description("Scale of the thruster's particle component while it plays the thrust effect. The original's ship sets 0.06."),
        DefaultValue(0.06f)]
        public float ThrustBoostScale
        {
            get
            {
                return _ThrustBoostScale;
            }
            set
            {
                _ThrustBoostScale = value;
            }
        }

        [Category("Effects"),
        Description("Particle system the thrusters play as the brake boost starts charging, from the effects file. Empty plays none."),
        DefaultValue("")]
        public string ChargeBoostEffect
        {
            get
            {
                return _ChargeBoostEffect;
            }
            set
            {
                _ChargeBoostEffect = value;
            }
        }

        [Category("Effects"),
        Description("Scale of the thruster's particle component while it plays the charge effect. The original's ship sets 1.2."),
        DefaultValue(1.2f)]
        public float ChargeBoostScale
        {
            get
            {
                return _ChargeBoostScale;
            }
            set
            {
                _ChargeBoostScale = value;
            }
        }

        [Category("Effects"),
        Description("Particle system the thrusters play as a charge is let go with the thrust held, from the effects file. Empty plays none."),
        DefaultValue("")]
        public string BrakeBoostEffect
        {
            get
            {
                return _BrakeBoostEffect;
            }
            set
            {
                _BrakeBoostEffect = value;
            }
        }

        [Category("Effects"),
        Description("Scale of the thruster's particle component while it plays the boost effect. The original's ship sets 0.4."),
        DefaultValue(0.4f)]
        public float BrakeBoostScale
        {
            get
            {
                return _BrakeBoostScale;
            }
            set
            {
                _BrakeBoostScale = value;
            }
        }

        [Category("Effects"),
        Description("Particle system the thrusters play as the charge passes OverHeatChargeShare of the most the engine holds, from the effects file. Empty plays none."),
        DefaultValue("")]
        public string OverHeatBoostEffect
        {
            get
            {
                return _OverHeatBoostEffect;
            }
            set
            {
                _OverHeatBoostEffect = value;
            }
        }

        [Category("Effects"),
        Description("Scale of the thruster's particle component while it plays the overheat effect. The original's ship sets 1."),
        DefaultValue(1f)]
        public float OverHeatBoostScale
        {
            get
            {
                return _OverHeatBoostScale;
            }
            set
            {
                _OverHeatBoostScale = value;
            }
        }

        [Category("Effects"),
        Description("Share of the most charge the engine holds past which the thrusters show the overheat, the original's m_fBrakeBoostOverheatPercent."),
        DefaultValue(0.6f)]
        public float OverHeatChargeShare
        {
            get
            {
                return _OverHeatChargeShare;
            }
            set
            {
                _OverHeatChargeShare = value;
            }
        }

        [Category("Effects"),
        Description("Particle parameter of the thruster effects that takes the engine's flame color. Empty sets none."),
        DefaultValue("")]
        public string GlowColorParameter
        {
            get
            {
                return _GlowColorParameter;
            }
            set
            {
                _GlowColorParameter = value;
            }
        }

        [Category("Effect Layers"),
        Description("Glow the paint shows on picking up a weapon from a depot, unless its barrier is up; the original's EFIES_WEAP_PICKUP.")]
        public ShipEffectLayerSettings WeaponPickupLayer
        {
            get
            {
                return _WeaponPickupLayer;
            }
            set
            {
                _WeaponPickupLayer = value;
            }
        }

        [Category("Effect Layers"),
        Description("Glow the paint shows on being shut down by an EMP; the original's EFIES_EMPED.")]
        public ShipEffectLayerSettings EMPedLayer
        {
            get
            {
                return _EMPedLayer;
            }
            set
            {
                _EMPedLayer = value;
            }
        }

        [Category("Effect Layers"),
        Description("Glow the paint shows on firing its barrier; the original's EFIES_BARRIER.")]
        public ShipEffectLayerSettings BarrierLayer
        {
            get
            {
                return _BarrierLayer;
            }
            set
            {
                _BarrierLayer = value;
            }
        }

        [Category("Effect Layers"),
        Description("Glow the paint shows on being turned into a vampire; the original's EFIES_VAMPIRE_HIT. The prey's glow also takes its fades.")]
        public ShipEffectLayerSettings VampireHitLayer
        {
            get
            {
                return _VampireHitLayer;
            }
            set
            {
                _VampireHitLayer = value;
            }
        }

        [Category("Effect Layers"),
        Description("Glow the paint shows on being a vampire's prey in a vampire race, sustained; the original's EFIES_VAMPIRE_PREY.")]
        public ShipEffectLayerSettings VampirePreyLayer
        {
            get
            {
                return _VampirePreyLayer;
            }
            set
            {
                _VampirePreyLayer = value;
            }
        }

        [Category("Damage Effects"),
        Description("Particle system the ship starts as it turns medium damaged, the original's m_DamageSmokeEffect, from the effects file. Its scale follows the damage share while the ship stays medium damaged, at twice the share as it starts; a repair or the ship's explosion stops it. Empty plays none."),
        DefaultValue("")]
        public string DamageSmokeEffect
        {
            get
            {
                return _DamageSmokeEffect;
            }
            set
            {
                _DamageSmokeEffect = value;
            }
        }

        [Category("Damage Effects"),
        Description("Socket of the ship's model parts the damage smoke is attached to, the original's m_sDamageSmokeSocket. Parts without it put the smoke at the ship's origin."),
        DefaultValue("")]
        public string DamageSmokeSocket
        {
            get
            {
                return _DamageSmokeSocket;
            }
            set
            {
                _DamageSmokeSocket = value;
            }
        }

        [Category("Damage Effects"),
        Description("Particle system the ship starts at its origin as it turns high damaged, the original's m_ExtremeDamageEffect, from the effects file. A repair or the ship's explosion stops it. Empty plays none."),
        DefaultValue("")]
        public string ExtremeDamageEffect
        {
            get
            {
                return _ExtremeDamageEffect;
            }
            set
            {
                _ExtremeDamageEffect = value;
            }
        }

        [Category("Damage Effects"),
        Description("Particle system played once at the ship's origin as an EMP hits it, the original's m_EMPDamageEffect, from the effects file. Empty plays none."),
        DefaultValue("")]
        public string EMPDamageEffect
        {
            get
            {
                return _EMPDamageEffect;
            }
            set
            {
                _EMPDamageEffect = value;
            }
        }

        [Category("Damage Effects"),
        Description("Particle system played at the ship's origin while magnets are stuck to it, the original's m_MagnetDamageEffect, from the effects file. Empty plays none."),
        DefaultValue("")]
        public string MagnetDamageEffect
        {
            get
            {
                return _MagnetDamageEffect;
            }
            set
            {
                _MagnetDamageEffect = value;
            }
        }

        [Category("Damage Effects"),
        Description("Particle parameter of the magnet effect that takes the number of magnets stuck to the ship, at most nine. Empty sets none."),
        DefaultValue("")]
        public string MagnetCountParameter
        {
            get
            {
                return _MagnetCountParameter;
            }
            set
            {
                _MagnetCountParameter = value;
            }
        }

        [Category("Damage Effects"),
        Description("Particle parameter of the magnet effect that takes the magnet color. Empty sets none."),
        DefaultValue("")]
        public string MagnetColorParameter
        {
            get
            {
                return _MagnetColorParameter;
            }
            set
            {
                _MagnetColorParameter = value;
            }
        }

        [Category("Damage Effects"),
        Description("Red of the magnet effect's color, which the original sets to (5, 5, 10)."),
        DefaultValue(5f)]
        public float MagnetColorRed
        {
            get
            {
                return _MagnetColorRed;
            }
            set
            {
                _MagnetColorRed = value;
            }
        }

        [Category("Damage Effects"),
        Description("Green of the magnet effect's color."),
        DefaultValue(5f)]
        public float MagnetColorGreen
        {
            get
            {
                return _MagnetColorGreen;
            }
            set
            {
                _MagnetColorGreen = value;
            }
        }

        [Category("Damage Effects"),
        Description("Blue of the magnet effect's color."),
        DefaultValue(10f)]
        public float MagnetColorBlue
        {
            get
            {
                return _MagnetColorBlue;
            }
            set
            {
                _MagnetColorBlue = value;
            }
        }

        [Category("Damage Effects"),
        Description("Particle system played once at the ship's origin as a cannon ball, air blast or mine blast first pushes it, the original's m_AirBlastDamageEffect, from the effects file. Empty plays none."),
        DefaultValue("")]
        public string WeaponHitEffect
        {
            get
            {
                return _WeaponHitEffect;
            }
            set
            {
                _WeaponHitEffect = value;
            }
        }

        [Category("Damage Effects"),
        Description("Scale of the weapon hit's system. The original sets 2."),
        DefaultValue(2f)]
        public float WeaponHitScale
        {
            get
            {
                return _WeaponHitScale;
            }
            set
            {
                _WeaponHitScale = value;
            }
        }

        [Category("Damage Effects"),
        Description("Particle system played once on the ship's wreck as it explodes, the original's m_ExplodeEffect, from the effects file. Empty plays none."),
        DefaultValue("")]
        public string ExplosionEffect
        {
            get
            {
                return _ExplosionEffect;
            }
            set
            {
                _ExplosionEffect = value;
            }
        }

        [Category("Damage Effects"),
        Description("Particle parameter of the wreck's damage smoke that takes WreckSmokeSpawn. Empty sets none."),
        DefaultValue("")]
        public string WreckSmokeSpawnParameter
        {
            get
            {
                return _WreckSmokeSpawnParameter;
            }
            set
            {
                _WreckSmokeSpawnParameter = value;
            }
        }

        [Category("Damage Effects"),
        Description("Value of the wreck smoke's spawn parameter. The original sets 50."),
        DefaultValue(50f)]
        public float WreckSmokeSpawn
        {
            get
            {
                return _WreckSmokeSpawn;
            }
            set
            {
                _WreckSmokeSpawn = value;
            }
        }

        [Category("Damage Effects"),
        Description("Particle parameter of the wreck's damage smoke that takes WreckSmokeColor. Empty sets none."),
        DefaultValue("")]
        public string WreckSmokeColorParameter
        {
            get
            {
                return _WreckSmokeColorParameter;
            }
            set
            {
                _WreckSmokeColorParameter = value;
            }
        }

        [Category("Damage Effects"),
        Description("Value of the wreck smoke's color parameter. The original sets 0.02."),
        DefaultValue(0.02f)]
        public float WreckSmokeColor
        {
            get
            {
                return _WreckSmokeColor;
            }
            set
            {
                _WreckSmokeColor = value;
            }
        }

        [Category("Damage Effects"),
        Description("Mesh of the effects file the ship's wreck shows, the original's m_BrokenBodyMesh, placed at the ship's origin as it exploded. Empty shows none."),
        DefaultValue("")]
        public string WreckMesh
        {
            get
            {
                return _WreckMesh;
            }
            set
            {
                _WreckMesh = value;
            }
        }

        [Category("Water Effects"),
        Description("System of the effects file the ship trails on the water while it skims it at 3000 units a second or faster, the original's WindEffects[3]. Empty shows none."),
        DefaultValue("")]
        public string WaterWakeEffect
        {
            get
            {
                return _WaterWakeEffect;
            }
            set
            {
                _WaterWakeEffect = value;
            }
        }

        [Category("Water Effects"),
        Description("Vector parameter of the splashes a water volume plays as the ship drops into it and leaves it, set to the ship's direction scaled by its speed."),
        DefaultValue("")]
        public string WaterSplashVelocityParameter
        {
            get
            {
                return _WaterSplashVelocityParameter;
            }
            set
            {
                _WaterSplashVelocityParameter = value;
            }
        }

        [Category("Water Effects"),
        Description("Vector parameter of the ripple a water volume plays as the ship's center enters it, set to the ship's collision extent scaled down."),
        DefaultValue("")]
        public string WaterRippleSizeParameter
        {
            get
            {
                return _WaterRippleSizeParameter;
            }
            set
            {
                _WaterRippleSizeParameter = value;
            }
        }

        [Category("Water Effects"),
        Description("System of the effects file the ship trails under the water while its whole collision box is in it, the original's WaterBubbleEffect. Empty shows none."),
        DefaultValue("")]
        public string WaterBubbleEffect
        {
            get
            {
                return _WaterBubbleEffect;
            }
            set
            {
                _WaterBubbleEffect = value;
            }
        }

        [Category("Wing Trail Effects"),
        Description("System of the effects file each wing trails from its socket at speed out of the water, the original's m_WingTrailEffect. Empty shows none."),
        DefaultValue("")]
        public string WingTrailEffect
        {
            get
            {
                return _WingTrailEffect;
            }
            set
            {
                _WingTrailEffect = value;
            }
        }

        [Category("Wing Trail Effects"),
        Description("Socket of the model parts the left wing trail starts from, the original's m_sLeftWingSocket; without it, the trail starts at the ship's origin."),
        DefaultValue("")]
        public string LeftWingSocket
        {
            get
            {
                return _LeftWingSocket;
            }
            set
            {
                _LeftWingSocket = value;
            }
        }

        [Category("Wing Trail Effects"),
        Description("Socket of the model parts the right wing trail starts from, the original's m_sRightWingSocket; without it, the trail starts at the ship's origin."),
        DefaultValue("")]
        public string RightWingSocket
        {
            get
            {
                return _RightWingSocket;
            }
            set
            {
                _RightWingSocket = value;
            }
        }

        [Category("Wing Trail Effects"),
        Description("Float parameter of the wing trails that fades them in with the speed, the original's m_sWindTrailAlpha."),
        DefaultValue("")]
        public string WingTrailAlphaParameter
        {
            get
            {
                return _WingTrailAlphaParameter;
            }
            set
            {
                _WingTrailAlphaParameter = value;
            }
        }

        [Category("Wing Trail Effects"),
        Description("Material vector parameter of the wing trails that turns their color past the ship's top speed, the original's m_sWindTrailColor."),
        DefaultValue("")]
        public string WingTrailColorParameter
        {
            get
            {
                return _WingTrailColorParameter;
            }
            set
            {
                _WingTrailColorParameter = value;
            }
        }

        #endregion
    }
}
