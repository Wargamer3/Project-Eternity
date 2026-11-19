using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetBattleContext
    {

        public const string EarlyBattleResultRequirement = "Sorcerer Street Early Battle Result";
        public const string ItemDefeatDamageRequirement = "Sorcerer Street Item Defeat Damage";
        public const string DefeatRewardsRequirement = "Sorcerer Street Defeat Rewards";
        public const string ItemDefeatRewardsRequirement = "Sorcerer Street Item Defeat Rewards";
        public const string LateDefeatRequirement = "Sorcerer Street Late Defeat";

        public BattleCreatureInfo InvaderCreature;
        public BattleCreatureInfo DefenderCreature;
        public BattleCreatureInfo SelfCreature;
        public BattleCreatureInfo OpponentCreature;
        private BattleCreatureInfo InitialFirstAttacker;
        public int BattleNumber;

        public bool InvaderCreatureTemporaryTransformation;
        public bool DefenderCreatureTemporaryTransformation;
        public CreatureCard OriginalInvaderCreature;
        public CreatureCard OriginalDefenderCreature;
        internal bool InvaderDeathRecorded;
        public CreatureCard DeferredDeathCreature;

        public Dictionary<CreatureCard.ElementalAffinity, byte> DicCreatureCountByElementType;
        public List<TerrainSorcererStreet> ListSummonedCreature;
        public List<TerrainSorcererStreet> ListBoostCreature;
        public SorcererStreetTerrainHolder TerrainHolder;
        public TerrainSorcererStreet ActiveTerrain;
        public MovementAlgorithmTile[] ArrayAttackPosition;
        public int TotalCreaturesDestroyed;
        public int CurrentTurn;

        public SpellActivationContext Selection;
        public TerrainSorcererStreet PreviousTerrain;
        public Player EnchantmentSourcePlayer;
        public int LapBonusAmount;

        public EffectActivationPhases EffectActivationPhase;
        public BaseSkillActivation ActiveSkillActivation;
        private BaseAutomaticSkill ActiveSkillSource;
        private Card ActiveSkillItem;
        public bool CanUseEffectsOrAbilities;
        public BattleSuppressionState BattleSuppression;

        public bool BattleItemsCommitted;
        public BattleItemPayment InvaderItemPayment;
        public BattleItemPayment DefenderItemPayment;

        public Rendering.BattleScene Background;
        public int InvaderHPBar;
        public int DefenderHPBar;
        public int InvaderSTBar;
        public int DefenderSTBar;
        internal BattleAbilitySequence AbilitySequence;
        public BattleAbilityPlayback AbilityPlayback;
        public List<BaseEffect> ListActivatedEffect;
        public enum EffectActivationPhases { None, Enchant, Battle }
        public enum BattleExitDestinations { VacantLand, Hand }
        public enum ItemRecyclingDestinations { Hand, Book }

        public bool CanUseBattleEffects
        {
            get
            {
                return CanUseEffectsOrAbilities && BattleSuppression.BattleEffectsAllowed;
            }
        }

        public bool CanUseEndBattleEffects
        {
            get
            {
                return CanUseBattleEffects && EndBattleAbilitiesAllowed;
            }
        }

        internal bool EndBattleAbilitiesAllowed
        {
            get
            {
                return !GetGlobalAbilities().DisableEndBattleAbilities;
            }
        }

        public SorcererStreetBattleContext()
        {
            CanUseEffectsOrAbilities = true;
            BattleSuppression = new BattleSuppressionState(true);
            AbilitySequence = new BattleAbilitySequence(this);
            AbilityPlayback = new BattleAbilityPlayback(this, AbilitySequence);

            SelfCreature = new BattleCreatureInfo();
            OpponentCreature = new BattleCreatureInfo();
            ListBoostCreature = new List<TerrainSorcererStreet>();
            ListActivatedEffect = new List<BaseEffect>();
        }

        // Capture activation inputs while retaining the game objects that the effect changes.
        public SorcererStreetBattleContext(SorcererStreetBattleContext Source)
            : this()
        {
            InvaderCreature = Source.InvaderCreature;
            DefenderCreature = Source.DefenderCreature;
            SelfCreature = Source.SelfCreature;
            OpponentCreature = Source.OpponentCreature;
            ActiveTerrain = Source.ActiveTerrain;
            PreviousTerrain = Source.PreviousTerrain;
            EnchantmentSourcePlayer = Source.EnchantmentSourcePlayer;
            LapBonusAmount = Source.LapBonusAmount;
            EffectActivationPhase = Source.EffectActivationPhase;
            Selection = Source.Selection;
            ActiveSkillActivation = Source.ActiveSkillActivation;
            ActiveSkillSource = Source.ActiveSkillSource;
            ActiveSkillItem = Source.ActiveSkillItem;
            TerrainHolder = Source.TerrainHolder;
            ListSummonedCreature = Source.ListSummonedCreature;
            DicCreatureCountByElementType = Source.DicCreatureCountByElementType;
            TotalCreaturesDestroyed = Source.TotalCreaturesDestroyed;
            CurrentTurn = Source.CurrentTurn;
        }

        public GlobalCreatureAbilities GetGlobalAbilities()
        {
            return GlobalCreatureAbilities.GetAllActiveGlobalAbilities(ListSummonedCreature);
        }

        public SpellActivationContext RequireSelection()
        {
            if (Selection == null)
            {
                throw new InvalidOperationException("This effect requires confirmed spell targets.");
            }
            return Selection;
        }

        public void RestoreActivation(SorcererStreetBattleContext Previous)
        {
            InvaderCreature = Previous.InvaderCreature;
            DefenderCreature = Previous.DefenderCreature;
            SelfCreature = Previous.SelfCreature;
            OpponentCreature = Previous.OpponentCreature;
            ActiveTerrain = Previous.ActiveTerrain;
            PreviousTerrain = Previous.PreviousTerrain;
            EnchantmentSourcePlayer = Previous.EnchantmentSourcePlayer;
            LapBonusAmount = Previous.LapBonusAmount;
            EffectActivationPhase = Previous.EffectActivationPhase;
            Selection = Previous.Selection;
            ActiveSkillActivation = Previous.ActiveSkillActivation;
            ActiveSkillSource = Previous.ActiveSkillSource;
            ActiveSkillItem = Previous.ActiveSkillItem;
            TerrainHolder = Previous.TerrainHolder;
            ListSummonedCreature = Previous.ListSummonedCreature;
            DicCreatureCountByElementType = Previous.DicCreatureCountByElementType;
            TotalCreaturesDestroyed = Previous.TotalCreaturesDestroyed;
            CurrentTurn = Previous.CurrentTurn;
        }

        public void Reset()
        {
            Selection = null;
            PreviousTerrain = null;
            EnchantmentSourcePlayer = null;
            LapBonusAmount = 0;
            ResetBattleItemPayments();
            InitialFirstAttacker = null;
            BattleSuppression = new BattleSuppressionState(true);
            ClearAbilityAnimations();
            AbilitySequence.Reset();
            AbilityPlayback.Reset();
            CanUseEffectsOrAbilities = true;

            if (SelfCreature != null)
            {
                SelfCreature.Reset();
            }
            if (OpponentCreature != null)
            {
                OpponentCreature.Reset();
            }
            SelfCreature = null;
            OpponentCreature = null;
            InvaderCreature = null;
            DefenderCreature = null;
            InvaderCreatureTemporaryTransformation = false;
            DefenderCreatureTemporaryTransformation = false;
            OriginalInvaderCreature = null;
            OriginalDefenderCreature = null;
            DeferredDeathCreature = null;
            EffectActivationPhase = EffectActivationPhases.None;
            ListBoostCreature.Clear();
            ListActivatedEffect.Clear();
            ActiveTerrain = null;
            if (Background != null)
            {
                Background.Dispose();
            }
            Background = null;
        }

        internal void SetBattlefield(SorcererStreetMap Map, TerrainSorcererStreet Destination)
        {
            TerrainHolder = Map.TerrainHolder;
            DicCreatureCountByElementType = Map.DicCreatureCountByElementType;
            ListSummonedCreature = Map.ListSummonedCreature;
            TotalCreaturesDestroyed = Map.TotalCreaturesDestroyed;
            CurrentTurn = Map.GameTurn;
            ActiveTerrain = Destination;
            ListBoostCreature = BattlePreparationSequence.GetBoostCreatures(Map.ListSummonedCreature);
        }

        public void SetBeforeBattle(BattleCreatureInfo InvaderCreature, BattleCreatureInfo DefenderCreature)
        {
            SetBeforeBattle(InvaderCreature, DefenderCreature, BattleNumber + 1);
        }

        internal void SetBeforeBattle(BattleCreatureInfo InvaderCreature, BattleCreatureInfo DefenderCreature, int BattleNumber)
        {
            if (InvaderCreature == null || InvaderCreature.Creature == null || DefenderCreature == null || DefenderCreature.Creature == null)
            {
                throw new InvalidOperationException("SetBeforeBattle requires initialized invader and defender creatures.");
            }

            InvaderCreature.HideBattleCard = DefenderCreature.HideBattleCard = false;
            InvaderCreature.DisplacedFromBattle = DefenderCreature.DisplacedFromBattle = false;
            InvaderCreature.DisplacementResolved = DefenderCreature.DisplacementResolved = false;
            InvaderCreature.ExitDestination = DefenderCreature.ExitDestination = BattleExitDestinations.VacantLand;
            InvaderCreature.ResetBattleResults();
            DefenderCreature.ResetBattleResults();
            InvaderDeathRecorded = false;
            ResetBattleItemPayments();
            InitialFirstAttacker = null;
            InvaderCreatureTemporaryTransformation = false;
            DefenderCreatureTemporaryTransformation = false;
            OriginalInvaderCreature = null;
            OriginalDefenderCreature = null;
            ClearAbilityAnimations();
            AbilitySequence.Reset();
            AbilityPlayback.Reset();
            EnchantHelper.ReapplyCreatureAbilities(this, InvaderCreature);
            EnchantHelper.ReapplyCreatureAbilities(this, DefenderCreature);
            SetPreparedCombatants(InvaderCreature, DefenderCreature, BattleNumber);
        }

        internal void SetPreparedCombatants(BattleCreatureInfo InvaderCreature, BattleCreatureInfo DefenderCreature, int BattleNumber)
        {
            this.BattleNumber = BattleNumber;
            this.InvaderCreature = InvaderCreature;
            this.DefenderCreature = DefenderCreature;
            EffectActivationPhase = EffectActivationPhases.Battle;

            SelfCreature = InvaderCreature;
            OpponentCreature = DefenderCreature;
            SelfCreature.AttackDamageReceived = 0;
            OpponentCreature.AttackDamageReceived = 0;

            SelfCreature.Creature.InitBattleBonuses();
            OpponentCreature.Creature.InitBattleBonuses();
            BattleSuppression = BattleSuppressionState.Capture(InvaderCreature, DefenderCreature);
            bool EndBattleAbilitiesAllowedNow = EndBattleAbilitiesAllowed;
            BattleSuppression.SuppressMaterializedAbilities(SelfCreature.Creature.GetCurrentAbilities(EffectActivationPhases.Battle), EndBattleAbilitiesAllowedNow);
            BattleSuppression.SuppressMaterializedAbilities(OpponentCreature.Creature.GetCurrentAbilities(EffectActivationPhases.Battle), EndBattleAbilitiesAllowedNow);
        }

        public void SetCreatures(BattleCreatureInfo SelfCreature, BattleCreatureInfo OpponentCreature)
        {
            if (SelfCreature == null || OpponentCreature == null)
            {
                throw new InvalidOperationException("SetCreatures requires initialized combatant wrappers. Call SetBeforeBattle or InitializeForMapEffects first.");
            }
            this.SelfCreature = SelfCreature;
            this.OpponentCreature = OpponentCreature;
        }

        public void RequireCreatureContext()
        {
            if (SelfCreature == null || SelfCreature.Creature == null || OpponentCreature == null || OpponentCreature.Creature == null)
            {
                throw new InvalidOperationException("This operation requires initialized creatures. Call SetBeforeBattle or InitializeForMapEffects first.");
            }
        }

        private void RequireBattleCreature(BattleCreatureInfo Combatant)
        {
            if (EffectActivationPhase != EffectActivationPhases.Battle || InvaderCreature == null || DefenderCreature == null || Combatant == null || Combatant != InvaderCreature
                && Combatant != DefenderCreature)
            {
                throw new InvalidOperationException("This operation requires an active battle combatant.");
            }
        }

        public void ActivateSkill(SkillActivationContext CollectedSkills)
        {
            if (SelfCreature == null)
            {
                return;
            }

            ActivateSkill(CollectedSkills.DicSkillActivation, CollectedSkills.CreatureEnchant, CollectedSkills.PlayerEnchant, CollectedSkills.SkillSourceItem, CollectedSkills.SkillSourceCreature, CollectedSkills.RequirementName);
        }

        public void ActivateSkill(Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation)
        {
            ActivateSkill(DicSkillActivation, null, null, null, null, null);
        }

        private void ActivateSkill(Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation, Enchant CreatureEnchant, Enchant PlayerEnchant, Card SkillSourceItem,
            CreatureCard SkillSourceCreature, string RequirementName)
        {
            bool InBattle = EffectActivationPhase == EffectActivationPhases.Battle && InvaderCreature != null && DefenderCreature != null;
            string InvaderOrder = null;
            string DefenderOrder = null;
            if (InBattle)
            {
                InvaderOrder = GetAttackOrderAnimation(InvaderCreature);
                DefenderOrder = GetAttackOrderAnimation(DefenderCreature);
            }
            foreach (KeyValuePair<BaseAutomaticSkill, List<BaseSkillActivation>> SkillWithActivations in DicSkillActivation)
            {
                BaseAutomaticSkill AutomaticSkill = SkillWithActivations.Key;
                foreach (BaseSkillActivation SkillActivation in SkillWithActivations.Value)
                {
                    if (SkillSourceItem != null && (SelfCreature.Item != SkillSourceItem || !SkillSourceItem.ListActiveSkill.Contains(AutomaticSkill)))
                    {
                        break;
                    }
                    if (CreatureEnchant != null && AutomaticSkill == CreatureEnchant.Skill)
                    {
                        if (CreatureEnchant != SelfCreature.Creature.Enchant)
                        {
                            break;
                        }
                    }
                    else if (PlayerEnchant != null && AutomaticSkill == PlayerEnchant.Skill)
                    {
                        if (SelfCreature.Owner == null || PlayerEnchant != SelfCreature.Owner.Enchant)
                        {
                            break;
                        }
                    }
                    else if (SkillSourceCreature != null && SkillSourceCreature != SelfCreature.Creature)
                    {
                        break;
                    }
                    ActivateSkill(AutomaticSkill, SkillActivation, CreatureEnchant, PlayerEnchant, SkillSourceItem, RequirementName);
                }
            }
            if (InBattle)
            {
                QueueChangedAttackOrder(InvaderCreature, InvaderOrder);
                QueueChangedAttackOrder(DefenderCreature, DefenderOrder);
            }
        }

        internal void ActivateCreatureEnchant(Enchant CreatureEnchant, string RequirementName, bool Force)
        {
            BaseAutomaticSkill EnchantSkill = CreatureEnchant.Skill;
            BaseAutomaticSkill PreviousSkill = ActiveSkillSource;
            ActiveSkillSource = EnchantSkill;
            try
            {
                foreach (BaseSkillActivation Activation in EnchantSkill.GetAvailableActivation(RequirementName))
                {
                    if (Force)
                    {
                        Activation.ForceActivate(EnchantSkill.Name);
                    }
                    else
                    {
                        Activation.Activate(EnchantSkill.Name);
                    }
                }
            }
            finally
            {
                ActiveSkillSource = PreviousSkill;
            }
        }

        private void ActivateBattleResultSkill(BaseAutomaticSkill Skill, BaseSkillActivation Activation, SkillActivationContext SkillSource, string RequirementName)
        {
            string InvaderOrder = GetAttackOrderAnimation(InvaderCreature);
            string DefenderOrder = GetAttackOrderAnimation(DefenderCreature);
            ActivateSkill(Skill, Activation, SkillSource.CreatureEnchant, SkillSource.PlayerEnchant, SkillSource.SkillSourceItem, RequirementName);
            QueueChangedAttackOrder(InvaderCreature, InvaderOrder);
            QueueChangedAttackOrder(DefenderCreature, DefenderOrder);
        }

        private void ActivateSkill(BaseAutomaticSkill Skill, BaseSkillActivation Activation, Enchant CreatureEnchant, Enchant PlayerEnchant, Card SkillSourceItem, string ResultRequirement)
        {
            bool InBattle = EffectActivationPhase == EffectActivationPhases.Battle && InvaderCreature != null && DefenderCreature != null;
            bool BattleEnd = ActivationHasRequirement(Activation, BattleAttackRules.BattleEndRequirement);
            bool CreatureEnchantAtBattleEnd = ResultRequirement == BattleAttackRules.BattleEndRequirement && CreatureEnchant != null && Skill == CreatureEnchant.Skill;
            bool AfterBattleSkill = ResultRequirement == EarlyBattleResultRequirement || ResultRequirement == ItemDefeatDamageRequirement || ResultRequirement == LateDefeatRequirement
                || ResultRequirement == DefeatRewardsRequirement || ResultRequirement == ItemDefeatRewardsRequirement || ResultRequirement == BattleAttackRules.BattleEndRequirement;
            if (AfterBattleSkill && !InBattle)
            {
                return;
            }
            if (InBattle && (SelfCreature.DisplacedFromBattle || !CanUseEffectsOrAbilities || (!CreatureEnchantAtBattleEnd
                && !BattleSuppression.AllowsActivation(Activation, EndBattleAbilitiesAllowed))))
            {
                return;
            }

            BaseSkillActivation PreviousSkillActivation = ActiveSkillActivation;
            BaseAutomaticSkill PreviousAutomaticSkill = ActiveSkillSource;
            Card PreviousSkillSourceItem = ActiveSkillItem;
            ActiveSkillActivation = Activation;
            ActiveSkillSource = Skill;
            ActiveSkillItem = SkillSourceItem;
            try
            {
                if (AfterBattleSkill && !CanRunCollectedBattleSkill(ResultRequirement, CreatureEnchant, PlayerEnchant, CreatureEnchantAtBattleEnd))
                {
                    return;
                }

                bool EarlyBattleResult = ResultRequirement == EarlyBattleResultRequirement;
                if (InBattle && (BattleEnd || EarlyBattleResult || ResultRequirement == ItemDefeatDamageRequirement || ResultRequirement == LateDefeatRequirement))
                {
                    if (!SelfCreature.StartBattleResultActivation(Activation))
                    {
                        return;
                    }

                    if (EarlyBattleResult)
                    {
                        SelfCreature.EarlyBattleEffectsApplied = true;
                    }
                }
                if (!AfterBattleSkill)
                {
                    Activation.Activate(Skill.Name);
                    return;
                }

                for (int E = 0; E < Activation.ListEffect.Count; ++E)
                {
                    foreach (AutomaticSkillTargetType EffectTarget in Activation.ListEffectTargetReal[E])
                    {
                        if (!CanRunCollectedBattleSkill(ResultRequirement, CreatureEnchant, PlayerEnchant, CreatureEnchantAtBattleEnd))
                        {
                            return;
                        }
                        if (EffectTarget.CanExecuteEffectOnTarget(Activation.ListEffect[E]))
                        {
                            EffectTarget.ExecuteAndAddEffectToTarget(Activation.ListEffect[E], Skill.Name);
                        }
                    }
                }
            }
            finally
            {
                ActiveSkillActivation = PreviousSkillActivation;
                ActiveSkillSource = PreviousAutomaticSkill;
                ActiveSkillItem = PreviousSkillSourceItem;
            }
        }

        private static string GetAttackOrderAnimation(BattleCreatureInfo Creature)
        {
            CardAbilities Abilities = Creature.Creature.GetCurrentAbilities(EffectActivationPhases.Battle);
            if (Abilities.AttackLast)
            {
                return "Sorcerer Street/Attack Last Ability 3D";
            }
            if (Abilities.AttackFirst)
            {
                return "Sorcerer Street/Attack First Ability 3D";
            }
            return null;
        }

        private void QueueChangedAttackOrder(BattleCreatureInfo Creature, string Previous)
        {
            string Current = GetAttackOrderAnimation(Creature);
            if (Current != null && Current != Previous)
            {
                AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(Creature, Current));
            }
        }

        public void QueueItemInteraction(Card Item, BattleCreatureInfo Victim, BattleCreatureInfo Recipient = null)
        {
            if (Item == null)
            {
                throw new ArgumentNullException(nameof(Item));
            }
            if (Victim == null)
            {
                throw new ArgumentNullException(nameof(Victim));
            }
            if (EffectActivationPhase != EffectActivationPhases.Battle || InvaderCreature == null || DefenderCreature == null)
            {
                return;
            }
            if ((Victim != InvaderCreature && Victim != DefenderCreature) || (Recipient != null && Recipient != InvaderCreature && Recipient != DefenderCreature))
            {
                throw new InvalidOperationException("Item presentation requires the active battle combatants.");
            }
            string AnimationPath = "Sorcerer Street/Item Theft Ability";
            if (Recipient == null)
            {
                AnimationPath = "Sorcerer Street/Item Destruction Ability";
            }
            AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(Victim, AnimationPath, Item, Recipient));
        }

        public void ClearAbilityAnimations()
        {
            AbilityPlayback.ClearAnimations();
        }

        public void QueueCreatureStatus(CreatureCard Target, string AttackAnimationPath)
        {
            if (EffectActivationPhase != EffectActivationPhases.Battle)
            {
                return;
            }

            RequireCreatureContext();
            CardAbilities SelfCreatureAbilities = SelfCreature.Creature.GetCurrentAbilities(EffectActivationPhases.Battle);
            bool HoldingScroll = false;

            ItemCard EquippedItem = SelfCreature.Item as ItemCard;
            if (EquippedItem != null && EquippedItem.ItemType == ItemCard.ItemTypes.Scrolls)
            {
                HoldingScroll = true;
            }
            if (SelfCreatureAbilities.ScrollAttack || IsBattleParalyzed(SelfCreature) || HoldingScroll)
            {
                return;
            }

            BattleCreatureInfo Victim = null;
            if (Target == SelfCreature.Creature)
            {
                Victim = SelfCreature;
            }
            else if (Target == OpponentCreature.Creature)
            {
                Victim = OpponentCreature;
            }

            AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(Victim, AttackAnimationPath));
        }

        public void GrantBattleRegeneration()
        {
            RequireCreatureContext();
            if (EffectActivationPhase != EffectActivationPhases.Battle || InvaderCreature == null || DefenderCreature == null)
            {
                throw new InvalidOperationException("Global battle regeneration requires an active battle.");
            }
            foreach (TerrainSorcererStreet Territory in ListSummonedCreature)
            {
                if (Territory != null && Territory.DefendingCreature != null && !Territory.DefendingCreature.IsParalyzed(EffectActivationPhases.Enchant))
                {
                    Territory.DefendingCreature.GlobalAbilities.BattleRegeneration = true;
                    return;
                }
            }
            throw new InvalidOperationException("Battle regeneration requires a stationed creature.");
        }

        public bool CanReplaceDefeatedCreature(BattleCreatureInfo DefeatedCreature, out Card SourceItem)
        {
            SourceItem = null;
            if (!CanUseEndBattleEffects)
            {
                return false;
            }
            RequireBattleCreature(DefeatedCreature);

            if (DefeatedCreature.FinalHP > 0 || IsBattleParalyzed(DefeatedCreature) || DefeatedCreature.DefeatReturnSucceeded || !HasCurrentSkillActivation(DefeatedCreature)
                || !ActivationHasRequirement(ActiveSkillActivation, LateDefeatRequirement))
            {
                return false;
            }

            if (ActiveSkillItem != null)
            {
                if (DefeatedCreature.ItemDefeatTransformResolved)
                {
                    return false;
                }
                SourceItem = ActiveSkillItem;
                return true;
            }

            return !DefeatedCreature.DefeatTransformResolved;
        }

        public void RecordDefeatReplacement(BattleCreatureInfo TransformedCombatant, CreatureCard Original, Card SourceItem)
        {
            if (TransformedCombatant == InvaderCreature)
            {
                InvaderCreatureTemporaryTransformation = false;
                OriginalInvaderCreature = null;
            }
            else
            {
                DefenderCreatureTemporaryTransformation = false;
                OriginalDefenderCreature = null;
            }
            TransformedCombatant.DefeatTransformResolved = true;
            if (SourceItem != null)
            {
                TransformedCombatant.ItemDefeatTransformResolved = true;
            }
        }

        public bool CanReturnDefeatedCreature(BattleCreatureInfo DefeatedCreature)
        {
            if (!CanUseEndBattleEffects)
            {
                return false;
            }
            RequireCreatureContext();
            if (EffectActivationPhase != EffectActivationPhases.Battle || InvaderCreature == null || DefenderCreature == null)
            {
                throw new InvalidOperationException("Creature defeat return requires an active battle.");
            }
            RequireBattleCreature(DefeatedCreature);
            if (ActiveSkillActivation == null || ActiveSkillSource == null || !ActivationHasRequirement(ActiveSkillActivation, "Sorcerer Street Late Defeat")
                || !DefeatedCreature.Creature.ListActiveSkill.Contains(ActiveSkillSource) || !ActiveSkillSource.CurrentSkillLevel.ListActivation.Contains(ActiveSkillActivation)
                || DefeatedCreature.FinalHP > 0 || IsBattleParalyzed(DefeatedCreature) || DefeatedCreature.DefeatReturnAttempted)
            {
                return false;
            }
            if (DefeatedCreature.Owner == null)
            {
                throw new InvalidOperationException("Returning a battle creature requires its retained owner.");
            }
            return true;
        }

        public void RecordDefeatedCreatureReturn(BattleCreatureInfo DefeatedCreature, bool Returned)
        {
            DefeatedCreature.DefeatReturnAttempted = true;
            if (Returned)
            {
                DefeatedCreature.DefeatReturnSucceeded = true;
            }
        }

        private static bool IsBattleParalyzed(BattleCreatureInfo Creature)
        {
            return Creature.Creature.IsParalyzed(EffectActivationPhases.Battle);
        }

        private static bool ActivationHasRequirement(BaseSkillActivation Activation, string RequirementName)
        {
            for (int R = 0; R < Activation.ListRequirement.Count; R++)
            {
                if (Activation.ListRequirement[R].SkillRequirementName == RequirementName)
                {
                    return true;
                }
            }
            return false;
        }

        public bool ResolvePostRegenerationDeaths(BattleCreatureInfo Regenerator = null)
        {
            if (!CanUseEndBattleEffects)
            {
                return false;
            }
            RequireCreatureContext();
            if (EffectActivationPhase != EffectActivationPhases.Battle || InvaderCreature == null || DefenderCreature == null)
            {
                throw new InvalidOperationException("Post-regeneration deaths require an active battle.");
            }
            bool Resolved = false;
            if (Regenerator == null || Regenerator == InvaderCreature)
            {
                if (ApplyPendingRegenerationDeath(InvaderCreature))
                {
                    Resolved = true;
                }
            }
            if (Regenerator == null || Regenerator == DefenderCreature)
            {
                if (ApplyPendingRegenerationDeath(DefenderCreature))
                {
                    Resolved = true;
                }
            }
            return Resolved;
        }

        private bool ApplyPendingRegenerationDeath(BattleCreatureInfo Victim)
        {
            PendingRegenerationDeath Request = Victim.RegenerationDeath;
            if (Request == null || Request.Resolved)
            {
                return false;
            }
            if (Request.SelfCreature.Creature != Request.OriginalSelfCreature)
            {
                return false;
            }
            if (Request.Item != null && Request.SelfCreature.Item != Request.Item)
            {
                return false;
            }
            if (Request.Source != null)
            {
                bool SourceStillActive;
                if (Request.Item != null)
                {
                    SourceStillActive = Request.Item.ListActiveSkill.Contains(Request.Source);
                }
                else
                {
                    SourceStillActive = Request.SelfCreature.Creature.ListActiveSkill.Contains(Request.Source);
                }
                if (!SourceStillActive || !Request.Source.CurrentSkillLevel.ListActivation.Contains(Request.Activation))
                {
                    return false;
                }
            }
            if (Request.RequiresLivingSelfCreature && Request.SelfCreature.FinalHP <= 0)
            {
                return false;
            }
            if (Victim.FinalHP <= 0 || IsBattleParalyzed(Request.SelfCreature) || !Victim.RegenerationEligible)
            {
                return false;
            }

            Request.Resolved = true;
            Victim.InstantKill();
            if (Request.Item != null)
            {
                AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(Request.SelfCreature, "Sorcerer Street/Corrosive Knife Activation Ability 3D", Request.Item));
            }
            if (!string.IsNullOrEmpty(Request.AnimationPath))
            {
                AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(Victim, Request.AnimationPath));
            }
            return true;
        }

        public bool ResolveBattleRegeneration(BattleCreatureInfo Victim)
        {
            if (!CanUseEndBattleEffects)
            {
                return false;
            }
            if (EffectActivationPhase != EffectActivationPhases.Battle || InvaderCreature == null || DefenderCreature == null || (Victim != InvaderCreature && Victim != DefenderCreature))
            {
                throw new InvalidOperationException("Regeneration requires an active battle combatant.");
            }
            CreatureCard Creature = Victim.Creature;
            CardAbilities Abilities = Creature.GetCurrentAbilities(EffectActivationPhases.Battle);
            bool CanRegenerate = GetGlobalAbilities().BattleRegeneration || Abilities.Regenerate && !IsBattleParalyzed(Victim);
            if (!CanRegenerate || Creature.CurrentHP <= 0)
            {
                return false;
            }
            Victim.RegenerationEligible = true;
            if (Creature.CurrentHP >= Creature.MaxHP || Victim.Regenerated)
            {
                return false;
            }
            Victim.Regenerated = true;
            Creature.CurrentHP = Creature.MaxHP;
            AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(Victim, "Sorcerer Street/Regeneration Ability 3D"));
            return true;
        }

        public List<SkillActivationContext> GetAvailableActivation(string RequirementName)
        {
            RequireCreatureContext();
            List<SkillActivationContext> ListSkillActivation = new List<SkillActivationContext>();

            bool InBattle = EffectActivationPhase == EffectActivationPhases.Battle;
            if (InBattle && (SelfCreature.DisplacedFromBattle || !CanUseEffectsOrAbilities))
            {
                return ListSkillActivation;
            }

            bool BattleAbilitiesAllowed = !InBattle || BattleSuppression.AllowsRequirement(RequirementName, EndBattleAbilitiesAllowed);
            CreatureCard SourceCreature = SelfCreature.Creature;
            Enchant CreatureEnchant = SourceCreature.Enchant;
            bool CreatureEnchantAtBattleEnd = RequirementName == BattleAttackRules.BattleEndRequirement && CreatureEnchant != null;
            if (!BattleAbilitiesAllowed && !CreatureEnchantAtBattleEnd)
            {
                return ListSkillActivation;
            }

            Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation;
            if (BattleAbilitiesAllowed)
            {
                DicSkillActivation = SourceCreature.GetAvailableActivation(RequirementName);
            }
            else
            {
                DicSkillActivation = new Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>>();
            }
            if (CreatureEnchant != null && CreatureEnchant.Skill != null)
            {
                List<BaseSkillActivation> Activations = CreatureEnchant.Skill.GetAvailableActivation(RequirementName);
                if (Activations != null && Activations.Count > 0)
                {
                    DicSkillActivation.Add(CreatureEnchant.Skill, Activations);
                }
            }

            Enchant PlayerEnchant = null;
            if (SelfCreature.Owner != null)
            {
                PlayerEnchant = SelfCreature.Owner.Enchant;
            }
            if (BattleAbilitiesAllowed && PlayerEnchant != null && PlayerEnchant.Skill != null)
            {
                List<BaseSkillActivation> Activations = PlayerEnchant.Skill.GetAvailableActivation(RequirementName);
                if (Activations != null && Activations.Count > 0)
                {
                    DicSkillActivation.Add(PlayerEnchant.Skill, Activations);
                }
            }

            if (DicSkillActivation.Count > 0)
            {
                ListSkillActivation.Add(new SkillActivationContext(null, DicSkillActivation, SourceCreature, CreatureEnchant, PlayerEnchant, RequirementName));
            }

            if (BattleAbilitiesAllowed && SelfCreature.Item != null)
            {
                Card SourceItem = SelfCreature.Item;
                Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicItemSkillActivation = SourceItem.GetAvailableActivation(RequirementName);
                if (DicItemSkillActivation.Count > 0)
                {
                    ListSkillActivation.Add(new SkillActivationContext(SourceItem, DicItemSkillActivation, null, null, null, RequirementName));
                }
            }

            return ListSkillActivation;
        }

        public List<SkillActivationContext> GetBoostActivation(string RequirementName)
        {
            List<SkillActivationContext> ListSkillActivation = new List<SkillActivationContext>();
            if (EffectActivationPhase == EffectActivationPhases.Battle && (SelfCreature.DisplacedFromBattle || !CanUseBattleEffects
                || !BattleSuppression.AllowsRequirement(RequirementName, EndBattleAbilitiesAllowed)))
            {
                return ListSkillActivation;
            }

            foreach (TerrainSorcererStreet ActiveCreature in ListBoostCreature)
            {
                Dictionary<BaseAutomaticSkill, List<BaseSkillActivation>> DicSkillActivation = ActiveCreature.DefendingCreature.GetAvailableActivation(RequirementName);
                if (DicSkillActivation.Count > 0)
                {
                    ListSkillActivation.Add(new SkillActivationContext(null, DicSkillActivation, null, null, null, RequirementName));
                }
            }

            return ListSkillActivation;
        }

        public int CountCreaturesByName(string CreatureName)
        {
            int CreatureCount = 0;

            foreach (TerrainSorcererStreet ActiveCreature in ListSummonedCreature)
            {
                if (ActiveCreature.DefendingCreature.Name.ToLower() == CreatureName)
                {
                    CreatureCount++;
                }
            }

            return CreatureCount;
        }

        /// <summary>
        /// Starts a map-effect context with fresh combatant state. Creature cards may be null for player-only effects.
        /// </summary>
        public void InitializeForMapEffects(SorcererStreetMap Map, CreatureCard SelfCreature, int SelfPlayerIndex, TerrainSorcererStreet ActiveTerrain, CreatureCard OpponentCreature,
            int OpponentPlayerIndex)
        {
            SetMapEffectTarget(Map, SelfCreature, SelfPlayerIndex, ActiveTerrain, OpponentCreature, OpponentPlayerIndex);
            ResetBattleItemPayments();
            InitialFirstAttacker = null;
            CanUseEffectsOrAbilities = true;
            BattleSuppression = new BattleSuppressionState(true);
            InvaderCreature = null;
            DefenderCreature = null;
            InvaderCreatureTemporaryTransformation = false;
            DefenderCreatureTemporaryTransformation = false;
            OriginalInvaderCreature = null;
            OriginalDefenderCreature = null;
            ListBoostCreature.Clear();
            Background = null;
            ArrayAttackPosition = null;
        }

        public void SetMapEffectTarget(SorcererStreetMap Map, CreatureCard SelfCreature, int SelfPlayerIndex, TerrainSorcererStreet ActiveTerrain, CreatureCard OpponentCreature,
            int OpponentPlayerIndex)
        {
            if (Map == null)
            {
                throw new ArgumentNullException(nameof(Map));
            }
            BattleCreatureInfo Self = CreateMapCreatureInfo(Map, SelfCreature, SelfPlayerIndex);
            BattleCreatureInfo Opponent = CreateMapCreatureInfo(Map, OpponentCreature, OpponentPlayerIndex);

            this.SelfCreature = Self;
            this.OpponentCreature = Opponent;
            Selection = null;
            PreviousTerrain = null;
            EnchantmentSourcePlayer = null;
            LapBonusAmount = 0;
            TerrainHolder = Map.TerrainHolder;
            EffectActivationPhase = EffectActivationPhases.Enchant;
            this.DicCreatureCountByElementType = Map.DicCreatureCountByElementType;
            this.ListSummonedCreature = Map.ListSummonedCreature;
            this.TotalCreaturesDestroyed = Map.TotalCreaturesDestroyed;
            this.CurrentTurn = Map.GameTurn;
            this.ActiveTerrain = ActiveTerrain;

        }

        private static BattleCreatureInfo CreateMapCreatureInfo(SorcererStreetMap Map, CreatureCard Creature, int PlayerIndex)
        {
            if (PlayerIndex < 0 || PlayerIndex >= Map.ListPlayer.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(PlayerIndex), PlayerIndex, "Map-effect owner must be a player on the map.");
            }
            Player Owner = Map.ListPlayer[PlayerIndex];
            Team OwnerTeam;
            if (!Map.DicTeam.TryGetValue(Owner.TeamIndex, out OwnerTeam))
            {
                throw new InvalidOperationException("Map-effect owner has no initialized team.");
            }
            return new BattleCreatureInfo(Creature, Owner, OwnerTeam) { PlayerIndex = PlayerIndex };
        }

        public void ResolveBattleHandReturn(BattleCreatureInfo DisplacedCreature, SorcererStreetBattleParams Params)
        {
            if (DisplacedCreature == null || !DisplacedCreature.DisplacedFromBattle || DisplacedCreature.DisplacementResolved || DisplacedCreature.ExitDestination != BattleExitDestinations.Hand)
            {
                return;
            }
            DisplacedCreature.DisplacementResolved = true;
            if (DisplacedCreature.Owner.ListCardInHand.Count < 6)
            {
                CreatureCard Returned = (CreatureCard)DisplacedCreature.Creature.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                Returned.Enchant = null;
                Returned.ClearAbilities();
                DisplacedCreature.Owner.ListCardInHand.Add(Returned);
            }
            else
            {
                DisplacedCreature.Creature.CurrentHP = 0;
                if (Params.Map != null)
                {
                    Params.Map.RecordCreatureDeath(DisplacedCreature.Creature);
                }
                else
                {
                    TotalCreaturesDestroyed++;
                }
            }
        }

        private bool HasCurrentSkillActivation(BattleCreatureInfo SkillUser)
        {
            if (ActiveSkillSource == null || ActiveSkillActivation == null || !ActiveSkillSource.CurrentSkillLevel.ListActivation.Contains(ActiveSkillActivation))
            {
                return false;
            }

            if (ActiveSkillItem != null)
            {
                return SkillUser.Item == ActiveSkillItem && ActiveSkillItem.ListActiveSkill.Contains(ActiveSkillSource);
            }

            return SkillUser.Creature.ListActiveSkill.Contains(ActiveSkillSource);
        }

        public bool CanCreatureUseEffect(CreatureCard ActiveCreature, EffectActivationPhases Phase)
        {
            if (Phase == EffectActivationPhases.Battle)
            {
                return CanUseBattleEffects && !ActiveCreature.IsParalyzed(EffectActivationPhases.Battle);
            }

            return !ActiveCreature.IsParalyzed(EffectActivationPhases.Enchant);
        }

        private bool CanRunCollectedBattleSkill(string RequirementName, Enchant CreatureEnchant, Enchant PlayerEnchant, bool CreatureEnchantAtBattleEnd)
        {
            if (EffectActivationPhase != EffectActivationPhases.Battle || SelfCreature.DisplacedFromBattle || (SelfCreature != InvaderCreature && SelfCreature != DefenderCreature)
                || !CanUseEffectsOrAbilities || (!CreatureEnchantAtBattleEnd && !CanCreatureUseEffect(SelfCreature.Creature, EffectActivationPhases.Battle)))
            {
                return false;
            }

            if (CreatureEnchant != null && ActiveSkillSource == CreatureEnchant.Skill)
            {
                if (SelfCreature.Creature.Enchant != CreatureEnchant)
                {
                    return false;
                }
            }
            else if (PlayerEnchant != null && ActiveSkillSource == PlayerEnchant.Skill)
            {
                if (SelfCreature.Owner.Enchant != PlayerEnchant)
                {
                    return false;
                }
            }
            else if (!HasCurrentSkillActivation(SelfCreature))
            {
                return false;
            }

            if (!ActiveSkillSource.CurrentSkillLevel.ListActivation.Contains(ActiveSkillActivation))
            {
                return false;
            }

            foreach (BaseSkillRequirement Requirement in ActiveSkillActivation.ListRequirement)
            {
                if (Requirement.SkillRequirementName != RequirementName)
                {
                    continue;
                }
                if (RequirementName == EarlyBattleResultRequirement)
                {
                    return (SelfCreature.FinalHP > 0 || CanUseEndBattleEffects) && Requirement.CanActicateManually(RequirementName);
                }
                return CreatureEnchantAtBattleEnd || (CanUseEndBattleEffects && (RequirementName == BattleAttackRules.BattleEndRequirement || SelfCreature.FinalHP <= 0));
            }
            return false;
        }

        public void ScheduleDeathAfterRegeneration(BattleCreatureInfo SelfCreature, BattleCreatureInfo Victim, string AnimationPath, bool RequiresLivingSelfCreature)
        {
            if ((RequiresLivingSelfCreature && SelfCreature.FinalHP <= 0) || Victim.FinalHP <= 0)
            {
                return;
            }
            if (Victim.RegenerationDeath != null && !Victim.RegenerationDeath.Resolved)
            {
                return;
            }
            PendingRegenerationDeath Request = new PendingRegenerationDeath();
            Request.SelfCreature = SelfCreature;
            Request.OriginalSelfCreature = SelfCreature.Creature;
            Request.Item = ActiveSkillItem;
            Request.Source = ActiveSkillSource;
            Request.Activation = ActiveSkillActivation;
            Request.AnimationPath = AnimationPath;
            Request.RequiresLivingSelfCreature = RequiresLivingSelfCreature;
            Victim.RegenerationDeath = Request;
        }

        public bool ResolveEarlyBattleResult(BattleCreatureInfo Combatant)
        {
            return ApplyBattleResultEffects(Combatant, EarlyBattleResultRequirement, false, null);
        }

        public bool ResolveItemDefeatDamageEffects(BattleCreatureInfo DefeatedCreature)
        {
            return ApplyBattleResultEffects(DefeatedCreature, ItemDefeatDamageRequirement, true, true);
        }

        public bool ResolveLateDefeatEffects(BattleCreatureInfo DefeatedCreature)
        {
            return ApplyBattleResultEffects(DefeatedCreature, LateDefeatRequirement, true, null);
        }

        private bool ApplyBattleResultEffects(BattleCreatureInfo Combatant, string SkillRequirementName, bool RequiresDefeat, bool? ItemOnly)
        {
            RequireBattleCreature(Combatant);
            if (SkillRequirementName == EarlyBattleResultRequirement && Combatant.EarlyBattleEffectsApplied)
            {
                return false;
            }
            if (EffectActivationPhase != EffectActivationPhases.Battle || !CanUseBattleEffects || IsBattleParalyzed(Combatant) || RequiresDefeat && Combatant.FinalHP > 0 || (RequiresDefeat
                || Combatant.FinalHP <= 0) && !CanUseEndBattleEffects)
            {
                return false;
            }

            int AnimationCountBeforeEffects = AbilityPlayback.PendingAnimationCount;
            BattleCreatureInfo PreviousSelfCreature = SelfCreature;
            BattleCreatureInfo PreviousOpponentCreature = OpponentCreature;
            BattleCreatureInfo OpposingCombatant = InvaderCreature;
            if (Combatant == InvaderCreature)
            {
                OpposingCombatant = DefenderCreature;
            }
            SetCreatures(Combatant, OpposingCombatant);
            try
            {
                // Refresh the item after creature effects have finished.
                foreach (bool ApplyItemSkills in new[] { false, true })
                {
                    if (ItemOnly.HasValue && ItemOnly.Value != ApplyItemSkills)
                    {
                        continue;
                    }
                    if (RequiresDefeat && Combatant.FinalHP > 0)
                    {
                        break;
                    }

                    foreach (SkillActivationContext CollectedSkills in GetAvailableActivation(SkillRequirementName))
                    {
                        if (CollectedSkills.ActivatedByItem != ApplyItemSkills)
                        {
                            continue;
                        }

                        Card SkillSourceCard = CollectedSkills.SkillSourceCreature;
                        if (ApplyItemSkills)
                        {
                            SkillSourceCard = CollectedSkills.SkillSourceItem;
                        }

                        foreach (KeyValuePair<BaseAutomaticSkill, List<BaseSkillActivation>> SkillWithActivations in CollectedSkills.DicSkillActivation)
                        {
                            BaseAutomaticSkill AutomaticSkill = SkillWithActivations.Key;
                            foreach (BaseSkillActivation SkillActivation in SkillWithActivations.Value)
                            {
                                if (RequiresDefeat && Combatant.FinalHP > 0)
                                {
                                    break;
                                }

                                BaseSkillRequirement ActivationRequirement = null;
                                for (int R = 0; R < SkillActivation.ListRequirement.Count; R++)
                                {
                                    if (SkillActivation.ListRequirement[R].SkillRequirementName == SkillRequirementName)
                                    {
                                        ActivationRequirement = SkillActivation.ListRequirement[R];
                                        break;
                                    }
                                }
                                if (ActivationRequirement == null || !ActivationRequirement.CanActicateManually(SkillRequirementName))
                                {
                                    continue;
                                }
                                if ((ApplyItemSkills && Combatant.Item != SkillSourceCard) || (!ApplyItemSkills && Combatant.Creature != SkillSourceCard)
                                    || !SkillSourceCard.ListActiveSkill.Contains(AutomaticSkill) || !AutomaticSkill.CurrentSkillLevel.ListActivation.Contains(SkillActivation))
                                {
                                    continue;
                                }
                                ActivateBattleResultSkill(AutomaticSkill, SkillActivation, CollectedSkills, SkillRequirementName);
                            }
                        }
                    }
                }
            }
            finally
            {
                SetCreatures(PreviousSelfCreature, PreviousOpponentCreature);
            }

            return AbilityPlayback.PendingAnimationCount > AnimationCountBeforeEffects;
        }

        public bool ResolveDefeatRewards(BattleCreatureInfo DefeatedCreature)
        {
            return ApplyDefeatRewards(DefeatedCreature, false);
        }

        public bool ResolveItemDefeatRewards(BattleCreatureInfo DefeatedCreature)
        {
            return ApplyDefeatRewards(DefeatedCreature, true);
        }

        private bool ApplyDefeatRewards(BattleCreatureInfo DefeatedCombatant, bool ApplyItemRewards)
        {
            RequireBattleCreature(DefeatedCombatant);
            if (EffectActivationPhase != EffectActivationPhases.Battle)
            {
                throw new InvalidOperationException("Defeat rewards require an active battle.");
            }

            bool RewardsAlreadyApplied;
            string SkillRequirementName;
            if (ApplyItemRewards)
            {
                RewardsAlreadyApplied = DefeatedCombatant.ItemDefeatRewardsApplied;
                SkillRequirementName = ItemDefeatRewardsRequirement;
            }
            else
            {
                RewardsAlreadyApplied = DefeatedCombatant.CreatureDefeatRewardsApplied;
                SkillRequirementName = DefeatRewardsRequirement;
            }
            if (DefeatedCombatant.FinalHP > 0 || IsBattleParalyzed(DefeatedCombatant) || !CanUseEndBattleEffects || RewardsAlreadyApplied)
            {
                return false;
            }
            if (DefeatedCombatant.Owner == null)
            {
                throw new InvalidOperationException("Defeat rewards require the retained battle owner.");
            }

            BattleCreatureInfo PreviousSelfCreature = SelfCreature;
            BattleCreatureInfo PreviousOpponentCreature = OpponentCreature;
            int AnimationCountBeforeRewards = AbilityPlayback.PendingAnimationCount;
            BattleCreatureInfo OpposingCombatant = InvaderCreature;
            if (DefeatedCombatant == InvaderCreature)
            {
                OpposingCombatant = DefenderCreature;
            }
            SetCreatures(DefeatedCombatant, OpposingCombatant);
            try
            {
                foreach (SkillActivationContext CollectedRewards in GetAvailableActivation(SkillRequirementName))
                {
                    if (CollectedRewards.ActivatedByItem != ApplyItemRewards)
                    {
                        continue;
                    }

                    // Mark the combatant before a reward can re-enter this stage.
                    if (ApplyItemRewards)
                    {
                        DefeatedCombatant.ItemDefeatRewardsApplied = true;
                    }
                    else
                    {
                        DefeatedCombatant.CreatureDefeatRewardsApplied = true;
                    }
                    Card RewardSourceCard = CollectedRewards.SkillSourceCreature;
                    if (ApplyItemRewards)
                    {
                        RewardSourceCard = CollectedRewards.SkillSourceItem;
                    }

                    foreach (KeyValuePair<BaseAutomaticSkill, List<BaseSkillActivation>> SkillWithActivations in CollectedRewards.DicSkillActivation)
                    {
                        BaseAutomaticSkill RewardSkill = SkillWithActivations.Key;
                        foreach (BaseSkillActivation RewardActivation in SkillWithActivations.Value)
                        {
                            if ((ApplyItemRewards && DefeatedCombatant.Item != RewardSourceCard) || (!ApplyItemRewards && DefeatedCombatant.Creature != RewardSourceCard)
                                || !RewardSourceCard.ListActiveSkill.Contains(RewardSkill) || !RewardSkill.CurrentSkillLevel.ListActivation.Contains(RewardActivation)
                                || !ActivationHasRequirement(RewardActivation, SkillRequirementName) || DefeatedCombatant.FinalHP > 0 || IsBattleParalyzed(DefeatedCombatant)
                                || !CanUseEndBattleEffects)
                            {
                                continue;
                            }

                            ActivateBattleResultSkill(RewardSkill, RewardActivation, CollectedRewards, SkillRequirementName);
                        }
                    }
                }
            }
            finally
            {
                SetCreatures(PreviousSelfCreature, PreviousOpponentCreature);
            }

            return AbilityPlayback.PendingAnimationCount > AnimationCountBeforeRewards;
        }

        private void ResetBattleItemPayments()
        {
            BattleItemsCommitted = false;
            InvaderItemPayment = DefenderItemPayment = null;
        }

        public bool CanEquipBattleItem(BattleCreatureInfo EquippingCreature, Card Item)
        {
            return CanEquipBattleItem(EquippingCreature, Item, out _);
        }

        internal bool CanEquipBattleItem(BattleCreatureInfo EquippingCreature, Card Item, out bool InsufficientGold)
        {
            return EquippingCreature.Owner.CanEquipBattleItem(EquippingCreature.Creature, Item, this, out InsufficientGold);
        }

        public void ConfirmBattleItem(BattleCreatureInfo EquippingCreature, Card Item)
        {
            RequireBattleCreature(EquippingCreature);
            BattleItemPayment Previous = DefenderItemPayment;
            if (EquippingCreature == InvaderCreature)
            {
                Previous = InvaderItemPayment;
            }
            if (BattleItemsCommitted)
            {
                if (Previous != null && Previous.Item == Item && Previous.Owner == EquippingCreature.Owner)
                {
                    return;
                }
                throw new InvalidOperationException("Battle items have already been committed.");
            }
            if (Previous != null && Previous.Item == Item && Previous.Owner == EquippingCreature.Owner)
            {
                return;
            }
            if (Item != null && (EquippingCreature.Owner == null || !EquippingCreature.Owner.ListCardInHand.Contains(Item) || !CanEquipBattleItem(EquippingCreature, Item)))
            {
                throw new InvalidOperationException("The selected item must be usable and in its owner's hand.");
            }
            // Repeated delivery of the same selection retains its original quoted cost.
            BattleItemPayment Payment = new BattleItemPayment(EquippingCreature.Owner, Item, null, this);
            if (EquippingCreature == InvaderCreature)
            {
                InvaderItemPayment = Payment;
            }
            else
            {
                DefenderItemPayment = Payment;
            }
            EquippingCreature.Item = Item;
        }

        public void RestoreBattleItemQuotes(int InvaderCost, int DefenderCost)
        {
            RequireBattleCreature(InvaderCreature);
            if (BattleItemsCommitted)
            {
                return;
            }
            BattleItemPayment Invader = new BattleItemPayment(InvaderCreature.Owner, InvaderCreature.Item, InvaderCost);
            BattleItemPayment Defender = new BattleItemPayment(DefenderCreature.Owner, DefenderCreature.Item, DefenderCost);
            CheckRetainedQuote(InvaderItemPayment, Invader);
            CheckRetainedQuote(DefenderItemPayment, Defender);
            InvaderItemPayment = Invader;
            DefenderItemPayment = Defender;
        }

        private static void CheckRetainedQuote(BattleItemPayment Existing, BattleItemPayment Incoming)
        {
            if (Existing != null && (Existing.Owner != Incoming.Owner || Existing.Item != Incoming.Item || Existing.Cost != Incoming.Cost))
            {
                throw new InvalidOperationException("A received quote conflicts with the retained selection.");
            }
        }

        /// <summary>Commit both selections before any modifiers. Simulation allows virtual cards and balances.</summary>
        public void CommitBattleItems(bool Simulation = false)
        {
            RequireBattleCreature(InvaderCreature);
            if (BattleItemsCommitted)
            {
                return;
            }

            BattleItemPayment InvaderPayment = InvaderItemPayment;
            if (InvaderPayment == null)
            {
                InvaderPayment = new BattleItemPayment(InvaderCreature.Owner, InvaderCreature.Item, null, this);
            }

            BattleItemPayment DefenderPayment = DefenderItemPayment;
            if (DefenderPayment == null)
            {
                DefenderPayment = new BattleItemPayment(DefenderCreature.Owner, DefenderCreature.Item, null, this);
            }

            BattleItemPayment.Pay(InvaderCreature, DefenderCreature, InvaderPayment, DefenderPayment, Simulation);
            InvaderItemPayment = InvaderPayment;
            DefenderItemPayment = DefenderPayment;
            BattleItemsCommitted = true;
        }

        /// <summary>Alive creature-return abilities must mark the returning creature before late recycling.</summary>
        public void MarkCreaturePendingBattleReturn(BattleCreatureInfo ReturningCreature)
        {
            RequireBattleCreature(ReturningCreature);
            ReturningCreature.PendingReturnToHand = true;
        }

        public bool CanRecycleEquippedItem(BattleCreatureInfo ItemHolder)
        {
            if (EffectActivationPhase != EffectActivationPhases.Battle || !CanUseBattleEffects || ActiveSkillActivation == null || ActiveSkillSource == null || ItemHolder == null
                || ItemHolder.FinalHP <= 0 || ItemHolder.DisplacedFromBattle || IsBattleParalyzed(ItemHolder) || ItemHolder.Item == null || ItemHolder.Owner == null || ItemHolder.PendingReturnToHand
                || ItemHolder.DefeatReturnSucceeded)
            {
                return false;
            }

            return HasCurrentSkillActivation(ItemHolder);
        }

        public void QueueBattleAnimation(BattleCreatureInfo AnimatedCreature, string Animation, Card DisplayedCard = null, BattleCreatureInfo Recipient = null)
        {
            RequireBattleCreature(AnimatedCreature);
            if (string.IsNullOrWhiteSpace(Animation))
            {
                throw new ArgumentException("Battle presentation requires an animation path.", nameof(Animation));
            }
            AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(AnimatedCreature, Animation, DisplayedCard, Recipient));
        }

        /// <summary>Retain the original strike priority, before attack bonuses can change it.</summary>
        public void RecordBattleAttackOrder(BattleCreatureInfo FirstAttacker)
        {
            RequireBattleCreature(FirstAttacker);
            if (InitialFirstAttacker == null)
            {
                InitialFirstAttacker = FirstAttacker;
            }
        }

        public BattleCreatureInfo GetCreatureInInitialAttackOrder(int Index)
        {
            if (Index < 0 || Index > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(Index));
            }
            BattleCreatureInfo First = InvaderCreature;
            if (InitialFirstAttacker != null)
            {
                First = InitialFirstAttacker;
            }
            if (Index == 0)
            {
                return First;
            }
            if (First == InvaderCreature)
            {
                return DefenderCreature;
            }
            return InvaderCreature;
        }

        public bool ResolveAfterBattleRewardsEffects(BattleCreatureInfo RewardRecipient)
        {
            RequireBattleCreature(RewardRecipient);
            if (RewardRecipient.AfterBattleRewardsApplied)
            {
                return false;
            }

            int PreviousAnimationCount = AbilityPlayback.PendingAnimationCount;
            BattleCreatureInfo PreviousSelf = SelfCreature;
            BattleCreatureInfo PreviousOpponent = OpponentCreature;
            BattleCreatureInfo Opponent = InvaderCreature;
            if (RewardRecipient == InvaderCreature)
            {
                Opponent = DefenderCreature;
            }
            SetCreatures(RewardRecipient, Opponent);
            try
            {
                string Requirement = BattleAttackRules.AfterBattleRewardsRequirement;
                List<SkillActivationContext> ListCreatureActivation = GetAvailableActivation(Requirement);
                for (int A = 0; A < ListCreatureActivation.Count; A++)
                {
                    if (!ListCreatureActivation[A].ActivatedByItem)
                    {
                        ActivateSkill(ListCreatureActivation[A]);
                    }
                }

                // Intrinsic effects may remove or replace the item. Read its current chains afterward.
                List<SkillActivationContext> ListItemActivation = GetAvailableActivation(Requirement);
                for (int A = 0; A < ListItemActivation.Count; A++)
                {
                    if (ListItemActivation[A].ActivatedByItem)
                    {
                        ActivateSkill(ListItemActivation[A]);
                    }
                }
                RewardRecipient.AfterBattleRewardsApplied = true;
            }
            finally
            {
                SetCreatures(PreviousSelf, PreviousOpponent);
            }
            return AbilityPlayback.PendingAnimationCount > PreviousAnimationCount;
        }
    }

}
