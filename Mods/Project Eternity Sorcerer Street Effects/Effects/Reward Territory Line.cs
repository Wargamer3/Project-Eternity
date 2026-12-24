using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The spell user gains gold with enough territories in a row, or draws cards.
    /// </summary>
    public sealed class RewardTerritoryLineEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Reward Territory Line";

        private int _LineLength = 4;
        private int _Gold = 500;
        private int _DrawnCards = 2;

        public RewardTerritoryLineEffect()
            : this(null)
        {
        }

        public RewardTerritoryLineEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LineLength = BR.ReadInt32();
            _Gold = BR.ReadInt32();
            _DrawnCards = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LineLength);
            BW.Write(_Gold);
            BW.Write(_DrawnCards);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }


            if (OwnsTerritoryLine(SpellContext.SpellUser))
            {
                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(_Gold);
            }
            else
            {
                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(_DrawnCards * SpellBoardValue.GetExpectedDrawValue(SpellContext.SpellUser.ListRemainingCardInDeck));
            }

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player SpellUser = LocalContext.SpellContext.SpellUser;
            if (!OwnsTerritoryLine(SpellUser))
            {
                SpellUser.DrawCards(Params, _DrawnCards);
                return "Drew " + _DrawnCards + " Cards";
            }

            SpellUser.Gold += _Gold;
            Params.Map.UpdateTotalMagic();
            return "Acquired " + _Gold + "G";
        }

        private bool OwnsTerritoryLine(Player SpellUser)
        {
            foreach (TerrainSorcererStreet OwnedTerritory in SpellUser.ListSummonedCreature)
            {
                if (ContinuesTerritoryLine(SpellUser, new List<TerrainSorcererStreet>() { OwnedTerritory }))
                {
                    return true;
                }
            }

            return false;
        }

        private bool ContinuesTerritoryLine(Player SpellUser, List<TerrainSorcererStreet> ListLineTerritory)
        {
            if (ListLineTerritory.Count >= _LineLength)
            {
                return true;
            }

            foreach (TerrainSorcererStreet NextTerritory in Params.Map.GetTerritoriesWithinCreatureMovementRange(ListLineTerritory[ListLineTerritory.Count - 1], 1, 1))
            {
                if (NextTerritory.PlayerOwner != SpellUser || ListLineTerritory.Contains(NextTerritory))
                {
                    continue;
                }

                List<TerrainSorcererStreet> ListLongerLine = new List<TerrainSorcererStreet>(ListLineTerritory);
                ListLongerLine.Add(NextTerritory);
                if (ContinuesTerritoryLine(SpellUser, ListLongerLine))
                {
                    return true;
                }
            }

            return false;
        }

        protected override BaseEffect DoCopy()
        {
            RewardTerritoryLineEffect NewEffect = new RewardTerritoryLineEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RewardTerritoryLineEffect Source = (RewardTerritoryLineEffect)Copy;
            _LineLength = Source._LineLength;
            _Gold = Source._Gold;
            _DrawnCards = Source._DrawnCards;
        }

        #region Properties

        [Category("Effects")]
        [Description("The number of territories that must follow each other.")]
        [DefaultValue(4)]
        public int LineLength
        {
            get
            {
                return _LineLength;
            }
            set
            {
                _LineLength = value;
            }
        }

        [Category("Effects")]
        [Description("The gold gained with the line.")]
        [DefaultValue(500)]
        public int Gold
        {
            get
            {
                return _Gold;
            }
            set
            {
                _Gold = value;
            }
        }

        [Category("Effects")]
        [Description("The number of cards drawn otherwise.")]
        [DefaultValue(2)]
        public int DrawnCards
        {
            get
            {
                return _DrawnCards;
            }
            set
            {
                _DrawnCards = value;
            }
        }

        #endregion
    }
}
