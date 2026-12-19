using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One rectangle of a map part where a treasure box or a monster can be put down (ITEM_FREE_RECT), as two corners in world units
    /// in the part's own orientation. The game keeps them at a tenth of world scale; the import multiplies them by 10.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonBoxRect
    {
        private float _X0;
        private float _Y0;
        private float _Z0;
        private float _X1;
        private float _Y1;
        private float _Z1;

        public DungeonBoxRect()
        {
            _X0 = 0f;
            _Y0 = 0f;
            _Z0 = 0f;
            _X1 = 0f;
            _Y1 = 0f;
            _Z1 = 0f;
        }

        public DungeonBoxRect(float X0, float Y0, float Z0, float X1, float Y1, float Z1)
        {
            _X0 = X0;
            _Y0 = Y0;
            _Z0 = Z0;
            _X1 = X1;
            _Y1 = Y1;
            _Z1 = Z1;
        }

        public DungeonBoxRect(BinaryReader BR)
        {
            _X0 = BR.ReadSingle();
            _Y0 = BR.ReadSingle();
            _Z0 = BR.ReadSingle();
            _X1 = BR.ReadSingle();
            _Y1 = BR.ReadSingle();
            _Z1 = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_X0);
            BW.Write(_Y0);
            BW.Write(_Z0);
            BW.Write(_X1);
            BW.Write(_Y1);
            BW.Write(_Z1);
        }

        public override string ToString()
        {
            return "(" + _X0 + ", " + _Y0 + ", " + _Z0 + ") to (" + _X1 + ", " + _Y1 + ", " + _Z1 + ")";
        }

        #region Properties

        [Category("Corners"),
        Description("X of the first corner, in the part's own orientation."),
        DefaultValue(0f)]
        public float X0
        {
            get
            {
                return _X0;
            }
            set
            {
                _X0 = value;
            }
        }

        [Category("Corners"),
        Description("Height of the rectangle: a box or a monster put down in it stands at this height."),
        DefaultValue(0f)]
        public float Y0
        {
            get
            {
                return _Y0;
            }
            set
            {
                _Y0 = value;
            }
        }

        [Category("Corners"),
        Description("Z of the first corner, in the part's own orientation."),
        DefaultValue(0f)]
        public float Z0
        {
            get
            {
                return _Z0;
            }
            set
            {
                _Z0 = value;
            }
        }

        [Category("Corners"),
        Description("X of the second corner, in the part's own orientation."),
        DefaultValue(0f)]
        public float X1
        {
            get
            {
                return _X1;
            }
            set
            {
                _X1 = value;
            }
        }

        [Category("Corners"),
        Description("Height of the second corner. The game only reads the first corner's height."),
        DefaultValue(0f)]
        public float Y1
        {
            get
            {
                return _Y1;
            }
            set
            {
                _Y1 = value;
            }
        }

        [Category("Corners"),
        Description("Z of the second corner, in the part's own orientation."),
        DefaultValue(0f)]
        public float Z1
        {
            get
            {
                return _Z1;
            }
            set
            {
                _Z1 = value;
            }
        }

        #endregion
    }
}
