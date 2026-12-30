using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A conversation that makes people think better of the speaker for a while, or worse when it goes badly.
    /// </summary>
    public sealed class MakeImpressionEffect : ActionEffect
    {
        public const string MakeImpressionEffectName = "Make Impression";
        public const string ActionName = "Make an Impression";

        private string _Skill = "Diplomacy";
        private double _Minutes = 1d;
        private int _Audience = 1;
        private double _Hours = 1d;
        private string _PleasedLines = string.Empty;
        private string _OffendedLines = string.Empty;
        private string _NeededFeat = string.Empty;

        public MakeImpressionEffect()
            : base(MakeImpressionEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Skill);
            BW.Write(_Minutes);
            BW.Write(_Audience);
            BW.Write(_Hours);
            BW.Write(_PleasedLines);
            BW.Write(_OffendedLines);
            BW.Write(_NeededFeat);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            MakeImpressionEffect LoadedEffect = new MakeImpressionEffect();
            LoadedEffect._Skill = BR.ReadString();
            LoadedEffect._Minutes = BR.ReadDouble();
            LoadedEffect._Audience = BR.ReadInt32();
            LoadedEffect._Hours = BR.ReadDouble();
            LoadedEffect._PleasedLines = BR.ReadString();
            LoadedEffect._OffendedLines = BR.ReadString();
            LoadedEffect._NeededFeat = BR.ReadString();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        // Someone who just made up their mind about the speaker doesn't change it before a while.
        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Speaker = Params.ActivationContext.User;
            PlayerCharacter Listener = Params.ActivationContext.Target;
            return (_NeededFeat.Length == 0 || Speaker.HasFeat(_NeededFeat)) && Conversation.CanBegin(Speaker, Listener) && !ImpressionRules.IsMadeUp(Speaker, Listener) && AttitudeRules.GetAttitude(Listener, Speaker) != Attitudes.Helpful;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Speaker = Params.ActivationContext.User;
            Conversation Talk = new Conversation(Speaker, Params.ActivationContext.Target);
            int TimePercent = Speaker.SocialTraining.GetTimePercent(ActionName, SocialCheck.GetSkill(Speaker, Talk.Listener, ActionName, _Skill));
            double Seconds = ConversationTime.GetSeconds(_Minutes, TimePercent);
            ConversationOrder.Give(ActionToExecute.Name, Talk, new MakeImpressionStep(Talk, CreateRules(Speaker), Seconds, ConversationTime.GetSeconds(_Minutes, 100)), Seconds);
        }

        public override void ActivateAutomatedAction()
        {
        }

        private ImpressionRules CreateRules(PlayerCharacter Speaker)
        {
            return new ImpressionRules(_Skill, Speaker.SocialTraining.GetAudience(Speaker, ActionName, _Audience), _Hours, _PleasedLines, _OffendedLines);
        }

        #region Properties

        [Category("Impression")]
        [Description("The skill of the check against the Will DC of each listener.")]
        [DefaultValue("Diplomacy")]
        public string Skill
        {
            get
            {
                return _Skill;
            }

            set
            {
                _Skill = value;
            }
        }

        [Category("Impression")]
        [Description("How many minutes of the world the conversation takes.")]
        [DefaultValue(1d)]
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

        [Category("Impression")]
        [Description("How many people the speaker wins over at once, the one in front of them included. A feat can raise it.")]
        [DefaultValue(1)]
        public int Audience
        {
            get
            {
                return _Audience;
            }

            set
            {
                _Audience = value;
            }
        }

        [Category("Impression")]
        [Description("How many hours the listeners keep their new attitude. They remember it a little afterwards, in their friendship.")]
        [DefaultValue(1d)]
        public double Hours
        {
            get
            {
                return _Hours;
            }

            set
            {
                _Hours = value;
            }
        }

        [Category("Answers")]
        [Description("What someone won over answers, one of the lines separated by |. Empty for nothing.")]
        [DefaultValue("")]
        public string PleasedLines
        {
            get
            {
                return _PleasedLines;
            }

            set
            {
                _PleasedLines = value;
            }
        }

        [Category("Answers")]
        [Description("What someone answers after a critical failure, one of the lines separated by |. Empty for nothing.")]
        [DefaultValue("")]
        public string OffendedLines
        {
            get
            {
                return _OffendedLines;
            }

            set
            {
                _OffendedLines = value;
            }
        }

        [Category("Impression")]
        [Description("The path of the feat the speaker must have, under Life Sim/Feats. Empty for an action everyone has.")]
        [DefaultValue("")]
        public string NeededFeat
        {
            get
            {
                return _NeededFeat;
            }

            set
            {
                _NeededFeat = value;
            }
        }

        #endregion
    }
}
