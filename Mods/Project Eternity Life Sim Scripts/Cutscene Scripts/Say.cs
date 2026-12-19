using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A character's line in a speech bubble. Said fires when the bubble's time is up, so lines chain into a conversation.
    // Nobody to speak fires at once when the speaker is not loaded.
    public class ScriptWorldSay : WorldCutsceneScript
    {
        public enum Speakers { EventCharacter, SpecificPerson }

        private Speakers _Speaker;
        private string _PersonKey;
        private string _Text;
        private int _Seconds;
        private double RemainingSeconds;

        public ScriptWorldSay()
            : this(null)
        {
        }

        public ScriptWorldSay(WorldLogic Logic)
            : base(Logic, 150, 70, "World Say", new string[] { "Say" }, new string[] { "Said", "Nobody to speak" })
        {
            _Speaker = Speakers.EventCharacter;
            _PersonKey = string.Empty;
            _Text = string.Empty;
            _Seconds = 4;
        }

        public override void ExecuteTrigger(int Index)
        {
            PlayerCharacter SpeakingPerson = Logic.CutsceneCharacter;
            if (_Speaker == Speakers.SpecificPerson)
            {
                SpeakingPerson = Logic.FindLoadedPerson(new WorldPersonReference(_PersonKey, string.Empty));
            }
            if (SpeakingPerson == null)
            {
                IsEnded = true;
                ExecuteEvent(this, 1);
                return;
            }
            SpeechBubbles.Say(SpeakingPerson, _Text, _Seconds);
            RemainingSeconds = _Seconds;
            IsActive = true;
            IsEnded = false;
        }

        public override void Update(GameTime gameTime)
        {
            RemainingSeconds -= gameTime.ElapsedGameTime.TotalSeconds;
            if (RemainingSeconds <= 0d)
            {
                IsEnded = true;
                ExecuteEvent(this, 0);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void Load(BinaryReader BR)
        {
            _Speaker = Enum.GetValues<Speakers>()[BR.ReadByte()];
            _PersonKey = BR.ReadString();
            _Text = BR.ReadString();
            _Seconds = BR.ReadInt32();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_Speaker));
            BW.Write(_PersonKey);
            BW.Write(_Text);
            BW.Write(_Seconds);
        }

        protected override CutsceneScript DoCopyScript()
        {
            return new ScriptWorldSay(Logic);
        }

        #region Properties

        [CategoryAttribute("Speaker"),
        DescriptionAttribute("Who speaks: the character who set off the event that started the cutscene, or the person named below."),
        DefaultValueAttribute(Speakers.EventCharacter)]
        public Speakers Speaker
        {
            get
            {
                return _Speaker;
            }
            set
            {
                _Speaker = value;
            }
        }

        [CategoryAttribute("Speaker"),
        DescriptionAttribute("The person who speaks when Speaker is SpecificPerson: town/<id> for a town person or character/<save id> for a saved character."),
        DefaultValueAttribute("")]
        public string PersonKey
        {
            get
            {
                return _PersonKey;
            }
            set
            {
                _PersonKey = value;
            }
        }

        [CategoryAttribute("Bubble"),
        DescriptionAttribute("The line shown in the bubble."),
        DefaultValueAttribute("")]
        public string Text
        {
            get
            {
                return _Text;
            }
            set
            {
                _Text = value;
            }
        }

        [CategoryAttribute("Bubble"),
        DescriptionAttribute("How many seconds the bubble stays before Said fires."),
        DefaultValueAttribute(4)]
        public int Seconds
        {
            get
            {
                return _Seconds;
            }
            set
            {
                _Seconds = value;
            }
        }

        #endregion
    }
}
