using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.AnimationScreen;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Shows a dialogue box over the board, one page after the other, then the game continues.
    /// The speaker does not need to be a player, so a chapter can give a narrator's explanations.
    /// Linking Shown to another dialogue's Mark As Shown makes two dialogues share one showing.
    /// </summary>
    public sealed class ShowDialogueTrigger : BattleTrigger
    {
        private const int ShowInput = 0;
        private const int MarkAsShownInput = 1;
        private const int ShownOutput = 0;

        private readonly SorcererStreetMap DialogueMap;

        private string _SpeakerName;
        private bool _OncePerMatch;
        private MapDialoguePage[] _ArrayPage;
        private bool Shown;

        public ShowDialogueTrigger(SorcererStreetMap Map)
            : base(Map, 140, 70, "Show Dialogue", new string[] { "Show", "Mark As Shown" }, new string[] { "Shown" })
        {
            DialogueMap = Map;

            _SpeakerName = string.Empty;
            _OncePerMatch = true;
            _ArrayPage = Array.Empty<MapDialoguePage>();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_SpeakerName);
            BW.Write(_OncePerMatch);
            BW.Write(_ArrayPage.Length);
            foreach (MapDialoguePage ActivePage in _ArrayPage)
            {
                ActivePage.Write(BW);
            }
        }

        public override void Load(BinaryReader BR)
        {
            _SpeakerName = BR.ReadString();
            _OncePerMatch = BR.ReadBoolean();
            _ArrayPage = new MapDialoguePage[BR.ReadInt32()];
            for (int P = 0; P < _ArrayPage.Length; ++P)
            {
                _ArrayPage[P] = new MapDialoguePage(BR);
            }
        }

        public override void Update(int Index)
        {
            switch (Index)
            {
                case ShowInput:
                    ShowDialogue();
                    return;

                case MarkAsShownInput:
                    Shown = true;
                    return;
            }
        }

        private void ShowDialogue()
        {
            if (_ArrayPage.Length == 0 || (_OncePerMatch && Shown) || !ActionPanelDialogPhase.CanShowQuotes(DialogueMap))
            {
                return;
            }

            Shown = true;
            List<CharacterQuote> ListPage = new List<CharacterQuote>();
            foreach (MapDialoguePage ActivePage in _ArrayPage)
            {
                ListPage.Add(ActivePage.GetQuote());
            }

            DialogueMap.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelDialogPhase(DialogueMap, _SpeakerName, ListPage));
            DialogueMap.ExecuteFollowingScripts(this, ShownOutput);
        }

        public override MapScript CopyScript()
        {
            return new ShowDialogueTrigger(DialogueMap);
        }

        #region Properties

        [Category("Dialogue")]
        [Description("Name shown above the text.")]
        [DefaultValue("")]
        public string SpeakerName
        {
            get
            {
                return _SpeakerName;
            }
            set
            {
                _SpeakerName = value;
            }
        }

        [Category("Dialogue")]
        [Description("Shows the dialogue the first time the trigger runs in a match, and not again. Mark As Shown also counts as that first time.")]
        [DefaultValue(true)]
        public bool OncePerMatch
        {
            get
            {
                return _OncePerMatch;
            }
            set
            {
                _OncePerMatch = value;
            }
        }

        [DisplayName("Pages")]
        [Category("Dialogue")]
        [Description("Pages shown in order. The player confirms each page.")]
        public MapDialoguePage[] ArrayPage
        {
            get
            {
                return _ArrayPage;
            }
            set
            {
                _ArrayPage = value;
            }
        }

        #endregion
    }
}
