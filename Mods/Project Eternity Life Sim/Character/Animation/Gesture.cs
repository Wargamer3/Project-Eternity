using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a body does to strike, shoot, cast a spell or make a maneuver. It has a motion for empty hands, one for a weapon in one hand and one for a weapon in both.
    public sealed class Gesture
    {
        public const string ContentFolder = "Content/Life Sim/Gestures/";
        public const string FileExtension = ".peg";

        private static readonly Dictionary<string, Gesture> DicGestureByName = new Dictionary<string, Gesture>(StringComparer.OrdinalIgnoreCase);

        public readonly string Name;
        private readonly GestureMotion _Unarmed;
        private readonly GestureMotion _OneHanded;
        private readonly GestureMotion _TwoHanded;
        private string _Description;
        private string _UsualGestureName;
        private float _HoldSeconds;
        private bool _CatchesFromBehind;

        public Gesture(string Name)
        {
            this.Name = Name;
            _Unarmed = new GestureMotion();
            _OneHanded = new GestureMotion();
            _TwoHanded = new GestureMotion();
            _Description = string.Empty;
            _UsualGestureName = string.Empty;
        }

        public Gesture(string Name, BinaryReader BR)
        {
            this.Name = Name;
            _Description = BR.ReadString();
            _UsualGestureName = BR.ReadString();
            _HoldSeconds = BR.ReadSingle();
            _CatchesFromBehind = BR.ReadBoolean();
            _Unarmed = new GestureMotion(BR);
            _OneHanded = new GestureMotion(BR);
            _TwoHanded = new GestureMotion(BR);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Description);
            BW.Write(_UsualGestureName);
            BW.Write(_HoldSeconds);
            BW.Write(_CatchesFromBehind);
            _Unarmed.Write(BW);
            _OneHanded.Write(BW);
            _TwoHanded.Write(BW);
        }

        public static Gesture Load(string Name)
        {
            using FileStream FS = new FileStream(ContentFolder + Name + FileExtension, FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            return new Gesture(Name, BR);
        }

        // Reads every gesture while the game loads, for none to be read in the middle of a fight.
        public static void LoadAll()
        {
            foreach (string GestureName in GestureNameConverter.GetNames())
            {
                Get(GestureName);
            }
        }

        public static Gesture Get(string Name)
        {
            Gesture NamedGesture;
            if (!DicGestureByName.TryGetValue(Name, out NamedGesture))
            {
                NamedGesture = Load(Name);
                DicGestureByName.Add(Name, NamedGesture);
            }

            return NamedGesture;
        }

        // HandsName: Unarmed, One Handed or Two Handed. A gesture without a motion for those hands makes the one it has, first the one of empty hands.
        public GestureMotion GetMotion(string HandsName)
        {
            GestureMotion HandsMotion = _Unarmed;
            if (HandsName == "One Handed")
            {
                HandsMotion = _OneHanded;
            }
            else if (HandsName == "Two Handed")
            {
                HandsMotion = _TwoHanded;
            }

            if (HandsMotion.HasClip())
            {
                return HandsMotion;
            }

            if (_Unarmed.HasClip())
            {
                return _Unarmed;
            }

            if (_OneHanded.HasClip())
            {
                return _OneHanded;
            }

            return _TwoHanded;
        }

        #region Properties

        [Category("Gesture"),
        Description("What the gesture is for. The game doesn't show it."),
        DefaultValue("")]
        public string Description
        {
            get
            {
                return _Description;
            }
            set
            {
                _Description = value;
            }
        }

        [Category("Gesture"),
        DisplayName("Without the animation"),
        Description("The gesture made by a body that doesn't have the animation of this one, as the body of a creature. Leave it empty for such a body to keep still."),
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

        [Category("Gesture"),
        DisplayName("Hold"),
        Description("When the hand has its grip on the target, in seconds of the animation: the hold goes on from there. 0 for a gesture that keeps no hold."),
        DefaultValue(0f)]
        public float HoldSeconds
        {
            get
            {
                return _HoldSeconds;
            }
            set
            {
                _HoldSeconds = value;
            }
        }

        [Category("Gesture"),
        DisplayName("Catches from behind"),
        Description("The target is held from behind, and its body shows it."),
        DefaultValue(false)]
        public bool CatchesFromBehind
        {
            get
            {
                return _CatchesFromBehind;
            }
            set
            {
                _CatchesFromBehind = value;
            }
        }

        [Category("Motions"),
        DisplayName("Empty hands"),
        Description("What the body does with nothing in its hands. The other two do this as well when they have no animation.")]
        public GestureMotion Unarmed
        {
            get
            {
                return _Unarmed;
            }
        }

        [Category("Motions"),
        DisplayName("One hand"),
        Description("What the body does with a weapon in one hand.")]
        public GestureMotion OneHanded
        {
            get
            {
                return _OneHanded;
            }
        }

        [Category("Motions"),
        DisplayName("Two hands"),
        Description("What the body does with a weapon in both hands.")]
        public GestureMotion TwoHanded
        {
            get
            {
                return _TwoHanded;
            }
        }

        #endregion
    }
}
