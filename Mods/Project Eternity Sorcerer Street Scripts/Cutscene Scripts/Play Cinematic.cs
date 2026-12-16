using System;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ScriptPlaySorcererStreetCinematic : SorcererStreetMapCutsceneScriptHolder.SorcererStreetMapScript
    {
        private string _SceneFile = "";
        private SorcererStreetCinematicScreen ActiveScene;

        public string PendingSignal
        {
            get
            {
                if (ActiveScene != null)
                {
                    return ActiveScene.PendingSignal;
                }

                return string.Empty;
            }
        }

        public ScriptPlaySorcererStreetCinematic(SorcererStreetMap Map)
            : base(Map, 180, 90, "Play Sorcerer Street Cinematic", new[] { "Play", "Complete signal" }, new[] { "Signal requested", "Finished" })
        {
        }

        public override void ExecuteTrigger(int Index)
        {
            if (Index == 1)
            {
                if (ActiveScene != null)
                {
                    ActiveScene.CompleteSignal(ActiveScene.PendingSignal);
                }

                return;
            }

            if (ActiveScene == null)
            {
                string ScenePath = ContentPaths.GetReadPath(Path.Combine("Content/Scenes/Sorcerer Street", _SceneFile));
                ActiveScene = new SorcererStreetCinematicScreen(ScenePath, Map.GetStoryPlayer());
                ActiveScene.SignalRequested += OnSignalRequested;
                ActiveScene.SceneEnded += OnSceneEnded;
                IsActive = true;
                IsEnded = false;
                Owner.PushScreen(ActiveScene);
            }
        }

        private void OnSignalRequested(object sender, EventArgs e)
        {
            ExecuteEvent(this, 0);
        }

        private void OnSceneEnded(object sender, EventArgs e)
        {
            ActiveScene.SignalRequested -= OnSignalRequested;
            ActiveScene.SceneEnded -= OnSceneEnded;
            ActiveScene = null;
            IsEnded = true;
            ExecuteEvent(this, 1);
        }

        public override void Update(GameTime GameTime)
        {
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void Load(BinaryReader BR)
        {
            _SceneFile = BR.ReadString();
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_SceneFile);
        }

        protected override CutsceneScript DoCopyScript()
        {
            return new ScriptPlaySorcererStreetCinematic(Map);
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
            }
        }

        #endregion
    }
}
