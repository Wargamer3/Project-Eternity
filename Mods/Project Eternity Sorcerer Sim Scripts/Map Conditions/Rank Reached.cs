using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Checks whether the sorcerer who set off the event is at least that well known among the Cepters.
    public class RankReachedCondition : WorldCondition
    {
        private CepterRank.Ranks _Rank;

        public RankReachedCondition(WorldLogic Logic)
            : base(Logic, "Rank reached", new string[] { "Check" }, new string[] { "Yes", "No" })
        {
            _Rank = CepterRank.Ranks.Apprentice;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Rank.ToString());
        }

        public override void Load(BinaryReader BR)
        {
            _Rank = Enum.Parse<CepterRank.Ranks>(BR.ReadString());
        }

        public override void Update(int Index)
        {
            Sorcerer CheckedSorcerer = PlayingSorcerers.GetSorcerer(Logic.EventCharacter);
            if (CheckedSorcerer != null && CheckedSorcerer.GetRank() >= _Rank)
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
            RankReachedCondition NewCondition = new RankReachedCondition(Logic);
            NewCondition._Rank = _Rank;
            return NewCondition;
        }

        #region Properties

        [CategoryAttribute("Sorcerer"),
        DescriptionAttribute("The lowest rank that goes on through Yes."),
        DefaultValueAttribute(CepterRank.Ranks.Apprentice)]
        public CepterRank.Ranks Rank
        {
            get
            {
                return _Rank;
            }
            set
            {
                _Rank = value;
            }
        }

        #endregion
    }
}
