using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One glow a ship's paint shows over itself, as the original's vehicle keeps one per paint effect state (m_EffectColour, m_EffectMapArray1, m_fEffectFadeInLength...).
    /// The glow fades in with the seconds since it was shown, capped at full, for the fade in time, holds for the active time, then fades out with the seconds left.
    /// A sustained glow skips the fades and stays until another replaces it. A glow replaces the one shown only when its priority is not below that one's.
    /// The two maps, PNG files of the Effect Layers folder beside the ship types, scroll over the paint as the original's MasterPaint_Mat pans them,
    /// and their sum, times the color and the fade, is added to the paint.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class ShipEffectLayerSettings
    {
        public enum LayerPriorities { None, Low, Medium, High }

        private float _FadeInTime;
        private float _FadeOutTime;
        private float _ActiveTime;
        private float _ColorRed;
        private float _ColorGreen;
        private float _ColorBlue;
        private string _Map1 = "";
        private string _Map2 = "";
        private LayerPriorities _Priority;

        public ShipEffectLayerSettings()
        {
        }

        public ShipEffectLayerSettings(BinaryReader BR)
        {
            _FadeInTime = BR.ReadSingle();
            _FadeOutTime = BR.ReadSingle();
            _ActiveTime = BR.ReadSingle();
            _ColorRed = BR.ReadSingle();
            _ColorGreen = BR.ReadSingle();
            _ColorBlue = BR.ReadSingle();
            _Map1 = BR.ReadString();
            _Map2 = BR.ReadString();
            _Priority = (LayerPriorities)BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_FadeInTime);
            BW.Write(_FadeOutTime);
            BW.Write(_ActiveTime);
            BW.Write(_ColorRed);
            BW.Write(_ColorGreen);
            BW.Write(_ColorBlue);
            BW.Write(_Map1);
            BW.Write(_Map2);
            BW.Write((int)_Priority);
        }

        public Vector3 GetColor()
        {
            return new Vector3(_ColorRed, _ColorGreen, _ColorBlue);
        }

        #region Properties

        [Category("Effect Layer"),
        Description("Seconds the glow fades in after it is shown. The fade is the seconds since it was shown, capped at 1, as in the original."),
        DefaultValue(0f)]
        public float FadeInTime
        {
            get
            {
                return _FadeInTime;
            }
            set
            {
                _FadeInTime = value;
            }
        }

        [Category("Effect Layer"),
        Description("Seconds the glow fades out after it held. The fade is the seconds left, capped at 1, as in the original."),
        DefaultValue(0f)]
        public float FadeOutTime
        {
            get
            {
                return _FadeOutTime;
            }
            set
            {
                _FadeOutTime = value;
            }
        }

        [Category("Effect Layer"),
        Description("Seconds the glow holds at full between its fades."),
        DefaultValue(0f)]
        public float ActiveTime
        {
            get
            {
                return _ActiveTime;
            }
            set
            {
                _ActiveTime = value;
            }
        }

        [Category("Effect Layer"),
        Description("Red of the glow's color, which can go past 1 to brighten it, as the original's EffectColour."),
        DefaultValue(0f)]
        public float ColorRed
        {
            get
            {
                return _ColorRed;
            }
            set
            {
                _ColorRed = value;
            }
        }

        [Category("Effect Layer"),
        Description("Green of the glow's color, which can go past 1 to brighten it, as the original's EffectColour."),
        DefaultValue(0f)]
        public float ColorGreen
        {
            get
            {
                return _ColorGreen;
            }
            set
            {
                _ColorGreen = value;
            }
        }

        [Category("Effect Layer"),
        Description("Blue of the glow's color, which can go past 1 to brighten it, as the original's EffectColour."),
        DefaultValue(0f)]
        public float ColorBlue
        {
            get
            {
                return _ColorBlue;
            }
            set
            {
                _ColorBlue = value;
            }
        }

        [Category("Effect Layer"),
        Description("First map of the glow, a PNG of the Effect Layers folder beside the ship types, without its extension. Empty shows nothing of it."),
        DefaultValue("")]
        public string Map1
        {
            get
            {
                return _Map1;
            }
            set
            {
                _Map1 = value;
            }
        }

        [Category("Effect Layer"),
        Description("Second map of the glow, a PNG of the Effect Layers folder beside the ship types, without its extension. Empty shows nothing of it."),
        DefaultValue("")]
        public string Map2
        {
            get
            {
                return _Map2;
            }
            set
            {
                _Map2 = value;
            }
        }

        [Category("Effect Layer"),
        Description("The shown glow is replaced only by a glow of this priority or higher."),
        DefaultValue(LayerPriorities.None)]
        public LayerPriorities Priority
        {
            get
            {
                return _Priority;
            }
            set
            {
                _Priority = value;
            }
        }

        #endregion
    }
}
