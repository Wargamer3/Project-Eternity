using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Checks whether a town or another group thinks at least this well of the household.
    public class ReputationReachedCondition : WorldCondition
    {
        private string _Group;
        private ReputationTier.Tiers _Tier;

        public ReputationReachedCondition(WorldLogic Logic)
            : base(Logic, "Reputation reached", new string[] { "Check" }, new string[] { "Yes", "No" })
        {
            _Group = string.Empty;
            _Tier = ReputationTier.Tiers.Liked;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Group);
            BW.Write(Convert.ToByte(_Tier));
        }

        public override void Load(BinaryReader BR)
        {
            _Group = BR.ReadString();
            _Tier = Enum.GetValues<ReputationTier.Tiers>()[BR.ReadByte()];
        }

        public override void Update(int Index)
        {
            ReputationBook Reputations = TownLife.Book.Reputations;
            if (!Reputations.HasScore(_Group))
            {
                Logic.ExecuteRefusedScripts(this, 1, "There is no town or group named " + _Group + ".");
                return;
            }

            if (Reputations.GetScore(_Group).GetTier() >= _Tier)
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
            ReputationReachedCondition NewCondition = new ReputationReachedCondition(Logic);
            NewCondition._Group = _Group;
            NewCondition._Tier = _Tier;
            return NewCondition;
        }

        #region Properties

        [CategoryAttribute("Reputation"),
        DescriptionAttribute("The town or the group whose opinion of the household is checked. Groups are made in the Groups view of the Logic page.")]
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
        DescriptionAttribute("The worst opinion that continues through Yes, from Hunted, the worst, to Revered, the best."),
        DefaultValueAttribute(ReputationTier.Tiers.Liked)]
        public ReputationTier.Tiers Tier
        {
            get
            {
                return _Tier;
            }
            set
            {
                _Tier = value;
            }
        }

        #endregion
    }
}
