using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Gives a creature to the sorcerer who set off the event. The first one of its kind becomes a favorite and continues through Favorite. The next ones are
    // common cards and continue through Common card, until the sorcerer has as many as they can use: the favorite then earns a point instead, the journal tells it, and
    // nothing follows. The favorite can walk with the sorcerer when the node tells what it is in the world. Continues through Refused when no sorcerer of a player set it
    // off or when no creature is set. A test run in the world editor gives nothing and continues the same way.
    public class CaptureCreatureTrigger : WorldTrigger
    {
        private const int FavoriteOutput = 0;
        private const int CommonCardOutput = 1;
        private const int RefusedOutput = 2;

        private string _Creature;
        private string _WorldCreature;
        private string _Look;

        public CaptureCreatureTrigger(WorldLogic Logic)
            : base(Logic, "Capture creature", new string[] { "Run" }, new string[] { "Favorite", "Common card", "Refused" })
        {
            _Creature = string.Empty;
            _WorldCreature = string.Empty;
            _Look = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Creature);
            BW.Write(_WorldCreature);
            BW.Write(_Look);
        }

        public override void Load(BinaryReader BR)
        {
            _Creature = BR.ReadString();
            _WorldCreature = BR.ReadString();
            _Look = BR.ReadString();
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
            bool IsSpare = false;
            if (CapturingSorcerer.HasFavorite(_Creature))
            {
                CapturedOutput = CommonCardOutput;
                IsSpare = CapturingSorcerer.HasEnoughCopies(_Creature);
            }

            if (!Logic.IsTesting())
            {
                CapturingSorcerer.CaptureCreature(_Creature, _WorldCreature, _Look);
                SaveEventCharacter();
            }

            if (!IsSpare)
            {
                Logic.ExecuteFollowingScripts(this, CapturedOutput);
            }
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
            NewTrigger._WorldCreature = _WorldCreature;
            NewTrigger._Look = _Look;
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

        [CategoryAttribute("World"),
        DescriptionAttribute("What it is in the world, relative to Content/Life Sim/Bestiary without its extension, such as Pathfinder 2e/Griffon. Empty for one that never walks there."),
        DefaultValueAttribute("")]
        public string WorldCreature
        {
            get
            {
                return _WorldCreature;
            }
            set
            {
                _WorldCreature = value;
            }
        }

        [CategoryAttribute("World"),
        DescriptionAttribute("The model it wears in the world instead of its own, relative to Content/Life Sim/Characters/Models with its extension. Empty for its own."),
        DefaultValueAttribute("")]
        public string Look
        {
            get
            {
                return _Look;
            }
            set
            {
                _Look = value;
            }
        }

        #endregion
    }
}
