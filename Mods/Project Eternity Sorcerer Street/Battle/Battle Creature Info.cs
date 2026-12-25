using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.AnimationScreen;
using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class BattleCreatureInfo
    {
        public CreatureCard Creature;
        public SimpleAnimation Animation;
        public SimpleAnimation EffectAnimation;
        public int PlayerIndex;
        public Player Owner;
        public Team OwnerTeam;
        public Card Item;
        public bool TemporarilyTransformed;
        public CreatureCard OriginalCreature;
        public bool HideBattleCard;
        public string PendingCardDeathAnimationPath;
        public bool DisplacedFromBattle;
        public bool DisplacementResolved;
        public BattleExitDestinations ExitDestination;
        public bool PendingReturnToHand;
        public bool Regenerated;
        public bool RegenerationEligible;
        public bool DefeatReturnSucceeded;
        private List<BaseSkillActivation> ListCompletedBattleResultActivations;
        public bool DamageReceivedIgnoreLandBonus;
        public int DamageReceived;
        public long AttackDamageReceived;
        public long NormalAttackDamageReceived;//Damage taken from every attack of the battle, except scrolls and reflected damage
        public int DamageNeutralizedByOpponent;
        public bool AttackWasNeutralized;
        public int DamageReflectedByOpponent;
        public bool DamageWasCritical;
        public bool DamageWasPenetrating;
        public int ConfusionDamage;
        public int HPBeforeBattle;
        public int LandHP;
        public int BonusHP;
        public int BonusST;
        public int FinalHP => Creature.CurrentHP + LandHP + BonusHP;
        public int FinalST => Math.Max(0, Creature.CurrentST + BonusST);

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
            if (Animation != null && Animation.ActiveAnimation != null)
            {
                Animation.ActiveAnimation.Unload();
            }
            if (EffectAnimation != null)
            {
                EffectAnimation.ActiveAnimation.Unload();
            }
            Creature = null;
            Animation = null;
            EffectAnimation = null;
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
            NormalAttackDamageReceived = 0;
            DamageNeutralizedByOpponent = -1;
            AttackWasNeutralized = false;
            DamageReflectedByOpponent = -1;
            DamageWasCritical = false;
            DamageWasPenetrating = false;
            ConfusionDamage = 0;
            LandHP = 0;
            BonusHP = 0;
            BonusST = 0;
        }

        public void ResetBattleResults()
        {
            PendingCardDeathAnimationPath = null;
            PendingReturnToHand = false;
            TemporarilyTransformed = false;
            OriginalCreature = null;
            Regenerated = false;
            RegenerationEligible = false;
            DefeatReturnSucceeded = false;
            if (ListCompletedBattleResultActivations != null)
            {
                ListCompletedBattleResultActivations.Clear();
            }
        }

        public bool StartBattleResultActivation(BaseSkillActivation Activation)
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
            if (Creature.GetCurrentAbilities(EffectActivationPhases.Battle).BattleDamageProtection)
            {
                return;
            }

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
            return new List<string> { GetAttackAnimationPath(false, out _) };
        }

        public string GetAttackAnimationPath(bool TargetDefends, out string DeathAnimationPath)
        {
            CreatureCard AttackingCreature = Creature;
            if (Item is CreatureCard)
            {
                AttackingCreature = (CreatureCard)Item;
            }
            else if (Item != null)
            {
                ItemCard AttackItem = (ItemCard)Item;
                if (!string.IsNullOrEmpty(AttackItem.ItemActivationAnimationPath))
                {
                    DeathAnimationPath = AttackItem.InvaderDeathAnimationPath;
                    if (TargetDefends)
                    {
                        DeathAnimationPath = AttackItem.DefenderDeathAnimationPath;
                    }
                    return AttackItem.ItemActivationAnimationPath;
                }
            }

            DeathAnimationPath = AttackingCreature.InvaderDeathAnimationPath;
            if (TargetDefends)
            {
                DeathAnimationPath = AttackingCreature.DefenderDeathAnimationPath;
            }
            return AttackingCreature.AttackAnimationPath;
        }
    }
}
