using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Gives a creature to the sorcerer who set off the event. The first one of its kind becomes a favorite and continues through Favorite. The next ones are
    // common cards and continue through Common card. Continues through Refused when no sorcerer of a player set it off or when no creature is set. A test run in
    // the world editor gives nothing and continues the same way.
    public class CaptureCreatureTrigger : WorldTrigger
    {
        private const int FavoriteOutput = 0;
        private const int CommonCardOutput = 1;
        private const int RefusedOutput = 2;

        private string _Creature;

        public CaptureCreatureTrigger(WorldLogic Logic)
            : base(Logic, "Capture creature", new string[] { "Run" }, new string[] { "Favorite", "Common card", "Refused" })
        {
            _Creature = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Creature);
        }

        public override void Load(BinaryReader BR)
        {
            _Creature = BR.ReadString();
        }

        public override void Update(int Index)
        {
            Sorcerer CapturingSorcerer = PlayingSorcerers.GetSorcerer(Logic.EventCharacter);
            if (CapturingSorcerer == null)
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "No sorcerer of a player set this off.");
                return;
            }

            if (_Creature == string.Empty)
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "No creature is set.");
                return;
            }

            int CapturedOutput = FavoriteOutput;
            if (CapturingSorcerer.HasFavorite(_Creature))
            {
                CapturedOutput = CommonCardOutput;
            }

            if (!Logic.IsTesting())
            {
                CapturingSorcerer.CaptureCreature(_Creature);
                SaveEventCharacter();
            }

            Logic.ExecuteFollowingScripts(this, CapturedOutput);
        }

        // The creature was just saved, and the body remembers what gave it. A game closed before the next save of the body would give it again.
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
            CaptureCreatureTrigger NewTrigger = new CaptureCreatureTrigger(Logic);
            NewTrigger._Creature = _Creature;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The card of the creature, relative to Content/Sorcerer Street/Creature Cards without its extension, such as Saga/Air/Griffon."),
        DefaultValueAttribute("")]
        public string Creature
        {
            get
            {
                return _Creature;
            }
            set
            {
                _Creature = value;
            }
        }

        #endregion
    }
}
