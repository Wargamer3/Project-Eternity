using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
#if !WINDOWS_UAP
using System.Drawing.Design;
#endif
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Adds a computer player to a chapter: their character, their book and their team.
    /// Linked to Game Start, the player is placed like the others, before the first turn.
    /// </summary>
    public sealed class AddPlayerTrigger : BattleTrigger
    {
        private readonly SorcererStreetMap ChapterMap;

        private string _PlayerName;
        private string _CharacterPath;
        private int _PlayerTeam;
        private string[] _ArrayBookCardPath;

        public AddPlayerTrigger(SorcererStreetMap Map)
            : base(Map, 140, 70, "Add Player", new string[] { "Add" }, Array.Empty<string>())
        {
            ChapterMap = Map;

            _PlayerName = string.Empty;
            _CharacterPath = string.Empty;
            _PlayerTeam = 1;
            _ArrayBookCardPath = Array.Empty<string>();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_PlayerName);
            BW.Write(_CharacterPath);
            BW.Write(_PlayerTeam);
            BW.Write(_ArrayBookCardPath.Length);
            foreach (string BookCardPath in _ArrayBookCardPath)
            {
                BW.Write(BookCardPath);
            }
        }

        public override void Load(BinaryReader BR)
        {
            _PlayerName = BR.ReadString();
            _CharacterPath = BR.ReadString();
            _PlayerTeam = BR.ReadInt32();
            _ArrayBookCardPath = new string[BR.ReadInt32()];
            for (int C = 0; C < _ArrayBookCardPath.Length; ++C)
            {
                _ArrayBookCardPath[C] = BR.ReadString();
            }
        }

        public override void Update(int Index)
        {
            SorcererStreetBattleParams Params = ChapterMap.SorcererStreetParams;

            Player NewPlayer = new Player(string.Empty, _PlayerName, OnlinePlayerBase.PlayerTypes.Bot, false, _PlayerTeam, false, Color.White);
            NewPlayer.Inventory.Character = new PlayerCharacterInfo(new PlayerCharacter(_CharacterPath, ChapterMap.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
            NewPlayer.Inventory.UseBook(CreateBook());
            NewPlayer.FillDeck(Params);
            NewPlayer.Refill(Params);

            if (_PlayerTeam < ChapterMap.ListMultiplayerColor.Count)
            {
                NewPlayer.Color = ChapterMap.ListMultiplayerColor[_PlayerTeam];
            }

            ChapterMap.AddPlayer(NewPlayer);
            MatchStartPlacement.PlacePlayer(ChapterMap, NewPlayer);
            ChapterMap.UpdatePlayersRank();
        }

        /// <summary>The card list holds one path per copy. The book holds each card once with its copy count.</summary>
        private CardBook CreateBook()
        {
            SorcererStreetBattleParams Params = ChapterMap.SorcererStreetParams;
            Dictionary<string, CardInfo> DicBookCardByPath = new Dictionary<string, CardInfo>();
            foreach (string BookCardPath in _ArrayBookCardPath)
            {
                CardInfo BookCard;
                if (DicBookCardByPath.TryGetValue(BookCardPath, out BookCard))
                {
                    ++BookCard.QuantityOwned;
                }
                else
                {
                    Card LoadedCard = Card.LoadCard(BookCardPath, ChapterMap.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                    DicBookCardByPath.Add(BookCardPath, new CardInfo(LoadedCard, 1));
                }
            }

            CardBook NewBook = new CardBook(_PlayerName);
            foreach (CardInfo BookCard in DicBookCardByPath.Values)
            {
                NewBook.AddCard(BookCard);
            }

            return NewBook;
        }

        public override MapScript CopyScript()
        {
            return new AddPlayerTrigger(ChapterMap);
        }

        #region Properties

        [Category("Player")]
        [Description("Name shown for the player during the chapter and on the results screen.")]
        [DefaultValue("")]
        public string PlayerName
        {
            get
            {
                return _PlayerName;
            }
            set
            {
                _PlayerName = value;
            }
        }

        [Category("Player")]
        [Description("Character the player uses, relative to Content/Sorcerer Street/Characters without extension, for example Saga/Rilara.")]
        [DefaultValue("")]
        public string CharacterPath
        {
            get
            {
                return _CharacterPath;
            }
            set
            {
                _CharacterPath = value;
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

#if !WINDOWS_UAP
        [Editor(typeof(DeckSelector), typeof(UITypeEditor))]
#endif
        [DisplayName("Book")]
        [Category("Player")]
        [Description("Cards of the player's book, one entry per copy.")]
        public string[] ArrayBookCardPath
        {
            get
            {
                return _ArrayBookCardPath;
            }
            set
            {
                _ArrayBookCardPath = value;
            }
        }

        #endregion
    }
}
