using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Shows a line in a speech bubble over a character's head for a few seconds. Continues through Refused when the speaker is
    // not loaded.
    public class SayTrigger : WorldTrigger
    {
        public enum Speakers { EventCharacter, SpecificNpc }

        private Speakers _Speaker;
        private WorldPersonReference _Person;
        private string _Text;
        private int _Seconds;

        public SayTrigger(WorldLogic Logic)
            : base(Logic, "Say", new string[] { "Run" }, new string[] { "Done", "Refused" })
        {
            _Speaker = Speakers.EventCharacter;
            _Person = new WorldPersonReference(string.Empty, string.Empty);
            _Text = string.Empty;
            _Seconds = 4;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(System.Convert.ToByte(_Speaker));
            _Person.Write(BW);
            BW.Write(_Text);
            BW.Write(_Seconds);
        }

        public override void Load(BinaryReader BR)
        {
            _Speaker = System.Enum.GetValues<Speakers>()[BR.ReadByte()];
            _Person = new WorldPersonReference(BR);
            _Text = BR.ReadString();
            _Seconds = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            PlayerCharacter SpeakingPerson = Logic.EventCharacter;
            if (_Speaker == Speakers.SpecificNpc)
            {
                SpeakingPerson = Logic.FindLoadedPerson(_Person);
            }
            if (SpeakingPerson == null)
            {
                Logic.ExecuteRefusedScripts(this, 1, "Nobody to speak is loaded.");
                return;
            }
            SpeechBubbles.Say(SpeakingPerson, _Text, _Seconds);
            Logic.ExecuteFollowingScripts(this, 0);
        }

        public override MapScript CopyScript()
        {
            SayTrigger NewTrigger = new SayTrigger(Logic);
            NewTrigger._Speaker = _Speaker;
            NewTrigger._Person = _Person;
            NewTrigger._Text = _Text;
            NewTrigger._Seconds = _Seconds;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Speaker"),
        DescriptionAttribute("Who speaks: the character who set off the event, or the character picked below."),
        DefaultValueAttribute(Speakers.EventCharacter)]
        public Speakers Speaker
        {
            get
            {
                return _Speaker;
            }
            set
            {
                _Speaker = value;
            }
        }

        [CategoryAttribute("Speaker"),
        DescriptionAttribute("The character who speaks when Speaker is SpecificNpc. Pick them in the world.")]
        public WorldPersonReference Person
        {
            get
            {
                return _Person;
            }
            set
            {
                _Person = value;
            }
        }

        [CategoryAttribute("Bubble"),
        DescriptionAttribute("The line shown in the bubble. A new line replaces the speaker's last one."),
        DefaultValueAttribute("")]
        public string Text
        {
            get
            {
                return _Text;
            }
            set
            {
                _Text = value;
            }
        }

        [CategoryAttribute("Bubble"),
        DescriptionAttribute("How many seconds of simulation the bubble stays."),
        DefaultValueAttribute(4)]
        public int Seconds
        {
            get
            {
                return _Seconds;
            }
            set
            {
                _Seconds = value;
            }
        }

        #endregion
    }
}
