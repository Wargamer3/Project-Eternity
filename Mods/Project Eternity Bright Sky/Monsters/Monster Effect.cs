using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One row of Dark Cloud 2's effect table (eff_spt_base_def) that a monster's script, or one of its effects' scripts, starts by name:
    /// the model the effect moves and the script that moves it (dungeon/eff_script/*.stb), with the KEY lines of the model's info.cfg.
    /// Effects built on a picture rather than a model (EFF_SPT_BASE_IMG) have no model path: their sprites are drawn with the pictures of a
    /// texture block, saved as PNG files in a folder of Textures.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class MonsterEffect
    {
        private string _Name;
        private string _ModelPath;
        private string _ScriptPath;
        private List<string> _ListMotionName;
        private List<MonsterMotion> _ListMotion;
        private string _TextureFolder;

        public MonsterEffect()
        {
            _Name = string.Empty;
            _ModelPath = string.Empty;
            _ScriptPath = string.Empty;
            _ListMotionName = new List<string>();
            _ListMotion = new List<MonsterMotion>();
            _TextureFolder = string.Empty;
        }

        public MonsterEffect(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _ModelPath = BR.ReadString();
            _ScriptPath = BR.ReadString();
            _ListMotionName = new List<string>();
            _ListMotion = new List<MonsterMotion>();

            int ListMotionCount = BR.ReadInt32();
            for (int M = 0; M < ListMotionCount; ++M)
            {
                _ListMotionName.Add(BR.ReadString());
                _ListMotion.Add(new MonsterMotion(BR));
            }

            _TextureFolder = BR.ReadString();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_ModelPath);
            BW.Write(_ScriptPath);

            BW.Write(_ListMotion.Count);
            for (int M = 0; M < _ListMotion.Count; ++M)
            {
                BW.Write(_ListMotionName[M]);
                _ListMotion[M].Save(BW);
            }

            BW.Write(_TextureFolder);
        }

        public override string ToString()
        {
            return _Name;
        }

        #region Properties

        [Category("Effect"),
        Description("The name scripts start the effect by (_ESM_CREATE, _ES_CREATE)."),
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

        [Category("Effect"),
        Description("The effect's model, relative to Models, without the extension. Empty for an effect drawn with pictures."),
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

        [Category("Effect"),
        Description("The effect's script, relative to Data (dungeon/eff_script/*.stb)."),
        DefaultValue("")]
        public string ScriptPath
        {
            get
            {
                return _ScriptPath;
            }
            set
            {
                _ScriptPath = value;
            }
        }

        [DisplayName("Motion names"),
        Category("Effect"),
        Description("The name of each motion of the model (KEY lines), which the effect's script plays by name.")]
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

        [DisplayName("Motions"),
        Category("Effect"),
        Description("The key frames of each motion and the frames it advances each tick.")]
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

        [Category("Effect"),
        Description("Folder of Textures holding the pictures the effect's sprites name (_SPT_SET_TEXNAME), such as system or eff_script/base_eff2. Empty for an effect without sprites."),
        DefaultValue("")]
        public string TextureFolder
        {
            get
            {
                return _TextureFolder;
            }
            set
            {
                _TextureFolder = value;
            }
        }

        #endregion
    }
}
