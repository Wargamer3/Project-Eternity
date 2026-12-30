using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Counts a favor or a disservice of the household toward a town or another group. Continues through Refused when that town or group no longer exists.
    public class ChangeReputationTrigger : WorldTrigger
    {
        private string _Group;
        private ReputationDeeds _Deed;

        public ChangeReputationTrigger(WorldLogic Logic)
            : base(Logic, "Change reputation", new string[] { "Run" }, new string[] { "Done", "Refused" })
        {
            _Group = string.Empty;
            _Deed = ReputationDeeds.MinorFavor;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Group);
            BW.Write(Convert.ToByte(_Deed));
        }

        public override void Load(BinaryReader BR)
        {
            _Group = BR.ReadString();
            _Deed = Enum.GetValues<ReputationDeeds>()[BR.ReadByte()];
        }

        public override void Update(int Index)
        {
            ReputationBook Reputations = TownLife.Book.Reputations;
            if (!Reputations.HasScore(_Group))
            {
                Logic.ExecuteRefusedScripts(this, 1, "There is no town or group named " + _Group + ".");
                return;
            }

            Logic.KeepReputationForTest(Reputations.GetScore(_Group));
            TownLife.ReceiveDeed(_Group, _Deed);
            Logic.ExecuteFollowingScripts(this, 0);
        }

        public override MapScript CopyScript()
        {
            ChangeReputationTrigger NewTrigger = new ChangeReputationTrigger(Logic);
            NewTrigger._Group = _Group;
            NewTrigger._Deed = _Deed;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Reputation"),
        DescriptionAttribute("The town or the group the household helped or wronged. Groups are made in the Groups view of the Logic page.")]
        public LogicListedName Group
        {
            get
            {
                return new LogicListedName(LogicListedName.Sources.ReputationGroup, _Group);
            }
            set
            {
                _Group = value.Name;
            }
        }

        [CategoryAttribute("Reputation"),
        DescriptionAttribute("How much the deed matters: 1 point for a minor one, 2 for a moderate one and 5 for a major one, gained by a favor and lost by a disservice."
            + " The better the household is known, the bigger a favor must be to count."),
        DefaultValueAttribute(ReputationDeeds.MinorFavor)]
        public ReputationDeeds Deed
        {
            get
            {
                return _Deed;
            }
            set
            {
                _Deed = value;
            }
        }

        #endregion
    }
}
