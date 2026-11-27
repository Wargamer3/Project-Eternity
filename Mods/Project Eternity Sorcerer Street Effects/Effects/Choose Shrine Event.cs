using System;
using System.IO;
using System.ComponentModel;
#if !WINDOWS_UAP
using System.Drawing.Design;
using System.Windows.Forms.Design;
using ProjectEternity.Core.Editor;
#endif
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Draws different shrine events from a list and lets the player choose the one that happens.
    public sealed class ChooseShrineEventEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Choose Shrine Event";

        private string _Prompt = string.Empty;
        private string[] _ArrayEventPath;
        private int _ChoiceCount = 7;

#if !WINDOWS_UAP
        public sealed class EventSelector : UITypeEditor
        {
            public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            {
                return UITypeEditorEditStyle.Modal;
            }

            public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
            {
                IWindowsFormsEditorService EditorService = (IWindowsFormsEditorService)provider.GetService(typeof(IWindowsFormsEditorService));
                if (EditorService == null)
                {
                    return value;
                }

                List<string> ListSelectedItem = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetShrineEvents);
                if (ListSelectedItem == null)
                {
                    return value;
                }

                List<string> ListEventPath = new List<string>(ListSelectedItem.Count);
                foreach (string SelectedItem in ListSelectedItem)
                {
                    if (SelectedItem != null)
                    {
                        ListEventPath.Add(SelectedItem.Substring(ShrineEvent.FolderPath.Length, SelectedItem.Length - ShrineEvent.FolderPath.Length - ShrineEvent.FileExtension.Length));
                    }
                }
                return ListEventPath.ToArray();
            }
        }
#endif

        private sealed class EventChoicePanel : ActionPanelSpellChoice
        {
            private readonly int ActivePlayerIndex;
            private readonly string Prompt;
            private readonly List<ShrineEvent> ListOption;
            private readonly int AIChoiceIndex;

            public EventChoicePanel(SorcererStreetMap Map, int ActivePlayerIndex, string Prompt, List<ShrineEvent> ListOption)
                : base(Map, Map.ListPlayer[ActivePlayerIndex], Prompt, ListOption.Count, false)
            {
                this.ActivePlayerIndex = ActivePlayerIndex;
                this.Prompt = Prompt;
                this.ListOption = ListOption;
                Player ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
                _ActiveInputManager = ActivePlayer.InputManager;
                if (!ActivePlayer.IsPlayerControlled)
                {
                    AIChoiceIndex = RandomHelper.Next(ListOption.Count);
                }
            }

            protected override int GetPreferredChoiceIndex()
            {
                return AIChoiceIndex;
            }

            protected override string GetChoiceLabel(int ChoiceIndex)
            {
                return ListOption[ChoiceIndex].Name;
            }

            protected override void Choose(int ChoiceIndex)
            {
                AddToPanelListAndSelect(new ShrineEventMenu(Map, ActivePlayerIndex, ListOption[ChoiceIndex], false));
            }

            protected override ActionPanel Copy()
            {
                return new EventChoicePanel(Map, ActivePlayerIndex, Prompt, new List<ShrineEvent>(ListOption));
            }
        }

        public ChooseShrineEventEffect()
            : this(null)
        {
        }

        public ChooseShrineEventEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _ArrayEventPath = new string[0];
        }

        protected override void Load(BinaryReader BR)
        {
            _Prompt = BR.ReadString();
            int EventCount = BR.ReadInt32();
            _ArrayEventPath = new string[EventCount];
            for (int E = 0; E < EventCount; E++)
            {
                _ArrayEventPath[E] = BR.ReadString();
            }
            _ChoiceCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Prompt);
            BW.Write(_ArrayEventPath.Length);
            foreach (string EventPath in _ArrayEventPath)
            {
                BW.Write(EventPath);
            }
            BW.Write(_ChoiceCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            Player Chooser = LocalContext.SelfCreature.Owner;
            List<int> ListEventIndex = new List<int>();
            while (ListEventIndex.Count < Math.Min(_ChoiceCount, _ArrayEventPath.Length))
            {
                int EventIndex = RandomHelper.Next(_ArrayEventPath.Length);
                if (!ListEventIndex.Contains(EventIndex))
                {
                    ListEventIndex.Add(EventIndex);
                }
            }

            if (ListEventIndex.Count == 0)
            {
                return null;
            }

            List<ShrineEvent> ListOption = new List<ShrineEvent>(ListEventIndex.Count);
            foreach (int EventIndex in ListEventIndex)
            {
                ListOption.Add(Map.ShrineEventDraw.GetEvent(Map, _ArrayEventPath[EventIndex]));
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new EventChoicePanel(Map, Map.ListPlayer.IndexOf(Chooser), _Prompt, ListOption));
            return "Choose an event";
        }

        protected override BaseEffect DoCopy()
        {
            ChooseShrineEventEffect NewEffect = new ChooseShrineEventEffect(Params);
            NewEffect._Prompt = _Prompt;
            NewEffect._ArrayEventPath = new string[_ArrayEventPath.Length];
            _ArrayEventPath.CopyTo(NewEffect._ArrayEventPath, 0);
            NewEffect._ChoiceCount = _ChoiceCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChooseShrineEventEffect SourceEffect = (ChooseShrineEventEffect)Copy;
            _Prompt = SourceEffect._Prompt;
            _ArrayEventPath = new string[SourceEffect._ArrayEventPath.Length];
            SourceEffect._ArrayEventPath.CopyTo(_ArrayEventPath, 0);
            _ChoiceCount = SourceEffect._ChoiceCount;
        }

        #region Properties

        [Category("Effects")]
        [Description("The title shown above the choices.")]
        [DefaultValue("")]
        public string Prompt
        {
            get
            {
                return _Prompt;
            }
            set
            {
                _Prompt = value;
            }
        }

#if !WINDOWS_UAP
        [Editor(typeof(EventSelector), typeof(UITypeEditor))]
#endif
        [Category("Effects")]
        [Description("The shrine events the choices are drawn from. Selecting events replaces the list.")]
        public string[] ArrayEventPath
        {
            get
            {
                return _ArrayEventPath;
            }
            set
            {
                _ArrayEventPath = value;
            }
        }

        [Category("Effects")]
        [Description("How many different events the player chooses from.")]
        [DefaultValue(7)]
        public int ChoiceCount
        {
            get
            {
                return _ChoiceCount;
            }
            set
            {
                _ChoiceCount = value;
            }
        }

        #endregion
    }
}
