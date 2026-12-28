using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Shows a tournament to the sorcerer who set off the event, as when they come to the desk where Cepters sign up. The world waits under it. Continues through Refused when
    // nobody can read it, such as in a fight. A test run in the world editor opens nothing.
    public class TournamentTrigger : WorldTrigger
    {
        private const int RefusedOutput = 0;

        private string _Tournament;

        public TournamentTrigger(WorldLogic Logic)
            : base(Logic, "Tournament", new string[] { "Run" }, new string[] { "Refused" })
        {
            _Tournament = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Tournament);
        }

        public override void Load(BinaryReader BR)
        {
            _Tournament = BR.ReadString();
        }

        public override void Update(int Index)
        {
            Sorcerer Fighter = PlayingSorcerers.GetSorcerer(Logic.EventCharacter);
            PlayerOverseer FightingPlayer = EventPlayer.GetFreePlayer(Logic);
            if (Fighter == null || FightingPlayer == null || _Tournament == string.Empty)
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "No sorcerer can sign up now, or no tournament is set.");
                return;
            }

            if (!Logic.IsTesting())
            {
                TournamentRun Run = new TournamentRun(Logic.Manager, FightingPlayer, Fighter, new SorcererSimScreen.Tournament(_Tournament));
                Logic.Manager.PushScreen(new TournamentScreen(Run, FightingPlayer));
            }
        }

        public override MapScript CopyScript()
        {
            TournamentTrigger NewTrigger = new TournamentTrigger(Logic);
            NewTrigger._Tournament = _Tournament;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Tournament"),
        DescriptionAttribute("The tournament, a file of Content/Sorcerer Sim/Tournaments without its extension, such as Moulin."),
        DefaultValueAttribute("")]
        public string Tournament
        {
            get
            {
                return _Tournament;
            }
            set
            {
                _Tournament = value;
            }
        }

        #endregion
    }
}
