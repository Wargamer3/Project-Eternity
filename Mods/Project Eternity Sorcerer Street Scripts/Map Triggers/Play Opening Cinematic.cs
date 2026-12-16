using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class PlayOpeningCinematicTrigger : BattleTrigger
    {
        private readonly SorcererStreetMap CinematicMap;
        private string _SceneFile = "";

        public PlayOpeningCinematicTrigger(SorcererStreetMap Map)
            : base(Map, 180, 70, "Play Opening Cinematic", new string[] { "Play" }, Array.Empty<string>())
        {
            CinematicMap = Map;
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
            if (!string.IsNullOrEmpty(_SceneFile))
            {
                CinematicMap.PlayOpeningCinematic(_SceneFile);
            }
        }

        public override MapScript CopyScript()
        {
            return new PlayOpeningCinematicTrigger(CinematicMap);
        }

        #region Properties

        [Category("Cinematic")]
        [Description("Scene filename including .pes, relative to Content/Scenes/Sorcerer Street.")]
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
                if (_SceneFile == null)
                {
                    _SceneFile = string.Empty;
                }
            }
        }

        #endregion
    }
}
