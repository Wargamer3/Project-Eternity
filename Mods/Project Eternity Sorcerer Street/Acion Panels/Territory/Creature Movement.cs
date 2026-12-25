using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelCreatureMovement : ActionPanelViewMap
    {
        private const int AIInvasionMinimumGold = 300;
        private const int CheapSourceLevelLimit = 4;
        private static readonly int[] ArrayOffElementInvasionPercent = new int[] { 100, 80, 70, 60, 50, 40, 30, 20, 0 };
        private const double CameraPanSeconds = 20d / 60;

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private TerrainSorcererStreet SourceTerrain;
        private CreatureCard SourceCreature;
        private readonly TerrainSorcererStreet AIDestination;
        private double AITimer;
        private bool Confirmed;
        private readonly SystemMessage DestinationMessage;
        private Vector3 PanStartTarget;
        private double PanSeconds;

        public ActionPanelCreatureMovement(SorcererStreetMap Map)
            : base("Creature Movement", Map, false)
        {
            DestinationMessage = new SystemMessage();
            DestinationMessage.AddLine("Choose destination");
        }

        public ActionPanelCreatureMovement(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet ActiveTerrain, TerrainSorcererStreet AIDestination = null)
            : this(Map)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            SourceTerrain = ActiveTerrain;
            SourceCreature = ActiveTerrain.DefendingCreature;
            this.AIDestination = AIDestination;
        }

        public override void OnSelect()
        {
            if (GameScreen.GraphicsDevice != null)
            {
                base.OnSelect();
                PanStartTarget = CameraTarget;
                PanSeconds = 0;
            }
        }

        public bool Confirm(TerrainSorcererStreet Destination)
        {
            if (Confirmed || SourceTerrain.DefendingCreature != SourceCreature)
            {
                return false;
            }

            foreach (TerrainSorcererStreet LegalDestination in GetTerritoryCreatureDestinations(Map, ActivePlayer, SourceTerrain))
            {
                if (LegalDestination == Destination)
                {
                    Confirmed = true;
                    RemoveFromPanelList(this);
                    RestoreCamera();
                    AddToPanelListAndSelect(new ActionPanelCreatureMoveAnimation(Map, ActivePlayerIndex, SourceTerrain, Destination));
                    return true;
                }
            }
            return false;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActivePlayer.IsAIControlled())
            {
                if (AIDestination == null || Camera == null)
                {
                    if (!Confirm(AIDestination))
                    {
                        RemoveFromPanelList(this);
                    }
                    return;
                }

                if (!MoveCursorToTerrain(gameTime, AIDestination))
                {
                    return;
                }

                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer > 0.6)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    if (!Confirm(ActiveTerrain))
                    {
                        RemoveFromPanelList(this);
                    }
                }
                return;
            }

            if (PanSeconds < CameraPanSeconds)
            {
                PanSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                Vector3 SourceCenter = Map.GetTerritoryCenter(SourceTerrain);
                CameraTarget = Vector3.Lerp(PanStartTarget, new Vector3(SourceCenter.X, SourceCenter.Z, SourceCenter.Y), (float)Math.Min(1, PanSeconds / CameraPanSeconds));
                SetTarget();
                PlaceCursorOnTerrain(SourceTerrain);
                return;
            }

            base.DoUpdate(gameTime);
            if (ActiveInputManager.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                Confirm(ActiveTerrain);
            }
            else if (ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                RemoveFromPanelList(this);
                RestoreCamera();
            }
        }

        public static IReadOnlyList<TerrainSorcererStreet> GetTerritoryCreatureDestinations(SorcererStreetMap Map, Player CreatureOwner, TerrainSorcererStreet SourceTerritory)
        {
            if (!CanMoveTerritoryCreature(Map, CreatureOwner, SourceTerritory))
            {
                return Array.Empty<TerrainSorcererStreet>();
            }

            CardAbilities Abilities = SourceTerritory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            List<TerrainSorcererStreet> ListMovementDestination = new List<TerrainSorcererStreet>();
            ListMovementDestination.AddRange(Map.GetTerritoriesWithinCreatureMovementRange(SourceTerritory, 1, Abilities.MoveDistance));
            AddFreeTravelDestinations(Map, SourceTerritory, Abilities, ListMovementDestination);
            if (Abilities.TravelsToMismatchedCreatures)
            {
                AddMismatchedCreatureDestinations(Map, SourceTerritory, ListMovementDestination);
            }


            bool CanInvade = !Map.IsOnlineClient && Map.OnlineServer == null;
            List<TerrainSorcererStreet> ListDestination = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet ReachableTerritory in ListMovementDestination)
            {
                if (IsLegalTerritoryDestination(Map, CreatureOwner, SourceTerritory, ReachableTerritory, CanInvade))
                {
                    ListDestination.Add(ReachableTerritory);
                }
            }

            return ListDestination;
        }

        private static bool CanMoveTerritoryCreature(SorcererStreetMap Map, Player CreatureOwner, TerrainSorcererStreet SourceTerritory)
        {
            if (CreatureOwner == null || SourceTerritory == null || SourceTerritory.DefendingCreature == null || SourceTerritory.PlayerOwner != CreatureOwner)
            {
                return false;
            }

            if (!CreatureOwner.ListSummonedCreature.Contains(SourceTerritory) || !Map.ListSummonedCreature.Contains(SourceTerritory))
            {
                return false;
            }

            CardAbilities Abilities = SourceTerritory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            if (!Abilities.CanMove())
            {
                return false;
            }

            if (SourceTerritory.DefendingCreature.IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases.Enchant))
            {
                return false;
            }

            if (Map.GetGlobalCreatureAbilities().DisableMoveAndExchange)
            {
                return false;
            }

            return true;
        }

        private static void AddFreeTravelDestinations(SorcererStreetMap Map, TerrainSorcererStreet SourceTerritory, CardAbilities Abilities, List<TerrainSorcererStreet> ListDestination)
        {
            if (!Abilities.FreeTravel && Abilities.ListFreeTravelTerrainType.Count == 0)
            {
                return;
            }

            Area ActiveArea = Map.GetTerrainArea(SourceTerritory);
            foreach (TerrainSorcererStreet AreaTerritory in ActiveArea.ListTerrainInArea)
            {
                if (AreaTerritory.DefendingCreature != null || AreaTerritory.PlayerOwner != null)
                {
                    continue;
                }

                string TerrainType = Map.TerrainHolder.ListTerrainType[AreaTerritory.TerrainTypeIndex];
                if (!Abilities.FreeTravel && !Abilities.ListFreeTravelTerrainType.Contains(TerrainType))
                {
                    continue;
                }

                if (!ListDestination.Contains(AreaTerritory))
                {
                    ListDestination.Add(AreaTerritory);
                }
            }
        }

        private static void AddMismatchedCreatureDestinations(SorcererStreetMap Map, TerrainSorcererStreet SourceTerritory, List<TerrainSorcererStreet> ListDestination)
        {
            foreach (TerrainSorcererStreet AreaTerritory in Map.GetTerrainArea(SourceTerritory).ListTerrainInArea)
            {
                if (AreaTerritory.DefendingCreature == null || ListDestination.Contains(AreaTerritory))
                {
                    continue;
                }

                CardAbilities DefenderAbilities = AreaTerritory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
                if (!BattleTerrainBonuses.HasMatchingElement(DefenderAbilities, Map.TerrainHolder.ListTerrainType[AreaTerritory.TerrainTypeIndex]))
                {
                    ListDestination.Add(AreaTerritory);
                }
            }
        }

        private static bool IsLegalTerritoryDestination(SorcererStreetMap Map, Player CreatureOwner, TerrainSorcererStreet SourceTerritory, TerrainSorcererStreet DestinationTerritory, bool CanInvade)
        {
            if (DestinationTerritory == SourceTerritory || !(DestinationTerritory is ElementalTerrain))
            {
                return false;
            }

            if (DestinationTerritory.DefendingCreature == null)
            {
                return true;
            }

            return CanInvade && DestinationTerritory.CanBeInvadedBy(Map, CreatureOwner)
                && !DestinationTerritory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).MovedInvaderProtection;
        }

        public static void MoveTerritoryCreature(SorcererStreetMap Map, Player CreatureOwner, TerrainSorcererStreet SourceTerritory, TerrainSorcererStreet DestinationTerritory)
        {
            CreatureCard MovingCreature = SourceTerritory.DefendingCreature;

            if (DestinationTerritory.DefendingCreature != null)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellInvasionArrival(Map, new SpellInvasion(CreatureOwner, MovingCreature, SourceTerritory, DestinationTerritory, true)));
            }
            else
            {
                Map.RemoveSummonedCreature(SourceTerritory);
                Map.PlaceSpellCreature(DestinationTerritory, CreatureOwner, MovingCreature);
                Map.ActivateCreatureMoved(SourceTerritory, DestinationTerritory);
                Map.LandEffects.StartEffect(DestinationTerritory, LandEffectHelper.CreatureRelocationLandingAsset);
                Map.CreatureActions.StartAction(MovingCreature, new CreatureAction(CreatureAction.Animations.FallFromSky));
                SorcererStreetAudio.PlayCreatureLanding(Map);
            }
        }

        public static bool CanMoveCreatureForAI(AITerritoryCommands Decision)
        {
            foreach (TerrainSorcererStreet SourceTerritory in Decision.ListOwnedTerritory)
            {
                long SourceValue = AITerritoryCommands.GetLandValueAI(SourceTerritory);
                foreach (TerrainSorcererStreet DestinationTerritory in GetTerritoryCreatureDestinations(Decision.Map, Decision.ActivePlayer, SourceTerritory))
                {
                    if (DestinationTerritory.DefendingCreature == null)
                    {
                        if (IsVacantDestinationKeptAI(Decision, SourceTerritory, DestinationTerritory))
                        {
                            return true;
                        }
                    }
                    else if (Decision.ActivePlayer.Gold > AIInvasionMinimumGold && AITerritoryCommands.GetLandValueAI(DestinationTerritory) > SourceValue)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static TerrainSorcererStreet GetMovementForAI(AITerritoryCommands Decision, out TerrainSorcererStreet Destination)
        {
            Destination = null;
            TerrainSorcererStreet MoveSource = null;
            long BestDestinationValue = 0;
            foreach (TerrainSorcererStreet SourceTerritory in Decision.ListOwnedTerritory)
            {
                foreach (TerrainSorcererStreet DestinationTerritory in GetTerritoryCreatureDestinations(Decision.Map, Decision.ActivePlayer, SourceTerritory))
                {
                    long DestinationValue = AITerritoryCommands.GetLandValueAI(DestinationTerritory);
                    if (DestinationValue <= BestDestinationValue)
                    {
                        continue;
                    }

                    if (DestinationTerritory.DefendingCreature == null)
                    {
                        if (!IsVacantDestinationKeptAI(Decision, SourceTerritory, DestinationTerritory))
                        {
                            continue;
                        }
                    }
                    else if (Decision.ActivePlayer.Gold <= AIInvasionMinimumGold || !IsInvasionKeptAI(Decision, SourceTerritory, DestinationTerritory))
                    {
                        continue;
                    }

                    MoveSource = SourceTerritory;
                    Destination = DestinationTerritory;
                    BestDestinationValue = DestinationValue;
                }
            }

            return MoveSource;
        }

        private static bool IsVacantDestinationKeptAI(AITerritoryCommands Decision, TerrainSorcererStreet SourceTerritory, TerrainSorcererStreet DestinationTerritory)
        {
            long SourceValue = AITerritoryCommands.GetLandValueAI(SourceTerritory);
            long DestinationValue = AITerritoryCommands.GetLandValueAI(DestinationTerritory);
            if (SourceTerritory.LandLevel < CheapSourceLevelLimit && DestinationValue > SourceValue * 3 / 2)
            {
                return true;
            }

            if (DestinationValue < SourceValue)
            {
                return false;
            }

            CardAbilities MoverAbilities = SourceTerritory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            string SourceType = Decision.GetTerrainType(SourceTerritory);
            bool IsOnSourceElement = MoverAbilities.LandEffectNoLimit;
            if (AITerritoryCommands.IsSingleElementLand(SourceType))
            {
                IsOnSourceElement = AITerritoryCommands.HasLandElementAI(MoverAbilities, SourceType);
            }

            string DestinationType = Decision.GetTerrainType(DestinationTerritory);
            return !IsOnSourceElement && AITerritoryCommands.IsSingleElementLand(DestinationType) && AITerritoryCommands.HasLandElementAI(MoverAbilities, DestinationType);
        }

        private static bool IsInvasionKeptAI(AITerritoryCommands Decision, TerrainSorcererStreet SourceTerritory, TerrainSorcererStreet DestinationTerritory)
        {
            long SourceValue = AITerritoryCommands.GetLandValueAI(SourceTerritory);
            long DestinationValue = AITerritoryCommands.GetLandValueAI(DestinationTerritory);
            string DestinationType = Decision.GetTerrainType(DestinationTerritory);
            CardAbilities MoverAbilities = SourceTerritory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            bool IsOffDestinationElement = AITerritoryCommands.IsSingleElementLand(DestinationType) && !AITerritoryCommands.HasLandElementAI(MoverAbilities, DestinationType);
            if (DestinationValue > SourceValue * 2)
            {
                if (IsOffDestinationElement && RandomHelper.Next(100) < ArrayOffElementInvasionPercent[Decision.Preferences.InvasionElement - 1])
                {
                    return false;
                }
            }
            else if (DestinationValue < SourceValue || IsOffDestinationElement)
            {
                return false;
            }

            return HasWinningInvasionTrialAI(Decision, SourceTerritory, DestinationTerritory);
        }

        private static bool HasWinningInvasionTrialAI(AITerritoryCommands Decision, TerrainSorcererStreet SourceTerritory, TerrainSorcererStreet DestinationTerritory)
        {
            CreatureCard MovingCreature = SourceTerritory.DefendingCreature;
            AIBattleForecast Trial = new AIBattleForecast(Decision.Map, DestinationTerritory, Decision.ActivePlayerIndex, MovingCreature);
            AIInvasionTrials Trials = Trial.RunInvasionTrialsAI(MovingCreature, -1, 0, new List<Card>());
            foreach (AIInvasionTrialColumn ItemColumn in Trials.ListColumn)
            {
                if (ItemColumn.Wins > 0 && ItemColumn.Stalemates == 0 && ItemColumn.Deaths == 0 && ItemColumn.ItemCost <= Decision.SpendableGold)
                {
                    return true;
                }
            }

            return false;
        }

        public static long GetSpellMoveValue(SorcererStreetMap Map, SpellActivationContext SpellContext, int SpellCost)
        {
            int OwnerIndex = Map.ListPlayer.IndexOf(SpellContext.Terrain.PlayerOwner);
            long MoveValue = Convert.ToInt64(Math.Truncate(GetMoveValue(Map, OwnerIndex, SpellContext.Terrain, SpellContext.SecondaryTerrain, SpellContext, SpellCost)));
            if (SpellContext.Terrain.PlayerOwner.TeamIndex != SpellContext.SpellUser.TeamIndex)
            {
                return -MoveValue;
            }
            return MoveValue;
        }

        public static double GetMoveValue(SorcererStreetMap Map, int OwnerIndex, TerrainSorcererStreet Source, TerrainSorcererStreet Destination, SpellActivationContext SpellContext = null,
            int SpellCost = 0)
        {
            long LandGain = GetLandValueChange(Map, Source, Destination);
            if (Destination.DefendingCreature == null)
            {
                return LandGain;
            }

            Player Owner = Source.PlayerOwner;
            Player Defender = Destination.PlayerOwner;
            CreatureCard Invader = Source.DefendingCreature;
            AIBattleForecast Trial = new AIBattleForecast(Map, Destination, OwnerIndex, Invader, SpellContext, SpellCost);
            List<Card> ListInvaderItem = Trial.GetItemChoices(Owner, Invader);
            List<Card> ListDefenderItem = Trial.GetItemChoices(Defender, Destination.DefendingCreature);
            long CaptureGain = LandGain - GetLandValueChange(Map, Destination, null);
            long DefeatValue = GetLandValueChange(Map, Source, null) - Invader.MagicCost;
            AIBattleForecast.ItemForecast Equipment = Trial.ChooseItem(ListInvaderItem, ListDefenderItem, true);
            double TotalGain = Convert.ToDouble(Equipment.InvaderLeavesBoard) * DefeatValue + Convert.ToDouble(Equipment.Captures) * CaptureGain;
            return TotalGain / AIBattleForecast.ItemSampleCount - Equipment.Cost;
        }

        private static long GetLandValueChange(SorcererStreetMap Map, TerrainSorcererStreet Source, TerrainSorcererStreet Destination)
        {
            int TeamIndex = Source.PlayerOwner.TeamIndex;
            Area SourceArea = Map.GetTerrainArea(Source);
            Area DestinationArea = null;
            int DestinationChain = 1;
            if (Destination != null)
            {
                DestinationArea = Map.GetTerrainArea(Destination);
            }

            bool ChainPairedElements = Map.GetGlobalCreatureAbilities().ChainPairedElements;
            long LandValueChange = -Convert.ToInt64(Source.CalculateValue(Map.GetTerrainChainLevel(Source, ChainPairedElements)));
            foreach (TerrainSorcererStreet Territory in Map.ListSummonedCreature)
            {
                if (Territory == Source || Territory.PlayerOwner.TeamIndex != TeamIndex)
                {
                    continue;
                }

                Area TerritoryArea = Map.GetTerrainArea(Territory);
                int ChainChange = 0;
                if (Map.HaveChainedElements(Territory.TerrainTypeIndex, Source.TerrainTypeIndex, ChainPairedElements) && TerritoryArea == SourceArea)
                {
                    ChainChange--;
                }
                if (Destination != null && Map.HaveChainedElements(Territory.TerrainTypeIndex, Destination.TerrainTypeIndex, ChainPairedElements))
                {
                    if (TerritoryArea == DestinationArea)
                    {
                        ChainChange++;
                        DestinationChain++;
                    }
                }

                if (ChainChange != 0)
                {
                    int OldChain = Map.GetTerrainChainLevel(Territory, ChainPairedElements);
                    LandValueChange += Territory.CalculateValue(OldChain + ChainChange) - Territory.CalculateValue(OldChain);
                }
            }

            if (Destination != null)
            {
                LandValueChange += Destination.CalculateValue(DestinationChain);
            }
            return LandValueChange;
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            SourceTerrain = Map.ReadTerritory(BR);
            SourceCreature = SourceTerrain.DefendingCreature;
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            Map.WriteTerritory(BW, SourceTerrain);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCreatureMovement(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);
            DestinationMessage.Draw(g, Map.fntMenuText);
        }
    }
}
