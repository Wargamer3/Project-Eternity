using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Abilities that play when the attacks are over, for the creature that attacked first and then for the other. The first result abilities follow.</summary>
    public sealed class ActionPanelBattleEndPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleEndPhase";
        public const string RequirementName = "Sorcerer Street Battle End";

        private readonly int AttackOrderIndex;

        public ActionPanelBattleEndPhase(SorcererStreetMap Map, BattleContent BattleAssets, int AttackOrderIndex)
            : base(Map, PanelName, BattleAssets)
        {
            this.AttackOrderIndex = AttackOrderIndex;
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            Battle.StartCreatureAbilities(Battle.GetCreatureInAttackOrder(AttackOrderIndex), RequirementName);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (!HasFinishedUpdatingBars(gameTime, Battle))
            {
                return;
            }

            if (Battle.AbilitySequence.Update(gameTime, Map.Content))
            {
                return;
            }

            RemoveFromPanelList(this);
            if (AttackOrderIndex == 0)
            {
                AddToPanelListAndSelect(new ActionPanelBattleEndPhase(Map, BattleAssets, 1));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleEarlyResultPhase(Map, BattleAssets, 0));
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
            return new ActionPanelBattleEndPhase(Map, BattleAssets, AttackOrderIndex);
        }
    }
}
