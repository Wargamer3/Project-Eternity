using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ShowDialogueTrigger : BattleTrigger
    {
        private const int ShowInput = 0;
        private const int MarkAsShownInput = 1;
        private const int ShownOutput = 0;

        private readonly SorcererStreetMap DialogueMap;

        private bool _OncePerMatch;
        private MapDialoguePage[] _ArrayPage;

        public ShowDialogueTrigger(SorcererStreetMap Map)
            : base(Map, 140, 70, "Show Dialogue", new string[] { "Show", "Mark As Shown" }, new string[] { "Shown" })
        {
            DialogueMap = Map;

            _OncePerMatch = true;
            _ArrayPage = Array.Empty<MapDialoguePage>();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_OncePerMatch);
            BW.Write(_ArrayPage.Length);
            foreach (MapDialoguePage ActivePage in _ArrayPage)
            {
                ActivePage.Write(BW);
            }
        }

        public override void Load(BinaryReader BR)
        {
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
                    MarkAsShown();
                    return;
            }
        }

        private void ShowDialogue()
        {
            if (_ArrayPage.Length == 0 || (_OncePerMatch && HasBeenShown()) || !ActionPanelDialogPhase.CanShowQuotes(DialogueMap))
            {
                return;
            }

            MarkAsShown();
            List<DialogPhasePage> ListPage = new List<DialogPhasePage>();
            foreach (MapDialoguePage ActivePage in _ArrayPage)
            {
                ListPage.Add(ActivePage.GetDialogPhasePage(DialogueMap));
            }

            DialogueMap.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelDialogPhase(DialogueMap, ListPage));
            DialogueMap.ExecuteFollowingScripts(this, ShownOutput);
        }

        private string GetVariableName()
        {
            return "Dialogue Shown " + DialogueMap.ListMapScript.IndexOf(this);
        }

        private bool HasBeenShown()
        {
            return DialogueMap.DicMapVariables.ContainsKey(GetVariableName());
        }

        private void MarkAsShown()
        {
            DialogueMap.DicMapVariables[GetVariableName()] = 1;
        }

        public override MapScript CopyScript()
        {
            return new ShowDialogueTrigger(DialogueMap);
        }

        #region Properties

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
