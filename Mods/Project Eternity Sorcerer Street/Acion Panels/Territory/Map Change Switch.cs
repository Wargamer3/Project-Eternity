using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelMapChangeSwitch : ActionPanelSorcererStreet
    {
        private enum Steps { Arrival, CameraFocus, WaitBeforeRotation, Rotation, WaitAfterRotation, CameraReturn }

        private const string PanelName = "MapChangeSwitch";

        private const float CameraFocusSeconds = 10 / 60f;
        private const float WaitSeconds = 10 / 60f;
        private const float RotationSeconds = 60 / 60f;
        private const float CameraReturnSeconds = 20 / 60f;

        private int ActivePlayerIndex;
        private int MovementRemaining;
        private readonly bool TurnedBySpell;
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

        public ActionPanelMapChangeSwitch(SorcererStreetMap Map, int ActivePlayerIndex)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            TurnedBySpell = true;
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
            AddToPanelListAndSelect(new ActionPanelSystemMessage(Map, ActivePlayerIndex, "Route Change", null));
        }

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

        private void FinishSwitch()
        {
            RemoveFromPanelList(this);

            if (MovementRemaining <= 0 && !TurnedBySpell)
            {
                Player ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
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
            if (!TurnedBySpell)
            {
                MenuHelper.DrawDiceHolder(g, new Vector2(Constants.Width / 8, Constants.Height / 4), MovementRemaining);
            }
        }
    }
}
