using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The gestures a weapon is shot or thrown with, by the files they are in, and what flies from it.
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class TechniqueShot
    {
        private readonly TechniqueProjectile _Projectile;
        private string _UsualGestureName;
        private string _ProneGestureName;
        private string _ReloadGestureName;
        private string _ProneReloadGestureName;
        private bool _ThrowsWeapon;
        private bool _DrawsArrow;
        private bool _HangsFromHand;

        public TechniqueShot()
        {
            _Projectile = new TechniqueProjectile();
            _UsualGestureName = string.Empty;
            _ProneGestureName = string.Empty;
            _ReloadGestureName = string.Empty;
            _ProneReloadGestureName = string.Empty;
        }

        public TechniqueShot(BinaryReader BR)
        {
            _UsualGestureName = BR.ReadString();
            _ProneGestureName = BR.ReadString();
            _ReloadGestureName = BR.ReadString();
            _ProneReloadGestureName = BR.ReadString();
            _ThrowsWeapon = BR.ReadBoolean();
            _DrawsArrow = BR.ReadBoolean();
            _HangsFromHand = BR.ReadBoolean();
            _Projectile = new TechniqueProjectile(BR);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_UsualGestureName);
            BW.Write(_ProneGestureName);
            BW.Write(_ReloadGestureName);
            BW.Write(_ProneReloadGestureName);
            BW.Write(_ThrowsWeapon);
            BW.Write(_DrawsArrow);
            BW.Write(_HangsFromHand);
            _Projectile.Write(BW);
        }

        public bool HasGesture()
        {
            return _UsualGestureName.Length > 0;
        }

        public bool NeedsReload()
        {
            return _ReloadGestureName.Length > 0;
        }

        public string GetGestureName(bool IsOnGround)
        {
            if (IsOnGround && _ProneGestureName.Length > 0)
            {
                return _ProneGestureName;
            }

            return _UsualGestureName;
        }

        public string GetReloadGestureName(bool IsOnGround)
        {
            if (IsOnGround && _ProneReloadGestureName.Length > 0)
            {
                return _ProneReloadGestureName;
            }

            return _ReloadGestureName;
        }

        public override string ToString()
        {
            return _UsualGestureName;
        }

        #region Properties

        [Category("Shot"),
        DisplayName("Usual"),
        Description("The gesture that shoots or throws. Leave it empty for a weapon that is only used in reach: it is thrown as any other then."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string UsualGestureName
        {
            get
            {
                return _UsualGestureName;
            }
            set
            {
                _UsualGestureName = value;
            }
        }

        [Category("Shot"),
        DisplayName("From the ground"),
        Description("The gesture that shoots or throws from the ground."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string ProneGestureName
        {
            get
            {
                return _ProneGestureName;
            }
            set
            {
                _ProneGestureName = value;
            }
        }

        [Category("Shot"),
        DisplayName("Reload"),
        Description("The gesture that loads the weapon again. Leave it empty for a weapon that needs none."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string ReloadGestureName
        {
            get
            {
                return _ReloadGestureName;
            }
            set
            {
                _ReloadGestureName = value;
            }
        }

        [Category("Shot"),
        DisplayName("Reload from the ground"),
        Description("The gesture that loads the weapon again from the ground."),
        DefaultValue(""),
        TypeConverter(typeof(GestureNameConverter))]
        public string ProneReloadGestureName
        {
            get
            {
                return _ProneReloadGestureName;
            }
            set
            {
                _ProneReloadGestureName = value;
            }
        }

        [Category("Shot"),
        DisplayName("Throws the weapon"),
        Description("The weapon itself goes, with one hand."),
        DefaultValue(false)]
        public bool ThrowsWeapon
        {
            get
            {
                return _ThrowsWeapon;
            }
            set
            {
                _ThrowsWeapon = value;
            }
        }

        [Category("Shot"),
        DisplayName("Draws an arrow"),
        Description("The right hand takes an arrow, lays it on the string and pulls it, as with a bow."),
        DefaultValue(false)]
        public bool DrawsArrow
        {
            get
            {
                return _DrawsArrow;
            }
            set
            {
                _DrawsArrow = value;
            }
        }

        [Category("Shot"),
        DisplayName("Hangs from the hand"),
        Description("The weapon hangs from the hand by its cords and is whirled, as a sling or a bola."),
        DefaultValue(false)]
        public bool HangsFromHand
        {
            get
            {
                return _HangsFromHand;
            }
            set
            {
                _HangsFromHand = value;
            }
        }

        [Category("Shot"),
        Description("What flies to the target. A weapon that is thrown flies itself.")]
        public TechniqueProjectile Projectile
        {
            get
            {
                return _Projectile;
            }
        }

        #endregion
    }
}
