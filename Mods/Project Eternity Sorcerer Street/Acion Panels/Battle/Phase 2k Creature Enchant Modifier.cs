using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>ST and HP changes from the enchantment on the creature. Those of its item follow.</summary>
    public sealed class ActionPanelBattleCreatureEnchantModifierPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleCreatureEnchantModifierPhase";
        public const string RequirementName = "Sorcerer Street Creature Battle Modifiers";

        private readonly bool IsInvaderTurn;

        public ActionPanelBattleCreatureEnchantModifierPhase(SorcererStreetMap Map, BattleContent BattleAssets, bool IsInvaderTurn)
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

            if (Battle.HasCreatureWithoutHP())
            {
                if (IsInvaderTurn)
                {
                    AddToPanelListAndSelect(new ActionPanelBattleLandBonusPhase(Map, BattleAssets));
                }
                else
                {
                    AddToPanelListAndSelect(new ActionPanelBattleAttackPhase(Map, BattleAssets));
                }

                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleItemModifierPhase(Map, BattleAssets, IsInvaderTurn));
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
            return new ActionPanelBattleCreatureEnchantModifierPhase(Map, BattleAssets, IsInvaderTurn);
        }
    }
}
