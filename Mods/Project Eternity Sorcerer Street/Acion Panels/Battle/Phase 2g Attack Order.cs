using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Abilities that make a creature attack first or last. The invader's play first, then the defender's, then the order is fixed.</summary>
    public sealed class ActionPanelBattleAttackOrderPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleAttackOrderPhase";
        public const string RequirementName = "Sorcerer Street Attack Order";

        private readonly bool IsInvaderTurn;

        public ActionPanelBattleAttackOrderPhase(SorcererStreetMap Map, BattleContent BattleAssets, bool IsInvaderTurn)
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
                AddToPanelListAndSelect(new ActionPanelBattleAttackOrderPhase(Map, BattleAssets, false));
            }
            else
            {
                AddToPanelListAndSelect(new ActionPanelBattleFirstAttackerPhase(Map, BattleAssets));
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
            return new ActionPanelBattleAttackOrderPhase(Map, BattleAssets, IsInvaderTurn);
        }
    }
}
