using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Places every player still in the game in the context, one at a time, and activates the following skills on the Each Player moment for them.
    public sealed class ForEachPlayerEffect : SorcererStreetEffect
    {
        public enum PlayerRoles { Self, Opponent }

        public const string EachPlayerRequirementName = "Sorcerer Street Each Player";

        public static string Name = "Sorcerer Street For Each Player";

        private PlayerRoles _PlayerRole = PlayerRoles.Self;
        private bool _IncludeSourcePlayer = true;

        public ForEachPlayerEffect()
            : this(null)
        {
        }

        public ForEachPlayerEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _PlayerRole = (PlayerRoles)BR.ReadByte();
            _IncludeSourcePlayer = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_PlayerRole);
            BW.Write(_IncludeSourcePlayer);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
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

                foreach (BaseAutomaticSkill EachPlayerSkill in ListFollowingSkill)
                {
                    EachPlayerSkill.AddSkillEffectsToTarget(EachPlayerRequirementName);
                }
            }

            GlobalContext.SelfCreature = SourceSelfCreature;
            GlobalContext.OpponentCreature = SourceOpponentCreature;
            Params.GlobalPlayerContext.SetPlayer(SourcePlayerIndex, SourcePlayer);
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            ForEachPlayerEffect NewEffect = new ForEachPlayerEffect(Params);
            NewEffect._PlayerRole = _PlayerRole;
            NewEffect._IncludeSourcePlayer = _IncludeSourcePlayer;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ForEachPlayerEffect SourceEffect = (ForEachPlayerEffect)Copy;
            _PlayerRole = SourceEffect._PlayerRole;
            _IncludeSourcePlayer = SourceEffect._IncludeSourcePlayer;
        }

        #region Properties

        [Category("Effects")]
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

        [Category("Effects")]
        [Description("Also go through the player who was Self when the effect started.")]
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
