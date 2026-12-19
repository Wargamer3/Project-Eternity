using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One record of a TEX_ANIME group (CTexAnimeData): a rectangle of a source picture of the monster's pack copied onto a picture its
    /// model wears (TEX_ANIME_DATA, TEX_ANIME_DATA2), or scrolled through it with wrapping (TEX_SCROLL_DATA). The rectangles are counted from
    /// the bottom of each picture, as info.cfg writes them (EnterTexAnime turns them over).
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class MonsterTextureFrame
    {
        public enum FrameKinds : byte { Copy, Scroll }

        /// <summary>
        /// The duration that holds the record for as long as its group is on (the last argument of a TEX_ line set).
        /// </summary>
        public const int HoldDuration = -1;

        public const int NoLinkedGroup = -1;

        private FrameKinds _Kind;
        private string _SourceName;
        private int _SourceX;
        private int _SourceY;
        private int _Width;
        private int _Height;
        private string _DestinationName;
        private int _DestinationX;
        private int _DestinationY;
        private int _Duration;
        private int _LinkedGroup;
        private float _ScrollStepX;
        private float _ScrollStepY;

        public MonsterTextureFrame()
        {
            _Kind = FrameKinds.Copy;
            _SourceName = string.Empty;
            _DestinationName = string.Empty;
            _Duration = 0;
            _LinkedGroup = NoLinkedGroup;
        }

        public MonsterTextureFrame(BinaryReader BR)
        {
            _Kind = (FrameKinds)BR.ReadByte();
            _SourceName = BR.ReadString();
            _SourceX = BR.ReadInt32();
            _SourceY = BR.ReadInt32();
            _Width = BR.ReadInt32();
            _Height = BR.ReadInt32();
            _DestinationName = BR.ReadString();
            _DestinationX = BR.ReadInt32();
            _DestinationY = BR.ReadInt32();
            _Duration = BR.ReadInt32();
            _LinkedGroup = BR.ReadInt32();
            _ScrollStepX = BR.ReadSingle();
            _ScrollStepY = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Kind);
            BW.Write(_SourceName);
            BW.Write(_SourceX);
            BW.Write(_SourceY);
            BW.Write(_Width);
            BW.Write(_Height);
            BW.Write(_DestinationName);
            BW.Write(_DestinationX);
            BW.Write(_DestinationY);
            BW.Write(_Duration);
            BW.Write(_LinkedGroup);
            BW.Write(_ScrollStepX);
            BW.Write(_ScrollStepY);
        }

        public override string ToString()
        {
            return _Kind + " " + _SourceName + " to " + _DestinationName;
        }

        #region Properties

        [Category("Frame"),
        Description("Copy (TEX_ANIME_DATA, TEX_ANIME_DATA2) puts the rectangle on the destination; Scroll (TEX_SCROLL_DATA) runs it through "
            + "the destination by the scroll steps each tick, wrapping.")]
        public FrameKinds Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
            }
        }

        [DisplayName("Source picture"),
        Category("Frame"),
        Description("Picture of the pack the rectangle is taken from, such as c17a02_an.")]
        public string SourceName
        {
            get
            {
                return _SourceName;
            }
            set
            {
                _SourceName = value;
            }
        }

        [DisplayName("Source X"),
        Category("Frame"),
        Description("Left of the rectangle in the source picture.")]
        public int SourceX
        {
            get
            {
                return _SourceX;
            }
            set
            {
                _SourceX = value;
            }
        }

        [DisplayName("Source Y"),
        Category("Frame"),
        Description("Bottom of the rectangle in the source picture, counted up from its last row.")]
        public int SourceY
        {
            get
            {
                return _SourceY;
            }
            set
            {
                _SourceY = value;
            }
        }

        [Category("Frame"),
        Description("Width of the rectangle in pixels.")]
        public int Width
        {
            get
            {
                return _Width;
            }
            set
            {
                _Width = value;
            }
        }

        [Category("Frame"),
        Description("Height of the rectangle in pixels.")]
        public int Height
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

        [DisplayName("Destination picture"),
        Category("Frame"),
        Description("Picture the model wears that the rectangle lands on, such as c17a02.")]
        public string DestinationName
        {
            get
            {
                return _DestinationName;
            }
            set
            {
                _DestinationName = value;
            }
        }

        [DisplayName("Destination X"),
        Category("Frame"),
        Description("Left of the rectangle in the destination picture.")]
        public int DestinationX
        {
            get
            {
                return _DestinationX;
            }
            set
            {
                _DestinationX = value;
            }
        }

        [DisplayName("Destination Y"),
        Category("Frame"),
        Description("Bottom of the rectangle in the destination picture, counted up from its last row.")]
        public int DestinationY
        {
            get
            {
                return _DestinationY;
            }
            set
            {
                _DestinationY = value;
            }
        }

        [Category("Frame"),
        Description("Ticks past the first the record stays before the next of its group; 0 also applies the next record in the same tick, "
            + "-1 holds this record while its group is on."),
        DefaultValue(0)]
        public int Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        [DisplayName("Linked group"),
        Category("Frame"),
        Description("TEX_ANIME_DATA2: the group this record turns on while it is the current one of an enabled group. -1 for none."),
        DefaultValue(NoLinkedGroup)]
        public int LinkedGroup
        {
            get
            {
                return _LinkedGroup;
            }
            set
            {
                _LinkedGroup = value;
            }
        }

        [DisplayName("Scroll step X"),
        Category("Frame"),
        Description("Pixels the scroll moves right each tick it is applied."),
        DefaultValue(0f)]
        public float ScrollStepX
        {
            get
            {
                return _ScrollStepX;
            }
            set
            {
                _ScrollStepX = value;
            }
        }

        [DisplayName("Scroll step Y"),
        Category("Frame"),
        Description("Pixels the scroll moves each tick it is applied, counted as the game counts rows (down the stored picture)."),
        DefaultValue(0f)]
        public float ScrollStepY
        {
            get
            {
                return _ScrollStepY;
            }
            set
            {
                _ScrollStepY = value;
            }
        }

        #endregion
    }
}
