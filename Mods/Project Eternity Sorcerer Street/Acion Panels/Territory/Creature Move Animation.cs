using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCreatureMoveAnimation : ActionPanelSorcererStreet
    {
        private enum MoveSteps : byte { PanToSource, Departure, EnchantEnded, PanToDestination, Landing }

        private const double CameraPanSeconds = 20d / 60;
        private const double AIAcknowledgeSeconds = 50d / 60;

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private TerrainSorcererStreet SourceTerritory;
        private TerrainSorcererStreet DestinationTerritory;
        private CreatureCard MovingCreature;
        private MoveSteps MoveStep;
        private double StepSeconds;
        private SpellCamera MoveCamera;
        private Camera3D PreviousCamera;
        private SystemMessage EnchantEndedMessage;

        public ActionPanelCreatureMoveAnimation(SorcererStreetMap Map)
            : base("Creature Move Animation", Map, false)
        {
        }

        public ActionPanelCreatureMoveAnimation(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet SourceTerritory, TerrainSorcererStreet DestinationTerritory)
            : this(Map)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            this.SourceTerritory = SourceTerritory;
            this.DestinationTerritory = DestinationTerritory;
            MovingCreature = SourceTerritory.DefendingCreature;
        }

        public override void OnSelect()
        {
            PreviousCamera = Map.Camera3DOverride;
            MoveStep = MoveSteps.PanToSource;
            StartCameraPan(SourceTerritory);
            Map.FatigueActingCreature(MovingCreature);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            StepSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            switch (MoveStep)
            {
                case MoveSteps.PanToSource:
                    if (UpdateCameraPan())
                    {
                        MoveStep = MoveSteps.Departure;
                        Map.LandEffects.StartEffect(SourceTerritory, LandEffectHelper.CardMovementAsset);
                        Map.CreatureActions.StartAction(MovingCreature, new CreatureAction(CreatureAction.Animations.VanishFromLand));
                        SorcererStreetAudio.PlayCreatureDeparture(Map);
                    }
                    break;

                case MoveSteps.Departure:
                    if (!Map.CreatureActions.IsPlayingAction(MovingCreature) && !Map.LandEffects.HasEffect(SourceTerritory))
                    {
                        if (MovingCreature.Enchant != null)
                        {
                            EndMovingCreatureEnchant();
                        }
                        else
                        {
                            MoveStep = MoveSteps.PanToDestination;
                            StartCameraPan(DestinationTerritory);
                        }
                    }
                    break;

                case MoveSteps.EnchantEnded:
                    if (IsEnchantEndedMessageAcknowledged())
                    {
                        MoveStep = MoveSteps.PanToDestination;
                        StartCameraPan(DestinationTerritory);
                    }
                    break;

                case MoveSteps.PanToDestination:
                    if (UpdateCameraPan())
                    {
                        MoveStep = MoveSteps.Landing;
                        if (DestinationTerritory.DefendingCreature != null)
                        {
                            RemoveFromPanelList(this);
                        }

                        ActionPanelCreatureMovement.MoveTerritoryCreature(Map, ActivePlayer, SourceTerritory, DestinationTerritory);
                    }
                    break;

                case MoveSteps.Landing:
                    if (!Map.CreatureActions.IsPlayingAction(MovingCreature) && !Map.LandEffects.HasEffect(DestinationTerritory))
                    {
                        Map.Camera3DOverride = PreviousCamera;
                        RemoveFromPanelList(this);
                        Map.PayTollAndEndPlayerPhase();
                    }
                    break;
            }
        }

        private void EndMovingCreatureEnchant()
        {
            EnchantEndedMessage = new SystemMessage();
            EnchantEndedMessage.AddLine("The enchantment on");
            EnchantEndedMessage.AddLine(ActivePlayer.Name + "'s");
            EnchantEndedMessage.AddLine(MovingCreature.Name);
            EnchantEndedMessage.AddLine("ended.");
            MovingCreature.Enchant = null;
            MovingCreature.ClearAbilities();
            MoveStep = MoveSteps.EnchantEnded;
            StepSeconds = 0;
        }

        private bool IsEnchantEndedMessageAcknowledged()
        {
            if (ActivePlayer.IsAIControlled())
            {
                return StepSeconds >= AIAcknowledgeSeconds;
            }

            if (ActiveInputManager.InputConfirmPressed() || ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                return true;
            }

            return false;
        }

        private void StartCameraPan(TerrainSorcererStreet TargetTerritory)
        {
            StepSeconds = 0;
            if (Map.Camera3D != null)
            {
                Vector3 TargetCenter = Map.GetTerritoryCenter(TargetTerritory);
                MoveCamera = new SpellCamera(Map, new Vector3(TargetCenter.X, TargetCenter.Z, TargetCenter.Y), 0);
            }
        }

        private bool UpdateCameraPan()
        {
            if (MoveCamera != null)
            {
                float PanProgress = MathHelper.Clamp((float)(StepSeconds / CameraPanSeconds), 0, 1);
                MoveCamera.LookAt(Vector3.Lerp(MoveCamera.StartTarget, MoveCamera.SpellTarget, PanProgress), 0);
            }

            return StepSeconds >= CameraPanSeconds;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (MoveStep == MoveSteps.EnchantEnded)
            {
                EnchantEndedMessage.Draw(g, Map.fntMenuText);
            }
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            SourceTerritory = Map.ReadTerritory(BR);
            DestinationTerritory = Map.ReadTerritory(BR);
            MoveStep = (MoveSteps)BR.ReadByte();
            MovingCreature = SourceTerritory.DefendingCreature;
            if (MoveStep == MoveSteps.EnchantEnded)
            {
                MoveStep = MoveSteps.PanToDestination;
            }
            else if (MoveStep == MoveSteps.Landing)
            {
                MovingCreature = DestinationTerritory.DefendingCreature;
            }
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            Map.WriteTerritory(BW, SourceTerritory);
            Map.WriteTerritory(BW, DestinationTerritory);
            BW.AppendByte((byte)MoveStep);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCreatureMoveAnimation(Map);
        }
    }
}
