using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Adds copies of a card to the collection of the sorcerer who set off the event. Continues through Refused when no sorcerer of a player did or when no
    // card is set. A test run in the world editor continues through Given without giving it.
    public class GiveCardTrigger : WorldTrigger
    {
        private const int GivenOutput = 0;
        private const int RefusedOutput = 1;

        private string _Card;
        private int _Quantity;

        public GiveCardTrigger(WorldLogic Logic)
            : base(Logic, "Give card", new string[] { "Run" }, new string[] { "Given", "Refused" })
        {
            _Card = string.Empty;
            _Quantity = 1;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Card);
            BW.Write(_Quantity);
        }

        public override void Load(BinaryReader BR)
        {
            _Card = BR.ReadString();
            _Quantity = BR.ReadInt32();
        }

        public override void Update(int Index)
        {
            Sorcerer ReceivingSorcerer = PlayingSorcerers.GetSorcerer(Logic.EventCharacter);
            if (ReceivingSorcerer == null)
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "No sorcerer of a player set this off.");
                return;
            }

            if (_Card == string.Empty)
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "No card is set.");
                return;
            }

            if (!Logic.IsTesting())
            {
                ReceivingSorcerer.ReceiveCard(_Card, _Quantity);
                SaveEventCharacter();
            }

            Logic.ExecuteFollowingScripts(this, GivenOutput);
        }

        // The collection was just saved, and the body remembers what gave the card. A game closed before the next save of the body would give the card again.
        private void SaveEventCharacter()
        {
            foreach (PlayerOverseer LocalPlayer in Logic.Manager.ListLocalPlayer)
            {
                if (LocalPlayer.Session.Controlled == Logic.EventCharacter)
                {
                    LocalPlayer.UpdateCharacterSave(true, false);
                }
            }
        }

        public override MapScript CopyScript()
        {
            GiveCardTrigger NewTrigger = new GiveCardTrigger(Logic);
            NewTrigger._Card = _Card;
            NewTrigger._Quantity = _Quantity;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Card"),
        DescriptionAttribute("The card to give, relative to Content/Sorcerer Street without its extension, such as Creature Cards/Saga/Air/Griffon."),
        DefaultValueAttribute("")]
        public string Card
        {
            get
            {
                return _Card;
            }
            set
            {
                _Card = value;
            }
        }

        [CategoryAttribute("Card"),
        DescriptionAttribute("How many copies the sorcerer gets."),
        DefaultValueAttribute(1)]
        public int Quantity
        {
            get
            {
                return _Quantity;
            }
            set
            {
                _Quantity = value;
            }
        }

        #endregion
    }
}
