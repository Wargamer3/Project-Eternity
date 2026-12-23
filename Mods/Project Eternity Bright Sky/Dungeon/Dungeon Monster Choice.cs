using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One monster a floor can hold, named by its file (BT_ENEMY_LAYOUT's monster number).
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class DungeonMonsterChoice
    {
        private string _Path;

        public DungeonMonsterChoice()
        {
            _Path = string.Empty;
        }

        public DungeonMonsterChoice(string Path)
        {
            _Path = Path;
        }

        public DungeonMonsterChoice(BinaryReader BR)
        {
            _Path = BR.ReadString();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Path);
        }

        /// <summary>
        /// Whether the monster the path names is in the content.
        /// </summary>
        public bool IsFileFound()
        {
            return _Path.Length > 0 && File.Exists(Monster.ContentPath + _Path + Monster.FileExtension);
        }

        public override string ToString()
        {
            if (_Path.Length == 0)
            {
                return "Monster without a path";
            }

            return _Path;
        }

        #region Properties

        [Category("Monster"),
        Description("The monster, relative to Content/Bright Sky/Monsters and without the extension."),
        DefaultValue(""),
        TypeConverter(typeof(DungeonMonsterPathConverter))]
        public string Path
        {
            get
            {
                return _Path;
            }
            set
            {
                _Path = value;
            }
        }

        #endregion
    }
}
