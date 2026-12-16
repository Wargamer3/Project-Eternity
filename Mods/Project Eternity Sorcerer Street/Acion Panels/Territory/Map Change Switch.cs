using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Turns the parts of the board that the map scripts ask for when a player reaches a Map Change Switch.
    /// The triggers linked to the Map Change Switch event fill the map's rotations, then the panel plays the original sequence:
    /// the camera moves onto the turning platform, a short wait, the turn, another wait, and the camera comes back.
    /// </summary>
    public class ActionPanelMapChangeSwitch : ActionPanelSorcererStreet
    {
        private enum Steps { Arrival, CameraFocus, WaitBeforeRotation, Rotation, WaitAfterRotation, CameraReturn }

        private const string PanelName = "MapChangeSwitch";

        //Durations of the original, which counts 60 frames per second.
        private const float CameraFocusSeconds = 10 / 60f;
        private const float WaitSeconds = 10 / 60f;
        private const float RotationSeconds = 60 / 60f;
        private const float CameraReturnSeconds = 20 / 60f;

        private int ActivePlayerIndex;
        private int MovementRemaining;
        private Steps Step;
        private float StepSeconds;
        private MapChangeSwitchCamera SwitchCamera;
        private Vector3 FocusTarget;

        public ActionPanelMapChangeSwitch(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelMapChangeSwitch(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.MovementRemaining = MovementRemaining;
        }

        public override void OnSelect()
        {
            StartStep(Steps.Arrival);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            StepSeconds += (float)gameTime.ElapsedGameTime.TotalSeconds;

            switch (Step)
            {
                case Steps.Arrival:
                    if (Map.MovementAnimation.Count == 0)
                    {
                        StartRotations();
                    }
                    break;

                case Steps.CameraFocus:
                    SwitchCamera.LookAt(Vector3.Lerp(SwitchCamera.StartTarget, FocusTarget, GetStepProgress(CameraFocusSeconds)));
                    if (StepSeconds >= CameraFocusSeconds)
                    {
                        StartStep(Steps.WaitBeforeRotation);
                    }
                    break;

                case Steps.WaitBeforeRotation:
                    if (StepSeconds >= WaitSeconds)
                    {
                        PlayRotationSounds();
                        StartStep(Steps.Rotation);
                    }
                    break;

                case Steps.Rotation:
                    SetRotationProgress(GetStepProgress(RotationSeconds));
                    if (StepSeconds >= RotationSeconds)
                    {
                        EndRotations();
                        StartStep(Steps.WaitAfterRotation);
                    }
                    break;

                case Steps.WaitAfterRotation:
                    if (StepSeconds >= WaitSeconds)
                    {
                        StartStep(Steps.CameraReturn);
                    }
                    break;

                case Steps.CameraReturn:
                    SwitchCamera.LookAt(Vector3.Lerp(FocusTarget, Map.Camera3D.LookAtTarget, GetStepProgress(CameraReturnSeconds)));
                    if (StepSeconds >= CameraReturnSeconds)
                    {
                        SwitchCamera.Release();
                        FinishSwitch();
                    }
                    break;
            }
        }

        /// <summary>Runs the map scripts of the switch once the player stands on it. Without a rotation to play, the move goes on.</summary>
        private void StartRotations()
        {
            Map.ListPlatformRotation.Clear();
            Map.ListModelRotation.Clear();
            Map.UpdateMapEvent(SorcererStreetMap.EventTypeMapChangeSwitch, 0);

            if (Map.ListPlatformRotation.Count == 0 && Map.ListModelRotation.Count == 0)
            {
                FinishSwitch();
                return;
            }

            SwitchCamera = new MapChangeSwitchCamera(Map);
            FocusTarget = SwitchCamera.StartTarget;
            if (Map.ListPlatformRotation.Count > 0)
            {
                FocusTarget = Map.ListPlatformRotation[0].TurningPlatform.GetPivot();
            }

            StartStep(Steps.CameraFocus);
        }

        /// <summary>The narrator announces the new route while each turning platform plays its own sound, as the original does when the turn starts.</summary>
        private void PlayRotationSounds()
        {
            SorcererStreetAudio.PlayRouteChanged(Map);

            foreach (PlatformRotation ActiveRotation in Map.ListPlatformRotation)
            {
                if (ActiveRotation.RotationSoundPath.Length > 0)
                {
                    SorcererStreetAudio.PlayBoardRotation(Map, ActiveRotation.RotationSoundPath);
                }
            }
        }

        /// <summary>The map keeps only the turns in progress, so the players on a platform face their travel direction again once it stops.</summary>
        private void EndRotations()
        {
            Map.ListPlatformRotation.Clear();
            Map.ListModelRotation.Clear();
        }

        private void SetRotationProgress(float Progress)
        {
            foreach (PlatformRotation ActiveRotation in Map.ListPlatformRotation)
            {
                ActiveRotation.SetProgress(Progress);
            }

            foreach (ModelRotation ActiveRotation in Map.ListModelRotation)
            {
                ActiveRotation.SetProgress(Progress);
            }
        }

        private void StartStep(Steps NextStep)
        {
            Step = NextStep;
            StepSeconds = 0;
        }

        private float GetStepProgress(float StepDuration)
        {
            return MathHelper.Clamp(StepSeconds / StepDuration, 0, 1);
        }

        /// <summary>A player who stops on the switch gets the territory commands, as on the other special squares.</summary>
        private void FinishSwitch()
        {
            RemoveFromPanelList(this);

            if (MovementRemaining <= 0)
            {
                Player ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
                bool AllTerritory = ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).AllowTerrainCommands;
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, AllTerritory));
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            MovementRemaining = BR.ReadInt32();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendInt32(MovementRemaining);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelMapChangeSwitch(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawDiceHolder(g, new Vector2(Constants.Width / 8, Constants.Height / 4), MovementRemaining);
        }
    }
}
