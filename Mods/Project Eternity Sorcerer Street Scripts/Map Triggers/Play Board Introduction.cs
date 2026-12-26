using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class PlayBoardIntroductionTrigger : BattleTrigger
    {
        private const int EndedOutput = 0;

        private readonly SorcererStreetMap IntroducedMap;
        private string _SceneFile;
        private SorcererStreetCinematicScreen PlayingIntroduction;

        public PlayBoardIntroductionTrigger(SorcererStreetMap Map)
            : base(Map, 180, 70, "Play Board Introduction", new string[] { "Play" }, new string[] { "Ended" })
        {
            IntroducedMap = Map;
            _SceneFile = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_SceneFile);
        }

        public override void Load(BinaryReader BR)
        {
            _SceneFile = BR.ReadString();
        }

        public override void Update(int Index)
        {
            if (IntroducedMap.CanPlayOpeningCinematic())
            {
                PlayingIntroduction = IntroducedMap.PlayBoardIntroduction(_SceneFile);
                PlayingIntroduction.SceneEnded += OnSceneEnded;
            }
        }

        private void OnSceneEnded(object sender, EventArgs e)
        {
            PlayingIntroduction.SceneEnded -= OnSceneEnded;
            PlayingIntroduction = null;
            IntroducedMap.ExecuteFollowingScripts(this, EndedOutput);
        }

        public override MapScript CopyScript()
        {
            return new PlayBoardIntroductionTrigger(IntroducedMap);
        }

        #region Properties

        [Category("Cinematic")]
        [Description("Scene filename including .pes, relative to Content/Scenes/Sorcerer Street. Its cameras film the board of the match. One unit of the scene is one square.")]
        [DefaultValue("")]
        public string SceneFile
        {
            get
            {
                return _SceneFile;
            }
            set
            {
                _SceneFile = value;
            }
        }

        #endregion
    }
}
