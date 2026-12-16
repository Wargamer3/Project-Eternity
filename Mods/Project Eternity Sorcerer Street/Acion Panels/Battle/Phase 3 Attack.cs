using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelBattleAttackPhase : ActionPanelBattle
    {
        private const string PanelName = "BattleAttackPhase";
        public static bool PlayAnimations = true;
        private BattleAttackSequence AttackSequence;
        public BattleCreatureInfo FirstAttacker;
        public BattleCreatureInfo SecondAttacker;

        public ActionPanelBattleAttackPhase(SorcererStreetMap Map, BattleContent BattleAssets)
            : base(Map, PanelName, BattleAssets)
        {
        }

        public override void OnSelect()
        {
            StartAttackSequence();
            ActionPanelSorcererStreet AttackerActivationScreen = FirstAttacker.Creature.ActivateInBattle(Map, Map.ListPlayer.IndexOf(FirstAttacker.Owner));
            ActionPanelSorcererStreet DefenderActivationScreen = SecondAttacker.Creature.ActivateInBattle(Map, Map.ListPlayer.IndexOf(SecondAttacker.Owner));
            if (PlayAnimations && DefenderActivationScreen != null)
            {
                AddToPanelListAndSelect(DefenderActivationScreen);
            }

            if (PlayAnimations && AttackerActivationScreen != null)
            {
                AddToPanelListAndSelect(AttackerActivationScreen);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            // Every step of an attack opens the next one. The last one closes and leaves this panel choose the next attack.
            SimulatedBattleAttack NextAttack = AttackSequence.GetNextAttack();
            if (NextAttack != null)
            {
                AddToPanelListAndSelect(new ActionPanelBattleBeforeAttackPhase(Map, BattleAssets, NextAttack.Attacker, NextAttack.Defender));
                return;
            }

            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelBattleEndPhase(Map, BattleAssets, 0));
        }

        private void StartAttackSequence()
        {
            AttackSequence = new BattleAttackSequence(Map.GlobalSorcererStreetBattleContext);
            FirstAttacker = AttackSequence.FirstAttacker;
            SecondAttacker = AttackSequence.SecondAttacker;
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ReadPlayerInfo(BR, Map);
            StartAttackSequence();
        }

        public override void DoWrite(ByteWriter BW)
        {
            WritePlayerInfo(BW, Map);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleAttackPhase(Map, BattleAssets);
        }
    }
}
