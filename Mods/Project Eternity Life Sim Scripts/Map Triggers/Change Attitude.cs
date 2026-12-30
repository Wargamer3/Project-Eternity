using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes someone feel better or worse about the character who set off the event, for some hours. Continues through Refused when they are not around.
    public class ChangeAttitudeTrigger : WorldTrigger
    {
        private WorldPersonReference _Person;
        private int _Steps;
        private double _Hours;

        public ChangeAttitudeTrigger(WorldLogic Logic)
            : base(Logic, "Change attitude", new string[] { "Run" }, new string[] { "Done", "Refused" })
        {
            _Person = new WorldPersonReference(string.Empty, string.Empty);
            _Steps = 1;
            _Hours = 24d;
        }

        public override void Save(BinaryWriter BW)
        {
            _Person.Write(BW);
            BW.Write(_Steps);
            BW.Write(_Hours);
        }

        public override void Load(BinaryReader BR)
        {
            _Person = new WorldPersonReference(BR);
            _Steps = BR.ReadInt32();
            _Hours = BR.ReadDouble();
        }

        public override void Update(int Index)
        {
            PlayerCharacter ChangedPerson = Logic.FindLoadedPerson(_Person);
            if (ChangedPerson == null || Logic.EventCharacter == null)
            {
                Logic.ExecuteRefusedScripts(this, 1, _Person + " is not around.");
                return;
            }

            AttitudeRules.MoveAttitude(ChangedPerson, Logic.EventCharacter, _Steps, _Hours);
            Logic.ExecuteFollowingScripts(this, 0);
        }

        public override MapScript CopyScript()
        {
            ChangeAttitudeTrigger NewTrigger = new ChangeAttitudeTrigger(Logic);
            NewTrigger._Person = _Person;
            NewTrigger._Steps = _Steps;
            NewTrigger._Hours = _Hours;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Attitude"),
        DescriptionAttribute("The person whose attitude toward the character changes. Pick them in the world.")]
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

        [CategoryAttribute("Attitude"),
        DescriptionAttribute("How many steps better the attitude gets, among hostile, unfriendly, indifferent, friendly and helpful. Less than 0 for worse."),
        DefaultValueAttribute(1)]
        public int Steps
        {
            get
            {
                return _Steps;
            }
            set
            {
                _Steps = value;
            }
        }

        [CategoryAttribute("Attitude"),
        DescriptionAttribute("How many hours of the world it lasts."),
        DefaultValueAttribute(24d)]
        public double Hours
        {
            get
            {
                return _Hours;
            }
            set
            {
                _Hours = value;
            }
        }

        #endregion
    }
}
