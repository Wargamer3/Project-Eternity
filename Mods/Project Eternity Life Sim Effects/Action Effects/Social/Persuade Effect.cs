using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A conversation to get a favor from someone. The player picks the favor among the capabilities of the Favors and Topics folders.
    /// </summary>
    public sealed class PersuadeEffect : ActionEffect
    {
        public const string PersuadeEffectName = "Persuade";

        private Persuasions _Persuasion = Persuasions.Request;
        private double _Minutes = .1d;
        private string _AgreeingLines = string.Empty;
        private string _RefusingLines = string.Empty;

        public PersuadeEffect()
            : base(PersuadeEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_Persuasion));
            BW.Write(_Minutes);
            BW.Write(_AgreeingLines);
            BW.Write(_RefusingLines);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            PersuadeEffect LoadedEffect = new PersuadeEffect();
            LoadedEffect._Persuasion = Enum.GetValues<Persuasions>()[BR.ReadByte()];
            LoadedEffect._Minutes = BR.ReadDouble();
            LoadedEffect._AgreeingLines = BR.ReadString();
            LoadedEffect._RefusingLines = BR.ReadString();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Speaker = Params.ActivationContext.User;
            PlayerCharacter Listener = Params.ActivationContext.Target;
            return Conversation.CanBegin(Speaker, Listener) && WouldHear(Speaker, Listener) && GetFavors(Speaker, Listener).Count > 0;
        }

        // Whether the listener would let the speaker finish.
        private bool WouldHear(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            switch (_Persuasion)
            {
                case Persuasions.Request:
                    return RequestRules.WouldHear(Speaker, Listener);

                case Persuasions.Coerce:
                    return CoercionRules.WouldHear(Speaker, Listener);

                default:
                    return LieRules.WouldHear(Speaker, Listener);
            }
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            PlaySession Session = Params.ActivationContext.Session;
            PlayerCharacter Speaker = Params.ActivationContext.User;
            PlayerCharacter Listener = Params.ActivationContext.Target;
            PlayerOverseer Player = Params.User;
            NavMapGameManager MapManager = Params.RootMapContainer;
            List<ActionPanel> ListChoice = new List<ActionPanel>();
            foreach (CharacterCapability Favor in GetFavors(Speaker, Listener))
            {
                PersuasionStep Words = CreateWords(Speaker, Listener, Favor);
                ListChoice.Add(new ActionPanelFavorChoice(Player, MapManager, Player.ActionHolder, ActionToExecute.Name, Favor, Words));
            }

            Player.ActionHolder.AddToPanelListAndSelect(new ActionPanelExplorationChoice(Player, MapManager, Player.ActionHolder, ActionToExecute.Name + ": what do you want from " + Listener.Name + "?",
                ListChoice));
        }

        public override void ActivateAutomatedAction()
        {
        }

        private PersuasionStep CreateWords(PlayerCharacter Speaker, PlayerCharacter Listener, CharacterCapability Favor)
        {
            string ActionName = _Persuasion.ToString();
            int TimePercent = Speaker.SocialTraining.GetTimePercent(ActionName, string.Empty);
            return new PersuasionStep(new Conversation(Speaker, Listener), _Persuasion, Favor, ConversationTime.GetSeconds(_Minutes, TimePercent), _AgreeingLines, _RefusingLines);
        }

        // What the listener could do for the speaker now.
        private static List<CharacterCapability> GetFavors(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            List<CharacterCapability> ListFavor = new List<CharacterCapability>();
            AddFavors(LifeSimCharacterParams.ListFavorCapability, Speaker, Listener, ListFavor);
            AddFavors(LifeSimCharacterParams.ListTopicCapability, Speaker, Listener, ListFavor);
            return ListFavor;
        }

        private static void AddFavors(List<CharacterCapability> ListKnownFavor, PlayerCharacter Speaker, PlayerCharacter Listener, List<CharacterCapability> ListFavor)
        {
            foreach (CharacterCapability KnownFavor in ListKnownFavor)
            {
                FavorEffect.Prepare(KnownFavor, Speaker, Listener);
                if (KnownFavor.ListActionEffect[0].CanActivate(KnownFavor))
                {
                    ListFavor.Add(KnownFavor);
                }
            }
        }

        #region Properties

        [Category("Persuasion")]
        [Description("How the speaker gets the favor: by asking a friend, by threatening someone, or by telling them a lie.")]
        [DefaultValue(Persuasions.Request)]
        public Persuasions Persuasion
        {
            get
            {
                return _Persuasion;
            }

            set
            {
                _Persuasion = value;
            }
        }

        [Category("Persuasion")]
        [Description("How many minutes of the world the conversation takes. A round is a tenth of a minute.")]
        [DefaultValue(.1d)]
        public double Minutes
        {
            get
            {
                return _Minutes;
            }

            set
            {
                _Minutes = value;
            }
        }

        [Category("Answers")]
        [Description("What someone who goes along with it answers, one of the lines separated by |. Empty for nothing.")]
        [DefaultValue("")]
        public string AgreeingLines
        {
            get
            {
                return _AgreeingLines;
            }

            set
            {
                _AgreeingLines = value;
            }
        }

        [Category("Answers")]
        [Description("What someone who refuses answers, one of the lines separated by |. Empty for nothing.")]
        [DefaultValue("")]
        public string RefusingLines
        {
            get
            {
                return _RefusingLines;
            }

            set
            {
                _RefusingLines = value;
            }
        }

        #endregion
    }
}
