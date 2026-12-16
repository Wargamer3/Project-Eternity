using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Fixes which creature attacks first, before any ST or HP modifier. The invader's modifiers follow.</summary>
    public sealed class ActionPanelBattleFirstAttackerPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleFirstAttackerPhase";

        public ActionPanelBattleFirstAttackerPhase(SorcererStreetMap Map, BattleContent BattleAssets)
            : base(Map, PanelName, BattleAssets)
        {
        }

        public override void OnSelect()
        {
            SetFirstAttacker(Map.GlobalSorcererStreetBattleContext);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            RemoveFromPanelList(this);
            if (Battle.HasDisplacedCreature())
            {
                AddToPanelListAndSelect(new ActionPanelBattleAttackPhase(Map, BattleAssets));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleCreatureModifierPhase(Map, BattleAssets, true));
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
            return new ActionPanelBattleFirstAttackerPhase(Map, BattleAssets);
        }

        public static void SetFirstAttacker(SorcererStreetBattleContext Battle)
        {
            Battle.SetBattleAbilityOwner(Battle.InvaderCreature, Battle.DefenderCreature);
            DetermineAttackOrder(Battle, out BattleCreatureInfo FirstAttacker, out BattleCreatureInfo SecondAttacker);
            Battle.SetFirstAttacker(FirstAttacker);
        }

        // The order of the original game: the invader's Attack First, then the defender's Attack First, then the defender's Attack Last, then the invader's Attack Last.
        // Without any of them the invader attacks first.
        public static void DetermineAttackOrder(SorcererStreetBattleContext GlobalSorcererStreetBattleContext, out BattleCreatureInfo FirstAttacker, out BattleCreatureInfo SecondAttacker)
        {
            CardAbilities InvaderAbilities = GlobalSorcererStreetBattleContext.SelfCreature.Creature.GetCurrentAbilities(GlobalSorcererStreetBattleContext.EffectActivationPhase);
            CardAbilities DefenderAbilities = GlobalSorcererStreetBattleContext.OpponentCreature.Creature.GetCurrentAbilities(GlobalSorcererStreetBattleContext.EffectActivationPhase);
            bool DefenderAttacksFirst = DefenderAbilities.AttackFirst;
            bool DefenderAttacksLast = DefenderAbilities.AttackLast;
            // The global ability gives the defender Attack First, which replaces its Attack Last.
            if (GlobalSorcererStreetBattleContext.GetGlobalAbilities().DefenderAttacksFirst)
            {
                DefenderAttacksFirst = true;
                DefenderAttacksLast = false;
            }

            bool InvaderFirst = true;
            if (InvaderAbilities.AttackFirst)
            {
                InvaderFirst = true;
            }
            else if (DefenderAttacksFirst)
            {
                InvaderFirst = false;
            }
            else if (DefenderAttacksLast)
            {
                InvaderFirst = true;
            }
            else if (InvaderAbilities.AttackLast)
            {
                InvaderFirst = false;
            }

            if (InvaderFirst)
            {
                FirstAttacker = GlobalSorcererStreetBattleContext.SelfCreature;
                SecondAttacker = GlobalSorcererStreetBattleContext.OpponentCreature;
            }
            else
            {
                FirstAttacker = GlobalSorcererStreetBattleContext.OpponentCreature;
                SecondAttacker = GlobalSorcererStreetBattleContext.SelfCreature;
            }
        }
    }
}
