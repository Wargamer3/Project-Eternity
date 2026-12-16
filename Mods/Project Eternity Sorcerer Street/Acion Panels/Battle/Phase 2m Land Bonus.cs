using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Gives the defender the land bonus of a creature that benefits from any land, after the invader's modifiers. The defender's modifiers follow.</summary>
    public sealed class ActionPanelBattleLandBonusPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleLandBonusPhase";

        public ActionPanelBattleLandBonusPhase(SorcererStreetMap Map, BattleContent BattleAssets)
            : base(Map, PanelName, BattleAssets)
        {
        }

        public override void OnSelect()
        {
            ApplyLandBonus(Map.GlobalSorcererStreetBattleContext);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (!HasFinishedUpdatingBars(gameTime, Battle))
            {
                return;
            }

            RemoveFromPanelList(this);
            if (Battle.HasDisplacedCreature())
            {
                AddToPanelListAndSelect(new ActionPanelBattleAttackPhase(Map, BattleAssets));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleCreatureModifierPhase(Map, BattleAssets, false));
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
            return new ActionPanelBattleLandBonusPhase(Map, BattleAssets);
        }

        public static void ApplyLandBonus(SorcererStreetBattleContext Battle)
        {
            BattleCreatureInfo Defender = Battle.DefenderCreature;
            CardAbilities DefenderAbilities = Defender.Creature.GetCurrentAbilities(Battle.EffectActivationPhase);

            if (Defender.LandHP == 0 && DefenderAbilities.LandEffectNoLimit && !DefenderAbilities.LandEffectLimit && !Defender.Creature.IsParalyzed(Battle.EffectActivationPhase))
            {
                Defender.LandHP = Battle.BattleTerritory.LandLevel * 10;
            }
        }
    }
}
