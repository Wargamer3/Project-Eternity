using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A TEX_ANIME group of a monster's info.cfg: its number, whether it starts on (TEX_ANIME n,1), and the records it steps through
    /// (CTextureAnime). A script turns a group on or off with _SET_TEX_ANIME_SW.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class MonsterTextureGroup
    {
        /// <summary>
        /// CTextureAnime holds 24 groups; a number past them is ignored.
        /// </summary>
        public const int GroupCount = 24;

        private int _Number;
        private bool _IsEnabled;
        private List<MonsterTextureFrame> _ListFrame;

        public MonsterTextureGroup()
        {
            _Number = 0;
            _IsEnabled = false;
            _ListFrame = new List<MonsterTextureFrame>();
        }

        public MonsterTextureGroup(int Number)
        {
            _Number = Number;
            _IsEnabled = false;
            _ListFrame = new List<MonsterTextureFrame>();
        }

        public MonsterTextureGroup(BinaryReader BR)
        {
            _Number = BR.ReadInt32();
            _IsEnabled = BR.ReadBoolean();

            _ListFrame = new List<MonsterTextureFrame>();
            int ListFrameCount = BR.ReadInt32();
            for (int F = 0; F < ListFrameCount; ++F)
            {
                _ListFrame.Add(new MonsterTextureFrame(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Number);
            BW.Write(_IsEnabled);

            BW.Write(_ListFrame.Count);
            foreach (MonsterTextureFrame ActiveFrame in _ListFrame)
            {
                ActiveFrame.Save(BW);
            }
        }

        public override string ToString()
        {
            return "Group " + _Number + " (" + _ListFrame.Count + ")";
        }

        #region Properties

        [Category("Group"),
        Description("The group's number (TEX_ANIME n): scripts name it to turn it on or off (_SET_TEX_ANIME_SW).")]
        public int Number
        {
            get
            {
                return _Number;
            }
            set
            {
                _Number = value;
            }
        }

        [DisplayName("Starts on"),
        Category("Group"),
        Description("TEX_ANIME n,1: the group plays from the monster's appearance."),
        DefaultValue(false)]
        public bool IsEnabled
        {
            get
            {
                return _IsEnabled;
            }
            set
            {
                _IsEnabled = value;
            }
        }

        [DisplayName("Frames"),
        Category("Group"),
        Description("The records the group steps through, looping back to the first after the last.")]
        public List<MonsterTextureFrame> ListFrame
        {
            get
            {
                return _ListFrame;
            }
            set
            {
                _ListFrame = value;
            }
        }

        #endregion
    }
}
