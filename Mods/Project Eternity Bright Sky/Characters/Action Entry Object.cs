using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A frame of a Dark Cloud 2 character's model named by an OBJECT_NAME2 line of its info.cfg (CHARA_ENTRY_OBJECT): the group it
    /// belongs to and its size. Group 0 is where lock-on aims, 2 the spheres attacks hit, 3 the frames a monster's damage entries span,
    /// 4 the spheres of the body.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class ActionEntryObject
    {
        public const int GroupTarget = 0;
        public const int GroupShadow = 1;
        public const int GroupHit = 2;
        public const int GroupDamage = 3;
        public const int GroupBody = 4;

        private int _Group;
        private string _FrameName;
        private float _Size;

        public ActionEntryObject()
        {
            _Group = GroupTarget;
            _FrameName = string.Empty;
            _Size = 0f;
        }

        public ActionEntryObject(int Group, string FrameName, float Size)
        {
            _Group = Group;
            _FrameName = FrameName;
            _Size = Size;
        }

        public ActionEntryObject(BinaryReader BR)
        {
            _Group = BR.ReadInt32();
            _FrameName = BR.ReadString();
            _Size = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Group);
            BW.Write(_FrameName);
            BW.Write(_Size);
        }

        public override string ToString()
        {
            return _Group + " " + _FrameName + " " + _Size;
        }

        #region Properties

        [Category("Entry object"),
        Description("Group of the frame: 0 lock-on target, 1 shadow, 2 hit spheres, 3 damage frames, 4 body spheres."),
        DefaultValue(GroupTarget)]
        public int Group
        {
            get
            {
                return _Group;
            }
            set
            {
                _Group = value;
            }
        }

        [Category("Entry object"),
        Description("Name of the frame of the model."),
        DefaultValue("")]
        public string FrameName
        {
            get
            {
                return _FrameName;
            }
            set
            {
                _FrameName = value;
            }
        }

        [Category("Entry object"),
        Description("Size of the frame: a hit sphere touches an attack closer than twice the sum of the attack's radius and this size; a "
            + "damage entry without a power of its own takes it as its radius."),
        DefaultValue(0f)]
        public float Size
        {
            get
            {
                return _Size;
            }
            set
            {
                _Size = value;
            }
        }

        #endregion
    }
}
