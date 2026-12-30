using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The animation of a gesture for one way to hold the hands, and its moments. They are all in seconds of the animation.
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class GestureMotion
    {
        // Where a spell leaves the body.
        public enum Origins { RightHand, LeftHand, BothHands, Head }

        private static readonly List<string> ListRightHand = new List<string> { "RightHand" };
        private static readonly List<string> ListLeftHand = new List<string> { "LeftHand" };
        private static readonly List<string> ListBothHands = new List<string> { "RightHand", "LeftHand" };
        private static readonly List<string> ListHead = new List<string> { "Head" };

        private string _ClipName;
        private float _StartSeconds;
        private float _ContactSeconds;
        private float _EndSeconds;
        private Origins _Origin;

        public GestureMotion()
        {
            _ClipName = string.Empty;
        }

        public GestureMotion(BinaryReader BR)
        {
            _ClipName = BR.ReadString();
            _StartSeconds = BR.ReadSingle();
            _ContactSeconds = BR.ReadSingle();
            _EndSeconds = BR.ReadSingle();
            _Origin = (Origins)BR.ReadByte();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_ClipName);
            BW.Write(_StartSeconds);
            BW.Write(_ContactSeconds);
            BW.Write(_EndSeconds);
            BW.Write((byte)_Origin);
        }

        public bool HasClip()
        {
            return _ClipName.Length > 0;
        }

        public float GetSecondsToContact()
        {
            return _ContactSeconds - _StartSeconds;
        }

        public List<string> GetOriginBoneNames()
        {
            switch (_Origin)
            {
                case Origins.LeftHand:
                    return ListLeftHand;

                case Origins.BothHands:
                    return ListBothHands;

                case Origins.Head:
                    return ListHead;

                default:
                    return ListRightHand;
            }
        }

        public override string ToString()
        {
            return _ClipName;
        }

        #region Properties

        [Category("Motion"),
        DisplayName("Animation"),
        Description("The animation the body plays, by the name of its file."),
        DefaultValue(""),
        RefreshProperties(RefreshProperties.All),
        TypeConverter(typeof(GestureClipConverter))]
        public string ClipName
        {
            get
            {
                return _ClipName;
            }
            set
            {
                _ClipName = value;
            }
        }

        [Category("Motion"),
        DisplayName("Start"),
        Description("Where the animation starts, in seconds."),
        DefaultValue(0f)]
        public float StartSeconds
        {
            get
            {
                return _StartSeconds;
            }
            set
            {
                _StartSeconds = value;
            }
        }

        [Category("Motion"),
        DisplayName("Contact"),
        Description("When the blow lands, the shot or the spell leaves the hands, or the maneuver reaches its target, in seconds of the animation."),
        DefaultValue(0f)]
        public float ContactSeconds
        {
            get
            {
                return _ContactSeconds;
            }
            set
            {
                _ContactSeconds = value;
            }
        }

        [Category("Motion"),
        DisplayName("End"),
        Description("When the body goes back to what it was doing, in seconds of the animation. 0 plays it to its end."),
        DefaultValue(0f)]
        public float EndSeconds
        {
            get
            {
                return _EndSeconds;
            }
            set
            {
                _EndSeconds = value;
            }
        }

        [Category("Motion"),
        Description("Where a spell leaves the body and its magic shows. A blow doesn't use it."),
        DefaultValue(Origins.RightHand)]
        public Origins Origin
        {
            get
            {
                return _Origin;
            }
            set
            {
                _Origin = value;
            }
        }

        #endregion
    }
}
