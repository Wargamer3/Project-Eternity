using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Information gathered: fires when a character has asked around a town about a subject. Continues through Misled when they got it all wrong.
    public class InformationEvent : MapEvent
    {
        private readonly WorldLogic Logic;
        private string _Town;
        private string _Topic;

        public InformationEvent(WorldLogic Logic)
            : base(140, 70, WorldLogic.EventInformationGathered, new string[0], new string[] { "Learned", "Misled" })
        {
            this.Logic = Logic;
            _Town = string.Empty;
            _Topic = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Town);
            BW.Write(_Topic);
        }

        public override void Load(BinaryReader BR)
        {
            _Town = BR.ReadString();
            _Topic = BR.ReadString();
        }

        public override bool IsValid()
        {
            return (_Town.Length == 0 || _Town == Logic.EventTown) && (_Topic.Length == 0 || _Topic == Logic.EventTopic);
        }

        public override MapScript CopyScript()
        {
            InformationEvent NewEvent = new InformationEvent(Logic);
            NewEvent._Town = _Town;
            NewEvent._Topic = _Topic;
            return NewEvent;
        }

        #region Properties

        [CategoryAttribute("Information"),
        DescriptionAttribute("The town the character asks around in. Empty for any town.")]
        public LogicListedName Town
        {
            get
            {
                return new LogicListedName(LogicListedName.Sources.ReputationGroup, _Town);
            }
            set
            {
                _Town = value.Name;
            }
        }

        [CategoryAttribute("Information"),
        DescriptionAttribute("The name of the subject, as the menu of Gather Information shows it. Empty for any subject."),
        DefaultValueAttribute("")]
        public string Topic
        {
            get
            {
                return _Topic;
            }
            set
            {
                _Topic = value;
            }
        }

        #endregion
    }
}
