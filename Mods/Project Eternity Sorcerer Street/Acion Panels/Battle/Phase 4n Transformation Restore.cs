using Microsoft.Xna.Framework;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Gives a creature that was transformed for the battle its original card back. The invader is restored first, then the defender, then the remaining items are discarded.</summary>
    public sealed class ActionPanelBattleTransformationRestorePhase : ActionPanelBattle
    {
        private const string PanelName = "BattleTransformationRestorePhase";

        private readonly bool IsInvaderTurn;

        public ActionPanelBattleTransformationRestorePhase(SorcererStreetMap Map, BattleContent BattleAssets, bool IsInvaderTurn)
            : base(Map, PanelName, BattleAssets)
        {
            this.IsInvaderTurn = IsInvaderTurn;
        }

        public override void OnSelect()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (IsInvaderTurn)
            {
                RestoreTransformedCreature(Battle, Battle.InvaderCreature);
            }
            else
            {
                RestoreTransformedCreature(Battle, Battle.DefenderCreature);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (!HasFinishedUpdatingBars(gameTime, Battle))
            {
                return;
            }

            RemoveFromPanelList(this);
            if (IsInvaderTurn)
            {
                AddToPanelListAndSelect(new ActionPanelBattleTransformationRestorePhase(Map, BattleAssets, false));
                return;
            }

            AddToPanelListAndSelect(new ActionPanelBattleItemDiscardPhase(Map, BattleAssets));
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
            return new ActionPanelBattleTransformationRestorePhase(Map, BattleAssets, IsInvaderTurn);
        }

        public static void RestoreTransformedCreature(SorcererStreetBattleContext Battle, BattleCreatureInfo RestoredCreature)
        {
            if (RestoredCreature.TemporarilyTransformed)
            {
                RestoreTemporaryCreature(Battle, RestoredCreature, RestoredCreature.OriginalCreature);
            }

            RestoredCreature.TemporarilyTransformed = false;
            RestoredCreature.OriginalCreature = null;
        }

        private static void RestoreTemporaryCreature(SorcererStreetBattleContext Battle, BattleCreatureInfo Creature, CreatureCard OriginalCreature)
        {
            if (Creature.FinalHP <= 0 || Creature.DisplacedFromBattle || Creature.DefeatReturnSucceeded || Creature.PendingReturnToHand)
            {
                return;
            }

            OriginalCreature.Enchant = Creature.Creature.Enchant;
            OriginalCreature.MaxHP = OriginalCreature.OriginalMaxHP;
            OriginalCreature.CurrentHP = OriginalCreature.OriginalMaxHP;
            OriginalCreature.CurrentST = OriginalCreature.OriginalST;
            Creature.Creature = OriginalCreature;
            if (Creature.Animation != null && Creature.Animation.StaticSprite != null)
            {
                Creature.Animation.StaticSprite = OriginalCreature.sprCard;
            }
            Creature.BonusHP = 0;
            Creature.BonusST = 0;
            Creature.LandHP = 0;
            EnchantHelper.ReapplyCreatureAbilities(Battle, Creature);
            // Reapplying aims the context at the restored creature alone. Aim it back at the battle.
            Battle.SetBattleAbilityOwner(Battle.InvaderCreature, Battle.DefenderCreature);
            OriginalCreature.InitBattleBonuses();
            Battle.BattleSuppression.SuppressMaterializedAbilities(OriginalCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle), Battle.EndBattleAbilitiesAllowed);
        }
    }
}
