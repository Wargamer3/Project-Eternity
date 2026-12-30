using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Checks whether someone feels at least this well about the character who set off the event.
    public class AttitudeReachedCondition : WorldCondition
    {
        private WorldPersonReference _Person;
        private Attitudes _Attitude;

        public AttitudeReachedCondition(WorldLogic Logic)
            : base(Logic, "Attitude reached", new string[] { "Check" }, new string[] { "Yes", "No" })
        {
            _Person = new WorldPersonReference(string.Empty, string.Empty);
            _Attitude = Attitudes.Friendly;
        }

        public override void Save(BinaryWriter BW)
        {
            _Person.Write(BW);
            BW.Write(Convert.ToByte(_Attitude));
        }

        public override void Load(BinaryReader BR)
        {
            _Person = new WorldPersonReference(BR);
            _Attitude = Enum.GetValues<Attitudes>()[BR.ReadByte()];
        }

        public override void Update(int Index)
        {
            PlayerCharacter AskedPerson = Logic.FindLoadedPerson(_Person);
            if (AskedPerson == null || Logic.EventCharacter == null)
            {
                Logic.ExecuteRefusedScripts(this, 1, _Person + " is not around.");
                return;
            }

            if (AttitudeRules.GetAttitude(AskedPerson, Logic.EventCharacter) >= _Attitude)
            {
                Logic.ExecuteFollowingScripts(this, 0);
            }
            else
            {
                Logic.ExecuteFollowingScripts(this, 1);
            }
        }

        public override MapScript CopyScript()
        {
            AttitudeReachedCondition NewCondition = new AttitudeReachedCondition(Logic);
            NewCondition._Person = _Person;
            NewCondition._Attitude = _Attitude;
            return NewCondition;
        }

        #region Properties

        [CategoryAttribute("Attitude"),
        DescriptionAttribute("The person whose attitude toward the character is checked. Pick them in the world.")]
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
        DescriptionAttribute("The worst attitude that continues through Yes, from Hostile, the worst, to Helpful, the best."),
        DefaultValueAttribute(Attitudes.Friendly)]
        public Attitudes Attitude
        {
            get
            {
                return _Attitude;
            }
            set
            {
                _Attitude = value;
            }
        }

        #endregion
    }
}
