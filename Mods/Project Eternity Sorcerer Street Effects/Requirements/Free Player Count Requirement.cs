using System.IO;
using System.ComponentModel;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Compares the number of players still in the game who are not imprisoned.
    public sealed class SorcererStreetFreePlayerCountRequirement : SorcererStreetRequirement
    {
        private Operators.LogicOperators _LogicOperator = Operators.LogicOperators.GreaterOrEqual;
        private int _FreePlayerCount = 2;

        public SorcererStreetFreePlayerCountRequirement()
            : this(null)
        {
        }

        public SorcererStreetFreePlayerCountRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Free Player Count", Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_LogicOperator);
            BW.Write(_FreePlayerCount);
        }

        protected override void Load(BinaryReader BR)
        {
            _LogicOperator = (Operators.LogicOperators)BR.ReadByte();
            _FreePlayerCount = BR.ReadInt32();
        }

        public override bool CanActivatePassive()
        {
            int FreePlayers = 0;
            foreach (Player BoardPlayer in Params.Map.ListPlayer)
            {
                if (BoardPlayer.TeamIndex >= 0 && BoardPlayer.OnlinePlayerType != OnlinePlayerBase.PlayerTypeNA && !ShrinePlayerEnchantment.IsImprisoned(BoardPlayer))
                {
                    FreePlayers++;
                }
            }

            return Operators.CompareValue(_LogicOperator, FreePlayers, _FreePlayerCount);
        }

        public override BaseSkillRequirement Copy()
        {
            SorcererStreetFreePlayerCountRequirement NewRequirement = new SorcererStreetFreePlayerCountRequirement(Params);
            NewRequirement._LogicOperator = _LogicOperator;
            NewRequirement._FreePlayerCount = _FreePlayerCount;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SorcererStreetFreePlayerCountRequirement SourceRequirement = (SorcererStreetFreePlayerCountRequirement)Copy;
            _LogicOperator = SourceRequirement._LogicOperator;
            _FreePlayerCount = SourceRequirement._FreePlayerCount;
        }

        #region Properties

        [Category("Requirement")]
        [Description("How the number of free players is compared.")]
        [DefaultValue(Operators.LogicOperators.GreaterOrEqual)]
        public Operators.LogicOperators LogicOperator
        {
            get
            {
                return _LogicOperator;
            }
            set
            {
                _LogicOperator = value;
            }
        }

        [Category("Requirement")]
        [Description("The number of players in the game and not imprisoned it is compared to.")]
        [DefaultValue(2)]
        public int FreePlayerCount
        {
            get
            {
                return _FreePlayerCount;
            }
            set
            {
                _FreePlayerCount = value;
            }
        }

        #endregion
    }
}
