using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Enter area or Leave area: fires when a character crosses the boundary of the named area.
    public class AreaEvent : MapEvent
    {
        readonly WorldLogic Logic;
        private string _AreaName;

        public AreaEvent(WorldLogic Logic, string Name, string OutputName)
            : base(140, 70, Name, new string[0], new string[] { OutputName })
        {
            this.Logic = Logic;
            _AreaName = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_AreaName);
        }

        public override void Load(BinaryReader BR)
        {
            _AreaName = BR.ReadString();
        }

        public override bool IsValid()
        {
            return Logic.EventArea != null && Logic.EventArea.Name == _AreaName;
        }

        public override MapScript CopyScript()
        {
            AreaEvent NewEvent = new AreaEvent(Logic, Name, ArrayNameCondition[0]);
            NewEvent._AreaName = _AreaName;
            return NewEvent;
        }

        #region Properties

        [CategoryAttribute("Area"),
        DescriptionAttribute("The area whose boundary the character crosses.")]
        public WorldAreaName AreaName
        {
            get
            {
                return new WorldAreaName(_AreaName);
            }
            set
            {
                _AreaName = value.Name;
            }
        }

        #endregion
    }
}
