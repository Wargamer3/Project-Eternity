using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A character an event script loads (_LOAD_CHARA, _LOAD_SCENE): the cfg of a character pack, the model it names and its KEY lines.
    /// Scripts name the pack and the cfg; the model's animation of the same index plays each motion. A cfg without a model of its own (only
    /// MOTION and KEY lines, such as c01deb02.cfg) adds motions to the main character: its model is the main character's mesh with them.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonEventModel
    {
        private string _PackPath;
        private string _ConfigName;
        private string _ModelName;
        private string _ShadowModelName;
        private int _FirstMotion;
        private float _BodyHeight;
        private List<MonsterMotion> _ListMotion;
        private List<MonsterTextureGroup> _ListTextureGroup;
        private List<DungeonMotionSound> _ListMotionSound;

        public DungeonEventModel()
        {
            _PackPath = string.Empty;
            _ConfigName = string.Empty;
            _ModelName = string.Empty;
            _ShadowModelName = string.Empty;
            _FirstMotion = 0;
            _BodyHeight = Monster.DefaultBodyHeight;
            _ListMotion = new List<MonsterMotion>();
            _ListTextureGroup = new List<MonsterTextureGroup>();
            _ListMotionSound = new List<DungeonMotionSound>();
        }

        public DungeonEventModel(string PackPath, string ConfigName, string ModelName)
        {
            _PackPath = PackPath;
            _ConfigName = ConfigName;
            _ModelName = ModelName;
            _ShadowModelName = string.Empty;
            _FirstMotion = 0;
            _BodyHeight = Monster.DefaultBodyHeight;
            _ListMotion = new List<MonsterMotion>();
            _ListTextureGroup = new List<MonsterTextureGroup>();
            _ListMotionSound = new List<DungeonMotionSound>();
        }

        public DungeonEventModel(BinaryReader BR)
        {
            _ListMotion = new List<MonsterMotion>();
            _ListTextureGroup = new List<MonsterTextureGroup>();
            _ListMotionSound = new List<DungeonMotionSound>();
            _PackPath = BR.ReadString();
            _ConfigName = BR.ReadString();
            _ModelName = BR.ReadString();
            _ShadowModelName = BR.ReadString();
            _FirstMotion = BR.ReadInt32();
            _BodyHeight = BR.ReadSingle();

            int ListMotionCount = BR.ReadInt32();
            for (int M = 0; M < ListMotionCount; ++M)
            {
                _ListMotion.Add(new MonsterMotion(BR));
            }

            int ListTextureGroupCount = BR.ReadInt32();
            for (int G = 0; G < ListTextureGroupCount; ++G)
            {
                _ListTextureGroup.Add(new MonsterTextureGroup(BR));
            }

            int ListMotionSoundCount = BR.ReadInt32();
            for (int S = 0; S < ListMotionSoundCount; ++S)
            {
                _ListMotionSound.Add(new DungeonMotionSound(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_PackPath);
            BW.Write(_ConfigName);
            BW.Write(_ModelName);
            BW.Write(_ShadowModelName);
            BW.Write(_FirstMotion);
            BW.Write(_BodyHeight);

            BW.Write(_ListMotion.Count);
            foreach (MonsterMotion ActiveMotion in _ListMotion)
            {
                ActiveMotion.Save(BW);
            }

            BW.Write(_ListTextureGroup.Count);
            foreach (MonsterTextureGroup ActiveGroup in _ListTextureGroup)
            {
                ActiveGroup.Save(BW);
            }

            BW.Write(_ListMotionSound.Count);
            foreach (DungeonMotionSound ActiveSound in _ListMotionSound)
            {
                ActiveSound.Save(BW);
            }
        }

        /// <summary>
        /// Whether a script's pack and cfg names name this model; the game's file names ignore case.
        /// </summary>
        public bool IsNamed(string PackPath, string ConfigName)
        {
            return string.Equals(_PackPath, PackPath, StringComparison.OrdinalIgnoreCase)
                && string.Equals(_ConfigName, ConfigName, StringComparison.OrdinalIgnoreCase);
        }

        public override string ToString()
        {
            return _PackPath + " " + _ConfigName;
        }

        #region Properties

        [Category("Files"),
        Description("The character pack, relative to the game data, such as dun/ex/c20a.chr."),
        DefaultValue("")]
        public string PackPath
        {
            get
            {
                return _PackPath;
            }
            set
            {
                _PackPath = value;
            }
        }

        [Category("Files"),
        Description("The cfg member of the pack the script loads, such as info.cfg."),
        DefaultValue("")]
        public string ConfigName
        {
            get
            {
                return _ConfigName;
            }
            set
            {
                _ConfigName = value;
            }
        }

        [Category("Files"),
        Description("The model member the cfg names (MODEL), such as c20a.mds."),
        DefaultValue("")]
        public string ModelName
        {
            get
            {
                return _ModelName;
            }
            set
            {
                _ModelName = value;
            }
        }

        [DisplayName("Shadow model"),
        Category("Files"),
        Description("The model member the cfg draws as the character's shadow (SHADOW_MODEL), such as e28ebe01s.mds, or empty for none."),
        DefaultValue("")]
        public string ShadowModelName
        {
            get
            {
                return _ShadowModelName;
            }
            set
            {
                _ShadowModelName = value;
            }
        }

        [DisplayName("First motion"),
        Category("Motions"),
        Description("The script number of the first KEY line (the cfg's KEY_START), such as 300 for the motions an event pack adds to Toan."),
        DefaultValue(0)]
        public int FirstMotion
        {
            get
            {
                return _FirstMotion;
            }
            set
            {
                _FirstMotion = value;
            }
        }

        [Category("Character"),
        Description("BODY_SIZE's height in the cfg (CommandBODY_SIZE): a villager's marks and name stand 2 above it. 17 without one."),
        DefaultValue(17f)]
        public float BodyHeight
        {
            get
            {
                return _BodyHeight;
            }
            set
            {
                _BodyHeight = value;
            }
        }

        [DisplayName("Motions"),
        Category("Motions"),
        Description("The cfg's KEY lines, by motion number.")]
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

        [DisplayName("Texture animations"),
        Category("Motions"),
        Description("The cfg's TEX_ANIME groups a map character plays (BtNPCTexAnime), as a monster's are kept.")]
        public List<MonsterTextureGroup> ListTextureGroup
        {
            get
            {
                return _ListTextureGroup;
            }
            set
            {
                _ListTextureGroup = value;
            }
        }

        [DisplayName("Motion sounds"),
        Category("Motions"),
        Description("The cfg's FOOT and EVENT lines: the key frames at which the character's feet and the sounds of its motions are heard.")]
        public List<DungeonMotionSound> ListMotionSound
        {
            get
            {
                return _ListMotionSound;
            }
            set
            {
                _ListMotionSound = value;
            }
        }

        #endregion
    }
}
