using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds a line to the action log of the character who set off the event.
    public class ShowMessageTrigger : WorldTrigger
    {
        private string _Text;

        public ShowMessageTrigger(WorldLogic Logic)
            : base(Logic, "Message", new string[] { "Run" }, new string[] { "Done" })
        {
            _Text = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Text);
        }

        public override void Load(BinaryReader BR)
        {
            _Text = BR.ReadString();
        }

        public override void Update(int Index)
        {
            Logic.AddMessage(_Text);
            Logic.ExecuteFollowingScripts(this, 0);
        }

        public override MapScript CopyScript()
        {
            ShowMessageTrigger NewTrigger = new ShowMessageTrigger(Logic);
            NewTrigger._Text = _Text;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Message"),
        DescriptionAttribute("The line added to the character's action log."),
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

        #endregion
    }
}
