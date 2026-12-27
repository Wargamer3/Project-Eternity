using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part of a Dark Cloud 2 character's chain of models (CActionChara::SetRef): a model hung from a frame of the parts before it, with its
    /// own motions if it has any (the ridepod's arm, body, the Max inside, its back pack and Max's cap, SetupRobo). A motion started on the
    /// chain plays on every part that has it; the action script names a part to start, read or time a motion of that part alone. A part
    /// may take one of its frames' place from another of its frames (the arm's "ude" from the "arm" frame of its body type).
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class PlayerCharacterPart
    {
        private string _Name;
        private string _ModelPath;
        private string _ParentFrame;
        private string _MovedFrame;
        private string _PlaceFrame;
        private List<MonsterMotion> _ListMotion;
        private List<string> _ListMotionName;
        private List<ActionSoundCue> _ListSoundCue;
        private int _Offset;
        private float _Height;
        private float _BodyWidth;
        private List<ActionEntryObject> _ListEntryObject;

        public PlayerCharacterPart()
        {
            _Name = string.Empty;
            _ModelPath = string.Empty;
            _ParentFrame = string.Empty;
            _MovedFrame = string.Empty;
            _PlaceFrame = string.Empty;
            _ListMotion = new List<MonsterMotion>();
            _ListMotionName = new List<string>();
            _ListSoundCue = new List<ActionSoundCue>();
            _Offset = 0;
            _Height = 0f;
            _BodyWidth = 0f;
            _ListEntryObject = new List<ActionEntryObject>();
        }

        public PlayerCharacterPart(BinaryReader BR)
        {
            _ListMotion = new List<MonsterMotion>();
            _ListMotionName = new List<string>();
            _ListSoundCue = new List<ActionSoundCue>();
            _ListEntryObject = new List<ActionEntryObject>();

            _Name = BR.ReadString();
            _ModelPath = BR.ReadString();
            _ParentFrame = BR.ReadString();
            _MovedFrame = BR.ReadString();
            _PlaceFrame = BR.ReadString();

            int ListMotionCount = BR.ReadInt32();
            for (int M = 0; M < ListMotionCount; ++M)
            {
                _ListMotion.Add(new MonsterMotion(BR));
            }

            int ListMotionNameCount = BR.ReadInt32();
            for (int M = 0; M < ListMotionNameCount; ++M)
            {
                _ListMotionName.Add(BR.ReadString());
            }

            int ListSoundCueCount = BR.ReadInt32();
            for (int S = 0; S < ListSoundCueCount; ++S)
            {
                _ListSoundCue.Add(new ActionSoundCue(BR));
            }

            _Offset = BR.ReadInt32();
            _Height = BR.ReadSingle();
            _BodyWidth = BR.ReadSingle();

            int ListEntryObjectCount = BR.ReadInt32();
            for (int E = 0; E < ListEntryObjectCount; ++E)
            {
                _ListEntryObject.Add(new ActionEntryObject(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_ModelPath);
            BW.Write(_ParentFrame);
            BW.Write(_MovedFrame);
            BW.Write(_PlaceFrame);

            BW.Write(_ListMotion.Count);
            foreach (MonsterMotion ActiveMotion in _ListMotion)
            {
                ActiveMotion.Save(BW);
            }

            BW.Write(_ListMotionName.Count);
            foreach (string ActiveMotionName in _ListMotionName)
            {
                BW.Write(ActiveMotionName);
            }

            BW.Write(_ListSoundCue.Count);
            foreach (ActionSoundCue ActiveCue in _ListSoundCue)
            {
                ActiveCue.Save(BW);
            }

            BW.Write(_Offset);
            BW.Write(_Height);
            BW.Write(_BodyWidth);

            BW.Write(_ListEntryObject.Count);
            foreach (ActionEntryObject ActiveEntryObject in _ListEntryObject)
            {
                ActiveEntryObject.Save(BW);
            }
        }

        public override string ToString()
        {
            return _Name + " on " + _ParentFrame;
        }

        #region Properties

        [Category("Part"),
        Description("The part's name in the chain, as action scripts name it (the ridepod's \"arm\", \"body\", \"mints\", \"bpack\" and \"cap\")."),
        DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [DisplayName("Model path"),
        Category("Part"),
        Description("The part's model, relative to the Models folder, without its extension."),
        DefaultValue("")]
        public string ModelPath
        {
            get
            {
                return _ModelPath;
            }
            set
            {
                _ModelPath = value;
            }
        }

        [DisplayName("Parent frame"),
        Category("Part"),
        Description("The frame the part hangs from, searched in the character's model, then in the parts before this one."),
        DefaultValue("")]
        public string ParentFrame
        {
            get
            {
                return _ParentFrame;
            }
            set
            {
                _ParentFrame = value;
            }
        }

        [DisplayName("Moved frame"),
        Category("Part"),
        Description("A frame of the part that takes the place of Place frame (SetupRobo: the arm's \"ude\" set to the matrix of the body's arm frame). Empty for none."),
        DefaultValue("")]
        public string MovedFrame
        {
            get
            {
                return _MovedFrame;
            }
            set
            {
                _MovedFrame = value;
            }
        }

        [DisplayName("Place frame"),
        Category("Part"),
        Description("The frame of the part whose matrix Moved frame takes. Empty for none."),
        DefaultValue("")]
        public string PlaceFrame
        {
            get
            {
                return _PlaceFrame;
            }
            set
            {
                _PlaceFrame = value;
            }
        }

        [DisplayName("Motions"),
        Category("Motions"),
        Description("Key frames of each motion of the part's model, in the order of its KEY lines. Empty for a part without motions.")]
        public List<MonsterMotion> ListMotion
        {
            get
            {
                return _ListMotion;
            }
            set
            {
                _ListMotion = value;
            }
        }

        [Editor("System.Windows.Forms.Design.StringCollectionEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing"),
        DesignerSerializationVisibility(DesignerSerializationVisibility.Content),
        DisplayName("Motion names"),
        Category("Motions"),
        Description("Name of each motion, in the order of Motions: a motion started on the chain plays on the part if it has one of that name.")]
        public List<string> ListMotionName
        {
            get
            {
                return _ListMotionName;
            }
            set
            {
                _ListMotionName = value;
            }
        }

        [DisplayName("Sound cues"),
        Category("Motions"),
        Description("The sounds the part's motions play at their key frames (SE lines of its pack's info.cfg).")]
        public List<ActionSoundCue> ListSoundCue
        {
            get
            {
                return _ListSoundCue;
            }
            set
            {
                _ListSoundCue = value;
            }
        }

        [Category("Choice"),
        Description("For a ridepod piece the player can fit (Parts choices of the ridepod): the RB_PARTS file number of the piece it is the model "
            + "of, the Max inside's body number. 0 for a part of the chain."),
        DefaultValue(0)]
        public int Offset
        {
            get
            {
                return _Offset;
            }
            set
            {
                _Offset = value;
            }
        }

        [Category("Choice"),
        Description("For ridepod legs: their BODY_SIZE height, the ridepod's when they are fitted. 0 for the others."),
        DefaultValue(0f)]
        public float Height
        {
            get
            {
                return _Height;
            }
            set
            {
                _Height = value;
            }
        }

        [DisplayName("Body width"),
        Category("Choice"),
        Description("For ridepod legs: their BODY_SIZE width, the ridepod's when they are fitted. 0 for the others."),
        DefaultValue(0f)]
        public float BodyWidth
        {
            get
            {
                return _BodyWidth;
            }
            set
            {
                _BodyWidth = value;
            }
        }

        [DisplayName("Entry objects"),
        Category("Choice"),
        Description("For ridepod legs: their OBJECT_NAME2 entry objects, the ridepod's when they are fitted. Empty for the others.")]
        public List<ActionEntryObject> ListEntryObject
        {
            get
            {
                return _ListEntryObject;
            }
            set
            {
                _ListEntryObject = value;
            }
        }

        #endregion
    }
}
