using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Abilities that play as a creature enters the battle. The invader's play first, then the defender's, then the invader's transformations.</summary>
    public sealed class ActionPanelBattleStartPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleStartPhase";
        public const string RequirementName = "Sorcerer Street Battle Start";

        private readonly bool IsInvaderTurn;

        public ActionPanelBattleStartPhase(SorcererStreetMap Map, BattleContent BattleAssets, bool IsInvaderTurn)
            : base(Map, PanelName, BattleAssets)
        {
            this.IsInvaderTurn = IsInvaderTurn;
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            Battle.SetBattleAbilityOwnerForTurn(IsInvaderTurn);
            Battle.AbilitySequence.StartAbilities(RequirementName);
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
                AddToPanelListAndSelect(new ActionPanelBattleStartPhase(Map, BattleAssets, false));
            }
            else
            {
                AddToPanelListAndSelect(new ActionPanelBattleCreatureTransformationPhase(Map, BattleAssets, true));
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
            return new ActionPanelBattleStartPhase(Map, BattleAssets, IsInvaderTurn);
        }
    }
}
