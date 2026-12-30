using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The user looks someone over for a while and guesses who they are: their work, their home, their faith and where they come from.
    /// </summary>
    public sealed class ReadPersonEffect : ActionEffect
    {
        public const string ReadPersonEffectName = "Read Person";
        public const string ActionName = "Read Person";

        private string _Skill = "Society";
        private int _Difficulty = 30;
        private double _Minutes = 1d;
        private string _NeededFeat = string.Empty;

        public ReadPersonEffect()
            : base(ReadPersonEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Skill);
            BW.Write(_Difficulty);
            BW.Write(_Minutes);
            BW.Write(_NeededFeat);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            ReadPersonEffect LoadedEffect = new ReadPersonEffect();
            LoadedEffect._Skill = BR.ReadString();
            LoadedEffect._Difficulty = BR.ReadInt32();
            LoadedEffect._Minutes = BR.ReadDouble();
            LoadedEffect._NeededFeat = BR.ReadString();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        // Only someone the user has not looked over before.
        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            PlayerCharacter User = Params.ActivationContext.User;
            PlayerCharacter Person = Params.ActivationContext.Target;
            return (_NeededFeat.Length == 0 || User.HasFeat(_NeededFeat)) && Conversation.CanBegin(User, Person) && WorkSchedule.GetPerson(Person) != null
                && !User.Combat.RememberedCreatures.Remembers(ActionName, Person, User.SimHour);
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            Conversation Talk = new Conversation(Params.ActivationContext.User, Params.ActivationContext.Target);
            double Seconds = ConversationTime.GetSeconds(_Minutes, 100);
            ConversationOrder.Give(ActionToExecute.Name, Talk, new ReadPersonStep(Talk, _Skill, _Difficulty, Seconds), Seconds);
        }

        public override void ActivateAutomatedAction()
        {
        }

        #region Properties

        [Category("Reading")]
        [Description("The skill of the check.")]
        [DefaultValue("Society")]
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

        [Category("Reading")]
        [Description("The DC of the check. The user has a +1 circumstance bonus for talking with the person meanwhile.")]
        [DefaultValue(30)]
        public int Difficulty
        {
            get
            {
                return _Difficulty;
            }

            set
            {
                _Difficulty = value;
            }
        }

        [Category("Reading")]
        [Description("How many minutes of the world it takes.")]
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

        [Category("Reading")]
        [Description("The path of the feat the user must have, under Life Sim/Feats. Empty for an action everyone has.")]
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
