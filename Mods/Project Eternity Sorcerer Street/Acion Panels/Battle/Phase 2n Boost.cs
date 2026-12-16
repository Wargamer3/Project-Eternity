using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>ST and HP changes a creature receives from the creatures standing on the board. The invader's play first, then the defender's, then the attacks.</summary>
    public sealed class ActionPanelBattleBoostPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleBoostPhase";
        public const string RequirementName = "Sorcerer Street Boosts Phase";

        private readonly bool IsInvaderTurn;

        public ActionPanelBattleBoostPhase(SorcererStreetMap Map, BattleContent BattleAssets, bool IsInvaderTurn)
            : base(Map, PanelName, BattleAssets)
        {
            this.IsInvaderTurn = IsInvaderTurn;
        }

        public override void OnSelect()
        {
            StartBoostAbilities(Map.GlobalSorcererStreetBattleContext, IsInvaderTurn);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (!HasFinishedUpdatingBars(gameTime, Battle) || Battle.DrawMessage.HoldsBattleEntry)
            {
                return;
            }

            if (Battle.AbilitySequence.Update(gameTime, Map.Content))
            {
                return;
            }

            RemoveFromPanelList(this);
            if (Battle.HasDisplacedCreature())
            {
                AddToPanelListAndSelect(new ActionPanelBattleAttackPhase(Map, BattleAssets));
                return;
            }

            if (IsInvaderTurn)
            {
                AddToPanelListAndSelect(new ActionPanelBattleBoostPhase(Map, BattleAssets, false));
            }
            else
            {
                AddToPanelListAndSelect(new ActionPanelBattleAttackPhase(Map, BattleAssets));
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ReadPlayerInfo(BR, Map);
        }

        public override void DoWrite(ByteWriter BW)
        {
            WritePlayerInfo(BW, Map);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleBoostPhase(Map, BattleAssets, IsInvaderTurn);
        }

        public static void StartBoostAbilities(SorcererStreetBattleContext Battle, bool IsInvaderTurn)
        {
            Battle.SetBattleAbilityOwnerForTurn(IsInvaderTurn);
            Battle.AbilitySequence.StartCollectedAbilities(RequirementName, Battle.SkillActivation.GetBoostActivation(RequirementName));
        }

        public static List<TerrainSorcererStreet> GetBoostCreatures(List<TerrainSorcererStreet> ListSummonedCreature)
        {
            List<TerrainSorcererStreet> ListBoostCreatureTerritory = new List<TerrainSorcererStreet>();

            foreach (TerrainSorcererStreet Territory in ListSummonedCreature)
            {
                bool BoostSkillFound = false;
                foreach (BaseAutomaticSkill ActiveSkill in Territory.DefendingCreature.ListActiveSkill)
                {
                    for (int A = 0; A < ActiveSkill.CurrentSkillLevel.ListActivation.Count && !BoostSkillFound; A++)
                    {
                        for (int R = 0; R < ActiveSkill.CurrentSkillLevel.ListActivation[A].ListRequirement.Count; R++)
                        {
                            if (ActiveSkill.CurrentSkillLevel.ListActivation[A].ListRequirement[R].SkillRequirementName == RequirementName)
                            {
                                BoostSkillFound = true;
                                break;
                            }
                        }
                    }
                    if (BoostSkillFound)
                    {
                        ListBoostCreatureTerritory.Add(Territory);
                        break;
                    }
                }
            }
            return ListBoostCreatureTerritory;
        }
    }
}
