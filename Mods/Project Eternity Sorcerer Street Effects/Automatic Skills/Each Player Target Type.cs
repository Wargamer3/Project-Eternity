using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetEachPlayerTargetType : SorcererStreetAutomaticTargetType
    {
        public enum PlayerRoles { Self, Opponent }

        public static string Name = "Sorcerer Street Each Player";

        private PlayerRoles _PlayerRole = PlayerRoles.Self;
        private bool _IncludeSourcePlayer = true;

        public SorcererStreetEachPlayerTargetType()
            : this(null)
        {
        }

        public SorcererStreetEachPlayerTargetType(SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _PlayerRole = (PlayerRoles)BR.ReadByte();
            _IncludeSourcePlayer = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_PlayerRole);
            BW.Write(_IncludeSourcePlayer);
        }

        public override bool CanExecuteEffectOnTarget(BaseEffect ActiveSkillEffect)
        {
            return true;
        }

        public override void ExecuteAndAddEffectsToTarget(List<BaseEffect> ListEffect, string SkillName)
        {
            SorcererStreetMap Map = Params.Map;
            SorcererStreetBattleContext GlobalContext = Params.GlobalContext;
            BattleCreatureInfo SourceSelfCreature = GlobalContext.SelfCreature;
            BattleCreatureInfo SourceOpponentCreature = GlobalContext.OpponentCreature;
            Player SourcePlayer = Params.GlobalPlayerContext.ActivePlayer;
            int SourcePlayerIndex = Params.GlobalPlayerContext.ActivePlayerIndex;

            foreach (int EachPlayerIndex in Map.GetOccupiedPlayerIndexes())
            {
                Player EachPlayer = Map.ListPlayer[EachPlayerIndex];
                if (EachPlayer.TeamIndex < 0 || (!_IncludeSourcePlayer && EachPlayer == SourceSelfCreature.Owner))
                {
                    continue;
                }

                BattleCreatureInfo EachPlayerInfo = new BattleCreatureInfo(null, EachPlayer, Map.DicTeam[EachPlayer.TeamIndex]);
                EachPlayerInfo.PlayerIndex = EachPlayerIndex;
                if (_PlayerRole == PlayerRoles.Self)
                {
                    GlobalContext.SelfCreature = EachPlayerInfo;
                    Params.GlobalPlayerContext.SetPlayer(EachPlayerIndex, EachPlayer);
                }
                else
                {
                    GlobalContext.OpponentCreature = EachPlayerInfo;
                }

                foreach (BaseEffect ActiveEffect in ListEffect)
                {
                    if (ActiveEffect.CanActivate())
                    {
                        ActiveEffect.Copy().ExecuteEffect();
                    }
                }
            }

            GlobalContext.SelfCreature = SourceSelfCreature;
            GlobalContext.OpponentCreature = SourceOpponentCreature;
            Params.GlobalPlayerContext.SetPlayer(SourcePlayerIndex, SourcePlayer);
        }

        public override AutomaticSkillTargetType Copy()
        {
            SorcererStreetEachPlayerTargetType NewTarget = new SorcererStreetEachPlayerTargetType(Params);
            NewTarget._PlayerRole = _PlayerRole;
            NewTarget._IncludeSourcePlayer = _IncludeSourcePlayer;
            return NewTarget;
        }

        public override void CopyMembers(AutomaticSkillTargetType Copy)
        {
            SorcererStreetEachPlayerTargetType SourceTarget = (SorcererStreetEachPlayerTargetType)Copy;
            _PlayerRole = SourceTarget._PlayerRole;
            _IncludeSourcePlayer = SourceTarget._IncludeSourcePlayer;
        }

        #region Properties

        [Category("Target")]
        [Description("Self places each player as the context's own player, so effects on Self act on them. Opponent keeps the source player as Self and places each player as the opponent.")]
        [DefaultValue(PlayerRoles.Self)]
        public PlayerRoles PlayerRole
        {
            get
            {
                return _PlayerRole;
            }
            set
            {
                _PlayerRole = value;
            }
        }

        [Category("Target")]
        [Description("Also go through the player who was Self when the activation started.")]
        [DefaultValue(true)]
        public bool IncludeSourcePlayer
        {
            get
            {
                return _IncludeSourcePlayer;
            }
            set
            {
                _IncludeSourcePlayer = value;
            }
        }

        #endregion
    }
}
