using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Plays a scene of the Scene Workbench in the world for the player who set off the event, with the people the scene finds there. Continues through
    // Started when it begins and through Ended when it finishes or is skipped, for the same character. Continues through Refused, without counting as
    // played, when the player is in a menu or someone the scene needs is away or busy, and through Already played when the character watched it before.
    public class PlaySceneTrigger : WorldTrigger
    {
        private const int AlreadyPlayedOutput = 3;

        private string _Scene;
        private WorldLogic.SceneOrigins _Origin;
        private bool _Repeats;

        public PlaySceneTrigger(WorldLogic Logic)
            : base(Logic, "Play scene", new string[] { "Run" }, new string[] { "Started", "Ended", "Refused", "Already played" })
        {
            _Scene = string.Empty;
            _Origin = WorldLogic.SceneOrigins.Building;
            _Repeats = false;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Scene);
            BW.Write(System.Convert.ToByte(_Origin));
            BW.Write(_Repeats);
        }

        public override void Load(BinaryReader BR)
        {
            _Scene = BR.ReadString();
            _Origin = System.Enum.GetValues<WorldLogic.SceneOrigins>()[BR.ReadByte()];
            _Repeats = BR.ReadBoolean();
        }

        public override void Update(int Index)
        {
            if (!_Repeats && Logic.IsEventFromPlayer() && Logic.EventCharacter.Story.ListPlayedScene.Contains(_Scene))
            {
                Logic.ExecuteFollowingScripts(this, AlreadyPlayedOutput);
                return;
            }

            string Refusal;
            if (!Logic.OpenScene(new LogicSceneRun(Logic, this, _Scene), _Origin, out Refusal))
            {
                Logic.ExecuteRefusedScripts(this, LogicSceneRun.RefusedOutput, Refusal);
            }
        }

        public override MapScript CopyScript()
        {
            PlaySceneTrigger NewTrigger = new PlaySceneTrigger(Logic);
            NewTrigger._Scene = _Scene;
            NewTrigger._Origin = _Origin;
            NewTrigger._Repeats = _Repeats;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Scene"),
        DescriptionAttribute("The scene to play, among those under Content/Scenes/Life Sim.")]
        public LogicListedName Scene
        {
            get
            {
                return new LogicListedName(LogicListedName.Sources.Scene, _Scene);
            }
            set
            {
                _Scene = value.Name;
            }
        }

        [CategoryAttribute("Scene"),
        DescriptionAttribute("What the scene counts its positions from: the building the player stands in, or the middle of the area that set off the event."),
        DefaultValueAttribute(WorldLogic.SceneOrigins.Building)]
        public WorldLogic.SceneOrigins Origin
        {
            get
            {
                return _Origin;
            }
            set
            {
                _Origin = value;
            }
        }

        [CategoryAttribute("Scene"),
        DescriptionAttribute("Whether a character who watched the scene watches it again. Otherwise it plays once for each player's character."),
        DefaultValueAttribute(false)]
        public bool Repeats
        {
            get
            {
                return _Repeats;
            }
            set
            {
                _Repeats = value;
            }
        }

        #endregion
    }
}
