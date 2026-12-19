using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A model a monster carries (model_name 1 to 3 of MonstorTable): a character of its own whose root hangs from the monster's root, so it
    /// stands and turns with the monster. It plays the motion number the monster plays, at the monster's speed when its script gives one,
    /// with its own KEY lines (SetupViewMonstor, the motion requests of CMonstorUnit::Step).
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class MonsterAttachment
    {
        private string _ModelPath;
        private List<MonsterMotion> _ListMotion;

        public MonsterAttachment()
        {
            _ModelPath = string.Empty;
            _ListMotion = new List<MonsterMotion>();
        }

        public MonsterAttachment(string ModelPath)
        {
            _ModelPath = ModelPath;
            _ListMotion = new List<MonsterMotion>();
        }

        public MonsterAttachment(BinaryReader BR)
        {
            _ModelPath = BR.ReadString();

            _ListMotion = new List<MonsterMotion>();
            int ListMotionCount = BR.ReadInt32();
            for (int M = 0; M < ListMotionCount; ++M)
            {
                _ListMotion.Add(new MonsterMotion(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_ModelPath);

            BW.Write(_ListMotion.Count);
            foreach (MonsterMotion ActiveMotion in _ListMotion)
            {
                ActiveMotion.Save(BW);
            }
        }

        public override string ToString()
        {
            return _ModelPath;
        }

        #region Properties

        [Category("Attachment"),
        Description("Model the monster carries, relative to the game data, without the extension (dun/monstor/c14b).")]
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

        [DisplayName("Motions"),
        Category("Attachment"),
        Description("KEY lines of the attached model's info.cfg: its own key frames for each motion number the monster plays.")]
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

        #endregion
    }
}
