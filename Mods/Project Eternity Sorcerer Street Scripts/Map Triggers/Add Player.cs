using System;
using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AddPlayerTrigger : BattleTrigger
    {
        private readonly SorcererStreetMap ChapterMap;

        private string _StoryAIPath;
        private int _PlayerTeam;

        public AddPlayerTrigger(SorcererStreetMap Map)
            : base(Map, 140, 70, "Add Player", new string[] { "Add" }, Array.Empty<string>())
        {
            ChapterMap = Map;

            _StoryAIPath = string.Empty;
            _PlayerTeam = 1;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_StoryAIPath);
            BW.Write(_PlayerTeam);
        }

        public override void Load(BinaryReader BR)
        {
            _StoryAIPath = BR.ReadString();
            _PlayerTeam = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            SorcererStreetBattleParams Params = ChapterMap.SorcererStreetParams;

            StoryAI PlayerAI = new StoryAI(_StoryAIPath);
            Bot PlayerBot = PlayerAI.CreateBot(ChapterMap.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);

            Player NewPlayer = new Player(string.Empty, PlayerBot.Name, OnlinePlayerBase.PlayerTypes.Bot, false, _PlayerTeam, false, Color.White);
            NewPlayer.Inventory.Character = new PlayerCharacterInfo(PlayerBot.Character);
            NewPlayer.Inventory.UseBook(PlayerBot.ActiveBook);
            NewPlayer.FillDeck(Params, ChapterMap.Content);
            NewPlayer.Refill(Params);

            if (_PlayerTeam < ChapterMap.ListMultiplayerColor.Count)
            {
                NewPlayer.Color = ChapterMap.ListMultiplayerColor[_PlayerTeam];
            }

            ChapterMap.AddPlayer(NewPlayer);
            MatchStartPlacement.PlacePlayer(ChapterMap, NewPlayer);
            ChapterMap.UpdatePlayersRank();
        }

        public override MapScript CopyScript()
        {
            return new AddPlayerTrigger(ChapterMap);
        }

        #region Properties

        [Category("Player")]
        [Description("AI the player uses, relative to Content/Sorcerer Street/Story AI without extension. It gives the player's name, character, book and strategy.")]
        [DefaultValue("")]
        public string StoryAIPath
        {
            get
            {
                return _StoryAIPath;
            }
            set
            {
                _StoryAIPath = value;
            }
        }

        [Category("Player")]
        [Description("Team of the player. The human players are on team 0, so a different team is an opponent and the same team is an ally.")]
        [DefaultValue(1)]
        public int PlayerTeam
        {
            get
            {
                return _PlayerTeam;
            }
            set
            {
                _PlayerTeam = value;
            }
        }

        #endregion
    }
}
