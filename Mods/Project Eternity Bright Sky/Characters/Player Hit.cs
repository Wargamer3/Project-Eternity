using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One hit of a character's swing (NowColData->Set in ToanKey_Play, UngagaKey_Play and GoroKey_Play): from StartKey to EndKey of its
    /// motion, a sphere at each hit frame of the weapon hurts the monsters it touches, once per swing, and knocks them back. Keys are the key
    /// frames of the character's motion, as its KEY lines number them. A combo hit has charge level 0; a charged hit lands only after a charge
    /// that reached its level. While its motion stands between TrailStartKey and TrailEndKey, the hit starts the weapon's trail over
    /// (CWeaponFx.Set) each tick. Between LungeStartKey and LungeEndKey it sets the character's forward push (move_power and its decay,
    /// which last past the hit until an attack ends); from ShakeStartKey, up to ShakeEndKey, it shakes the camera.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class PlayerHit
    {
        public const int NoTrail = -1;
        public const float NoLunge = -1f;
        public const int NoShake = 0;

        private int _Motion;
        private int _ChargeLevel;
        private float _StartKey;
        private float _EndKey;
        private float _Radius;
        private float _DamageMultiplier;
        private float _KnockbackSpeed;
        private float _KnockbackDecay;
        private float _TrailStartKey;
        private float _TrailEndKey;
        private int _TrailHoldTicks;
        private float _TrailFade;
        private float _TrailFadeOut;
        private float _LungeStartKey;
        private float _LungeEndKey;
        private float _LungePower;
        private float _LungeDecay;
        private float _ShakeStartKey;
        private float _ShakeEndKey;
        private float _ShakeAmount;
        private float _ShakeDecay;
        private int _ShakeTicks;
        private int _AttackNumber;
        private float _ReleaseWear;
        private List<string> _ListHitFrame;
        private List<PlayerSoundCue> _ListSound;

        public PlayerHit()
        {
            _Motion = 0;
            _ChargeLevel = 0;
            _StartKey = 0f;
            _EndKey = 0f;
            _Radius = 0f;
            _DamageMultiplier = 1f;
            _KnockbackSpeed = 0f;
            _KnockbackDecay = 0f;
            _TrailStartKey = 0f;
            _TrailEndKey = 0f;
            _TrailHoldTicks = NoTrail;
            _TrailFade = 0f;
            _TrailFadeOut = 0f;
            _LungeStartKey = 0f;
            _LungeEndKey = 0f;
            _LungePower = NoLunge;
            _LungeDecay = 0f;
            _ShakeStartKey = 0f;
            _ShakeEndKey = 0f;
            _ShakeAmount = 0f;
            _ShakeDecay = 0f;
            _ShakeTicks = NoShake;
            _AttackNumber = 0;
            _ReleaseWear = 0f;
            _ListHitFrame = new List<string>();
            _ListSound = new List<PlayerSoundCue>();
        }

        public PlayerHit(int Motion, int ChargeLevel, float StartKey, float EndKey, float Radius, float DamageMultiplier, float KnockbackSpeed, float KnockbackDecay,
            string HitFrame)
        {
            _Motion = Motion;
            _ChargeLevel = ChargeLevel;
            _StartKey = StartKey;
            _EndKey = EndKey;
            _Radius = Radius;
            _DamageMultiplier = DamageMultiplier;
            _KnockbackSpeed = KnockbackSpeed;
            _KnockbackDecay = KnockbackDecay;
            _TrailStartKey = 0f;
            _TrailEndKey = 0f;
            _TrailHoldTicks = NoTrail;
            _TrailFade = 0f;
            _TrailFadeOut = 0f;
            _LungeStartKey = 0f;
            _LungeEndKey = 0f;
            _LungePower = NoLunge;
            _LungeDecay = 0f;
            _ShakeStartKey = 0f;
            _ShakeEndKey = 0f;
            _ShakeAmount = 0f;
            _ShakeDecay = 0f;
            _ShakeTicks = NoShake;
            _AttackNumber = 0;
            _ReleaseWear = 0f;
            _ListHitFrame = new List<string>();
            _ListHitFrame.Add(HitFrame);
            _ListSound = new List<PlayerSoundCue>();
        }

        public PlayerHit(BinaryReader BR)
        {
            _Motion = BR.ReadInt32();
            _ChargeLevel = BR.ReadInt32();
            _StartKey = BR.ReadSingle();
            _EndKey = BR.ReadSingle();
            _Radius = BR.ReadSingle();
            _DamageMultiplier = BR.ReadSingle();
            _KnockbackSpeed = BR.ReadSingle();
            _KnockbackDecay = BR.ReadSingle();
            _TrailStartKey = BR.ReadSingle();
            _TrailEndKey = BR.ReadSingle();
            _TrailHoldTicks = BR.ReadInt32();
            _TrailFade = BR.ReadSingle();
            _TrailFadeOut = BR.ReadSingle();
            _LungeStartKey = BR.ReadSingle();
            _LungeEndKey = BR.ReadSingle();
            _LungePower = BR.ReadSingle();
            _LungeDecay = BR.ReadSingle();
            _ShakeStartKey = BR.ReadSingle();
            _ShakeEndKey = BR.ReadSingle();
            _ShakeAmount = BR.ReadSingle();
            _ShakeDecay = BR.ReadSingle();
            _ShakeTicks = BR.ReadInt32();
            _AttackNumber = BR.ReadInt32();
            _ReleaseWear = BR.ReadSingle();

            _ListHitFrame = new List<string>();
            int ListHitFrameCount = BR.ReadInt32();
            for (int H = 0; H < ListHitFrameCount; ++H)
            {
                _ListHitFrame.Add(BR.ReadString());
            }

            _ListSound = new List<PlayerSoundCue>();
            int ListSoundCount = BR.ReadInt32();
            for (int S = 0; S < ListSoundCount; ++S)
            {
                _ListSound.Add(new PlayerSoundCue(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Motion);
            BW.Write(_ChargeLevel);
            BW.Write(_StartKey);
            BW.Write(_EndKey);
            BW.Write(_Radius);
            BW.Write(_DamageMultiplier);
            BW.Write(_KnockbackSpeed);
            BW.Write(_KnockbackDecay);
            BW.Write(_TrailStartKey);
            BW.Write(_TrailEndKey);
            BW.Write(_TrailHoldTicks);
            BW.Write(_TrailFade);
            BW.Write(_TrailFadeOut);
            BW.Write(_LungeStartKey);
            BW.Write(_LungeEndKey);
            BW.Write(_LungePower);
            BW.Write(_LungeDecay);
            BW.Write(_ShakeStartKey);
            BW.Write(_ShakeEndKey);
            BW.Write(_ShakeAmount);
            BW.Write(_ShakeDecay);
            BW.Write(_ShakeTicks);
            BW.Write(_AttackNumber);
            BW.Write(_ReleaseWear);

            BW.Write(_ListHitFrame.Count);
            foreach (string HitFrame in _ListHitFrame)
            {
                BW.Write(HitFrame);
            }

            BW.Write(_ListSound.Count);
            foreach (PlayerSoundCue ActiveSound in _ListSound)
            {
                ActiveSound.Save(BW);
            }
        }

        public override string ToString()
        {
            return "Motion " + _Motion + ", keys " + _StartKey + " to " + _EndKey;
        }

        /// <summary>
        /// Whether the hit draws a trail with the weapon.
        /// </summary>
        public bool HasTrail()
        {
            return _TrailHoldTicks != NoTrail;
        }

        /// <summary>
        /// Whether the hit starts the trail over at this key frame of its motion.
        /// </summary>
        public bool StartsTrailAt(float KeyFrame)
        {
            return HasTrail() && KeyFrame >= _TrailStartKey && KeyFrame <= _TrailEndKey;
        }

        /// <summary>
        /// Whether the hit sets the character's forward push.
        /// </summary>
        public bool HasLunge()
        {
            return _LungePower != NoLunge;
        }

        /// <summary>
        /// Whether the hit sets the push at this key frame of its motion (LungeStartKey to LungeEndKey, both in).
        /// </summary>
        public bool SetsLungeAt(float KeyFrame)
        {
            return HasLunge() && KeyFrame >= _LungeStartKey && KeyFrame <= _LungeEndKey;
        }

        /// <summary>
        /// Whether the hit shakes the camera.
        /// </summary>
        public bool HasShake()
        {
            return _ShakeTicks != NoShake;
        }

        /// <summary>
        /// Whether the hit starts the camera's shake at this key frame of its motion (from ShakeStartKey, up to but not at ShakeEndKey).
        /// </summary>
        public bool ShakesAt(float KeyFrame)
        {
            return HasShake() && KeyFrame >= _ShakeStartKey && KeyFrame < _ShakeEndKey;
        }

        #region Properties

        [Category("Hit"),
        Description("Motion of the character's model the hit belongs to, by its KEY line."),
        DefaultValue(0)]
        public int Motion
        {
            get
            {
                return _Motion;
            }
            set
            {
                _Motion = value;
            }
        }

        [Category("Hit"),
        Description("0 for a hit of the combo; otherwise the charge level the button must be held to for this hit."),
        DefaultValue(0)]
        public int ChargeLevel
        {
            get
            {
                return _ChargeLevel;
            }
            set
            {
                _ChargeLevel = value;
            }
        }

        [Category("Hit"),
        Description("First key frame at which the hit hurts."),
        DefaultValue(0f)]
        public float StartKey
        {
            get
            {
                return _StartKey;
            }
            set
            {
                _StartKey = value;
            }
        }

        [Category("Hit"),
        Description("Last key frame at which the hit hurts."),
        DefaultValue(0f)]
        public float EndKey
        {
            get
            {
                return _EndKey;
            }
            set
            {
                _EndKey = value;
            }
        }

        [Category("Hit"),
        Description("Radius of the sphere at each hit frame."),
        DefaultValue(0f)]
        public float Radius
        {
            get
            {
                return _Radius;
            }
            set
            {
                _Radius = value;
            }
        }

        [Category("Hit"),
        Description("Multiplier of the weapon's damage."),
        DefaultValue(1f)]
        public float DamageMultiplier
        {
            get
            {
                return _DamageMultiplier;
            }
            set
            {
                _DamageMultiplier = value;
            }
        }

        [Category("Hit"),
        Description("Speed the monster is pushed away at."),
        DefaultValue(0f)]
        public float KnockbackSpeed
        {
            get
            {
                return _KnockbackSpeed;
            }
            set
            {
                _KnockbackSpeed = value;
            }
        }

        [Category("Hit"),
        Description("Speed the push loses each tick."),
        DefaultValue(0f)]
        public float KnockbackDecay
        {
            get
            {
                return _KnockbackDecay;
            }
            set
            {
                _KnockbackDecay = value;
            }
        }

        [Category("Trail"),
        Description("First key frame of the motion at which the hit starts the weapon trail over (CWeaponFx.Set)."),
        DefaultValue(0f)]
        public float TrailStartKey
        {
            get
            {
                return _TrailStartKey;
            }
            set
            {
                _TrailStartKey = value;
            }
        }

        [Category("Trail"),
        Description("Last key frame of the motion at which the hit starts the weapon trail over; every tick between restarts it."),
        DefaultValue(0f)]
        public float TrailEndKey
        {
            get
            {
                return _TrailEndKey;
            }
            set
            {
                _TrailEndKey = value;
            }
        }

        [Category("Trail"),
        Description("Ticks the trail is laid down at full strength once started (hold), -1 for a hit without a trail."),
        DefaultValue(NoTrail)]
        public int TrailHoldTicks
        {
            get
            {
                return _TrailHoldTicks;
            }
            set
            {
                _TrailHoldTicks = value;
            }
        }

        [Category("Trail"),
        Description("Strength each step of the trail loses every tick. Steps start at 255 (the first at 128); at 128 a step adds its colour once."),
        DefaultValue(0f)]
        public float TrailFade
        {
            get
            {
                return _TrailFade;
            }
            set
            {
                _TrailFade = value;
            }
        }

        [Category("Trail"),
        Description("Strength the trail stops laying down every tick once held."),
        DefaultValue(0f)]
        public float TrailFadeOut
        {
            get
            {
                return _TrailFadeOut;
            }
            set
            {
                _TrailFadeOut = value;
            }
        }

        [Category("Lunge"),
        Description("First key frame of the motion at which the hit sets the forward push (move_power)."),
        DefaultValue(0f)]
        public float LungeStartKey
        {
            get
            {
                return _LungeStartKey;
            }
            set
            {
                _LungeStartKey = value;
            }
        }

        [Category("Lunge"),
        Description("Last key frame of the motion at which the hit sets the forward push; every tick between sets it again."),
        DefaultValue(0f)]
        public float LungeEndKey
        {
            get
            {
                return _LungeEndKey;
            }
            set
            {
                _LungeEndKey = value;
            }
        }

        [Category("Lunge"),
        Description("Distance the push moves the character forward each tick, 0 to stop a push, -1 for a hit that leaves the push as it is. It lasts until an attack ends, a charge starts or the push has worn off."),
        DefaultValue(NoLunge)]
        public float LungePower
        {
            get
            {
                return _LungePower;
            }
            set
            {
                _LungePower = value;
            }
        }

        [Category("Lunge"),
        Description("Distance the push loses every tick (0: it keeps its power until stopped)."),
        DefaultValue(0f)]
        public float LungeDecay
        {
            get
            {
                return _LungeDecay;
            }
            set
            {
                _LungeDecay = value;
            }
        }

        [Category("Camera Shake"),
        Description("First key frame of the motion at which the hit shakes the camera."),
        DefaultValue(0f)]
        public float ShakeStartKey
        {
            get
            {
                return _ShakeStartKey;
            }
            set
            {
                _ShakeStartKey = value;
            }
        }

        [Category("Camera Shake"),
        Description("Key frame of the motion at which the hit no longer starts the shake."),
        DefaultValue(0f)]
        public float ShakeEndKey
        {
            get
            {
                return _ShakeEndKey;
            }
            set
            {
                _ShakeEndKey = value;
            }
        }

        [Category("Camera Shake"),
        Description("Most the point the camera looks at moves up or down, at random each tick, at the shake's start."),
        DefaultValue(0f)]
        public float ShakeAmount
        {
            get
            {
                return _ShakeAmount;
            }
            set
            {
                _ShakeAmount = value;
            }
        }

        [Category("Camera Shake"),
        Description("Amount the shake loses every tick."),
        DefaultValue(0f)]
        public float ShakeDecay
        {
            get
            {
                return _ShakeDecay;
            }
            set
            {
                _ShakeDecay = value;
            }
        }

        [Category("Camera Shake"),
        Description("Ticks the camera shakes, 0 for a hit that does not shake it."),
        DefaultValue(NoShake)]
        public int ShakeTicks
        {
            get
            {
                return _ShakeTicks;
            }
            set
            {
                _ShakeTicks = value;
            }
        }

        [Editor("System.Windows.Forms.Design.StringCollectionEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing"),
        DesignerSerializationVisibility(DesignerSerializationVisibility.Content),
        DisplayName("Hit Frames"),
        Category("Hit"),
        Description("Frames of the weapon model the hit spheres sit on, such as dcol0 and dcol1.")]
        public List<string> ListHitFrame
        {
            get
            {
                return _ListHitFrame;
            }
            set
            {
                _ListHitFrame = value;
            }
        }

        [DisplayName("Sounds"),
        Category("Sound"),
        Description("Sounds the motion plays at their key frames, in the order of their keys.")]
        public List<PlayerSoundCue> ListSound
        {
            get
            {
                return _ListSound;
            }
            set
            {
                _ListSound = value;
            }
        }

        [Category("Hit"),
        Description("Attack number of the hit id the scripts read (character number x 10 + attack number): Goro's smash is 1."),
        DefaultValue(0)]
        public int AttackNumber
        {
            get
            {
                return _AttackNumber;
            }
            set
            {
                _AttackNumber = value;
            }
        }

        [Category("Hit"),
        Description("For a charge hit, wear of the weapon when the charge lets loose at its level (Toan's jump 2, spin 3, Goro's smash 2)."),
        DefaultValue(0f)]
        public float ReleaseWear
        {
            get
            {
                return _ReleaseWear;
            }
            set
            {
                _ReleaseWear = value;
            }
        }

        #endregion
    }
}
