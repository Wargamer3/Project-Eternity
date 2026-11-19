using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.AnimationScreen;
using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>One combatant in a battle: its creature, owner, equipped item, and the HP, damage, and displacement totals accumulated so far.</summary>
    public class BattleCreatureInfo
    {
        public CreatureCard Creature;
        public SimpleAnimation Animation;
        public int PlayerIndex;
        public Player Owner;
        public Team OwnerTeam;
        public Card Item;
        public bool HideBattleCard;
        public bool DisplacedFromBattle;
        public bool DisplacementResolved;
        public BattleExitDestinations ExitDestination;
        internal bool PendingReturnToHand;
        internal bool EarlyBattleEffectsApplied;
        internal bool CreatureDefeatRewardsApplied;
        internal bool ItemDefeatRewardsApplied;
        internal bool AfterBattleRewardsApplied;
        internal bool Regenerated;
        internal bool RegenerationEligible;
        internal bool DefeatReturnAttempted;
        internal bool DefeatReturnSucceeded;
        internal bool DefeatTransformResolved;
        internal bool ItemDefeatTransformResolved;
        internal PendingRegenerationDeath RegenerationDeath;
        private List<BaseSkillActivation> ListCompletedBattleResultActivations;
        public bool DamageReceivedIgnoreLandBonus;
        public int DamageReceived;
        public long AttackDamageReceived;
        public int DamageNeutralizedByOpponent;
        public bool AttackWasNeutralized;
        public int DamageReflectedByOpponent;
        public bool DamageWasCritical;
        public bool DamageWasPenetrating;
        public int ConfusionDamage;
        public bool AttackCancelledByConfusion;
        public int LandHP;
        public int BonusHP;
        public int BonusST;
        public int FinalHP => Creature.CurrentHP + LandHP + BonusHP;
        public int FinalST => Creature.CurrentST + BonusST;

        public BattleCreatureInfo()
        {
        }

        public BattleCreatureInfo(CreatureCard Creature, Player Owner, Team OwnerTeam)
        {
            this.Creature = Creature;
            this.Owner = Owner;
            this.OwnerTeam = OwnerTeam;
        }

        public void Reset()
        {
            Animation?.ActiveAnimation?.Unload();
            Creature = null;
            Animation = null;
            PlayerIndex = -1;
            Owner = null;
            OwnerTeam = null;
            Item = null;
            HideBattleCard = false;
            DisplacedFromBattle = false;
            DisplacementResolved = false;
            ExitDestination = BattleExitDestinations.VacantLand;
            ResetBattleResults();
            DamageReceivedIgnoreLandBonus = false;
            DamageReceived = -1;
            AttackDamageReceived = 0;
            DamageNeutralizedByOpponent = -1;
            AttackWasNeutralized = false;
            DamageReflectedByOpponent = -1;
            DamageWasCritical = false;
            DamageWasPenetrating = false;
            ConfusionDamage = 0;
            AttackCancelledByConfusion = false;
            LandHP = 0;
            BonusHP = 0;
            BonusST = 0;
        }

        internal void ResetBattleResults()
        {
            PendingReturnToHand = false;
            EarlyBattleEffectsApplied = false;
            CreatureDefeatRewardsApplied = false;
            ItemDefeatRewardsApplied = false;
            AfterBattleRewardsApplied = false;
            Regenerated = false;
            RegenerationEligible = false;
            DefeatReturnAttempted = false;
            DefeatReturnSucceeded = false;
            DefeatTransformResolved = false;
            ItemDefeatTransformResolved = false;
            RegenerationDeath = null;
            if (ListCompletedBattleResultActivations != null)
            {
                ListCompletedBattleResultActivations.Clear();
            }
        }

        internal bool StartBattleResultActivation(BaseSkillActivation Activation)
        {
            if (ListCompletedBattleResultActivations == null)
            {
                ListCompletedBattleResultActivations = new List<BaseSkillActivation>();
            }
            else if (ListCompletedBattleResultActivations.Contains(Activation))
            {
                return false;
            }

            ListCompletedBattleResultActivations.Add(Activation);
            return true;
        }

        public void ReceiveDamage(int Damage)
        {
            if (DamageReceivedIgnoreLandBonus)
            {
                LandHP = 0;
            }

            if (Damage < BonusHP)
            {
                BonusHP -= Damage;
                return;
            }
            else
            {
                Damage -= BonusHP;
                BonusHP = 0;
            }

            if (Damage < LandHP)
            {
                LandHP -= Damage;
                return;
            }
            else
            {
                Damage -= LandHP;
                LandHP = 0;
            }

            if (Damage < Creature.CurrentHP)
            {
                Creature.CurrentHP -= Damage;
            }
            else
            {
                Creature.CurrentHP = 0;
            }
        }

        public void InstantKill()
        {
            DamageReceivedIgnoreLandBonus = true;
            DamageNeutralizedByOpponent = 0;
            AttackWasNeutralized = false;
            DamageReflectedByOpponent = 0;
            BonusHP = 0;
            LandHP = 0;
            Creature.CurrentHP = 0;
        }

        public List<string> GetAttackAnimationPaths()
        {
            List<string> ListAttackAnimationPath = new List<string>();
            if (Item == null)
            {
                ListAttackAnimationPath.Add(Creature.AttackAnimationPath);
            }
            else if (Item is CreatureCard)
            {
                ListAttackAnimationPath.Add(((CreatureCard)Item).AttackAnimationPath);
            }
            else
            {
                string ItemAnimationPath = ((ItemCard)Item).ItemActivationAnimationPath;
                ListAttackAnimationPath.Add(string.IsNullOrEmpty(ItemAnimationPath) ? Creature.AttackAnimationPath : ItemAnimationPath);
            }

            return ListAttackAnimationPath;
        }
    }

    internal sealed class PendingRegenerationDeath
    {
        public BattleCreatureInfo SelfCreature;
        public CreatureCard OriginalSelfCreature;
        public Card Item;
        public BaseAutomaticSkill Source;
        public BaseSkillActivation Activation;
        public string AnimationPath;
        public bool RequiresLivingSelfCreature;
        public bool Resolved;
    }
}
