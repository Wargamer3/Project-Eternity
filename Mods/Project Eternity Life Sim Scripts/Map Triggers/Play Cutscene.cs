using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Plays a cutscene over the running world, for sequences too long for the graph. Continues through Started at once and
    // through Ended when the cutscene finishes, with the character, area and chunk of the event that started it. Continues
    // through Refused when the world is not running or the cutscene file does not exist.
    public class PlayCutsceneTrigger : WorldTrigger
    {
        private string _CutscenePath;
        private PlayerCharacter StartingCharacter;
        private WorldArea StartingArea;
        private MapInfo StartingChunk;

        public PlayCutsceneTrigger(WorldLogic Logic)
            : base(Logic, "Play cutscene", new string[] { "Run" }, new string[] { "Started", "Ended", "Refused" })
        {
            _CutscenePath = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_CutscenePath);
        }

        public override void Load(BinaryReader BR)
        {
            _CutscenePath = BR.ReadString();
        }

        public override void Update(int Index)
        {
            string Refusal;
            if (!Logic.StartCutscene(_CutscenePath, OnCutsceneEnded, out Refusal))
            {
                Logic.ExecuteRefusedScripts(this, 2, Refusal);
                return;
            }
            StartingCharacter = Logic.EventCharacter;
            StartingArea = Logic.EventArea;
            StartingChunk = Logic.EventChunk;
            Logic.ExecuteFollowingScripts(this, 0);
        }

        void OnCutsceneEnded()
        {
            Logic.CutsceneCharacter = null;
            Logic.ExecuteFollowingScriptsFor(StartingCharacter, StartingArea, StartingChunk, this, 1);
        }

        public override MapScript CopyScript()
        {
            PlayCutsceneTrigger NewTrigger = new PlayCutsceneTrigger(Logic);
            NewTrigger._CutscenePath = _CutscenePath;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Cutscene"),
        DescriptionAttribute("The cutscene to play, as its path under Content/Cutscenes without the .pec extension."),
        DefaultValueAttribute("")]
        public string CutscenePath
        {
            get
            {
                return _CutscenePath;
            }
            set
            {
                _CutscenePath = value;
            }
        }

        #endregion
    }
}
