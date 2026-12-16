using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetBattleContext
    {

        public enum EffectActivationPhases { None, Enchant, Battle }

        public enum BattleExitDestinations { VacantLand, Hand }

        public enum ItemRecyclingDestinations { Hand, Book }


        public BattleCreatureInfo InvaderCreature;
        public BattleCreatureInfo DefenderCreature;
        public BattleCreatureInfo SelfCreature;
        public BattleCreatureInfo OpponentCreature;
        private BattleCreatureInfo FirstAttacker;
        public int BattleNumber;

        public bool InvaderDeathRecorded;
        public List<CreatureCard> ListDeferredSpellDeathCreature;
        // The land the battle is fought on. ActiveTerrain is the land an effect is aimed at, which board events change during a battle.
        public TerrainSorcererStreet BattleTerritory;

        public Dictionary<CreatureCard.ElementalAffinity, byte> DicCreatureCountByElementType;
        public List<TerrainSorcererStreet> ListSummonedCreature;
        public List<TerrainSorcererStreet> ListBoostCreatureTerritory;
        public SorcererStreetTerrainHolder TerrainHolder;
        public TerrainSorcererStreet ActiveTerrain;
        public MovementAlgorithmTile[] ArrayAttackPosition;
        public int TotalCreaturesDestroyed;
        public int CurrentTurn;
        // Which hit of its turn the current attacker is making: 1, or 2 for the second hit of Attack Twice.
        public int AttackerStrikeNumber;

        public SpellActivationContext SpellContext;
        public TerrainSorcererStreet PreviousTerrain;
        public Player EnchantmentSourcePlayer;
        public int LapBonusAmount;

        public EffectActivationPhases EffectActivationPhase;
        public BaseSkillActivation ActiveSkillActivation;
        public BaseAutomaticSkill ActiveSkillSource;
        public Card ActiveSkillItem;
        public bool CanUseEffectsOrAbilities;
        public BattleSuppressionState BattleSuppression;

        public bool BattleItemsCommitted;
        public BattleItems.BattleItemPayment InvaderItemPayment;
        public BattleItems.BattleItemPayment DefenderItemPayment;
        public readonly BattleItems Items;
        public readonly BattleSkillActivation SkillActivation;

        public Rendering.BattleBackground Background;
        public int InvaderHPBar;
        public int DefenderHPBar;
        public int InvaderSTBar;
        public int DefenderSTBar;
        public BattleAbilitySequence AbilitySequence;
        public BattleAbilityPlayback AbilityPlayback;
        public readonly BattleAbilityActivationDisplay AbilityActivationDisplay;
        public readonly BattleDrawMessage DrawMessage;
        public List<BaseEffect> ListActivatedEffect;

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

        public bool EndBattleAbilitiesAllowed
        {
            get
            {
                return !GetGlobalAbilities().DisableEndBattleAbilities;
            }
        }

        public SorcererStreetBattleContext()
        {
            Items = new BattleItems(this);
            SkillActivation = new BattleSkillActivation(this);
            CanUseEffectsOrAbilities = true;
            BattleSuppression = new BattleSuppressionState(true);
            AbilitySequence = new BattleAbilitySequence(this);
            DrawMessage = new BattleDrawMessage();
            AbilityPlayback = new BattleAbilityPlayback(this, DrawMessage);
            AbilityActivationDisplay = new BattleAbilityActivationDisplay(this, AbilitySequence);

            SelfCreature = new BattleCreatureInfo();
            OpponentCreature = new BattleCreatureInfo();
            ListBoostCreatureTerritory = new List<TerrainSorcererStreet>();
            ListActivatedEffect = new List<BaseEffect>();
        }

        // What an effect keeps of the context it was played in. It holds no battle of its own: only the inputs the effect reads, pointing at the game objects it changes.
        public SorcererStreetBattleContext(SorcererStreetBattleContext Source)
        {
            InvaderCreature = Source.InvaderCreature;
            DefenderCreature = Source.DefenderCreature;
            SelfCreature = Source.SelfCreature;
            OpponentCreature = Source.OpponentCreature;
            ActiveTerrain = Source.ActiveTerrain;
            BattleTerritory = Source.BattleTerritory;
            PreviousTerrain = Source.PreviousTerrain;
            EnchantmentSourcePlayer = Source.EnchantmentSourcePlayer;
            LapBonusAmount = Source.LapBonusAmount;
            EffectActivationPhase = Source.EffectActivationPhase;
            SpellContext = Source.SpellContext;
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

        public void Reset()
        {
            SpellContext = null;
            PreviousTerrain = null;
            EnchantmentSourcePlayer = null;
            LapBonusAmount = 0;
            Items.Reset();
            FirstAttacker = null;
            AttackerStrikeNumber = 0;
            BattleSuppression = new BattleSuppressionState(true);
            AbilityPlayback.ClearAnimations();
            AbilitySequence.Reset();
            CanUseEffectsOrAbilities = true;

            if (SelfCreature != null)
            {
                SelfCreature.Reset();
            }
            if (OpponentCreature != null)
            {
                OpponentCreature.Reset();
            }
            if (InvaderCreature != null)
            {
                InvaderCreature.Reset();
            }
            if (DefenderCreature != null)
            {
                DefenderCreature.Reset();
            }
            SelfCreature = null;
            OpponentCreature = null;
            InvaderCreature = null;
            DefenderCreature = null;
            ListDeferredSpellDeathCreature = null;
            EffectActivationPhase = EffectActivationPhases.None;
            ListBoostCreatureTerritory.Clear();
            ListActivatedEffect.Clear();
            ActiveTerrain = null;
            BattleTerritory = null;
            if (Background != null)
            {
                Background.Dispose();
            }
            Background = null;
        }

        public void SetBattlefield(SorcererStreetMap Map, TerrainSorcererStreet Destination)
        {
            TerrainHolder = Map.TerrainHolder;
            DicCreatureCountByElementType = Map.DicCreatureCountByElementType;
            ListSummonedCreature = Map.ListSummonedCreature;
            TotalCreaturesDestroyed = Map.TotalCreaturesDestroyed;
            CurrentTurn = Map.GameTurn;
            SetBattleTerritory(Destination);
            ListBoostCreatureTerritory = ActionPanelBattleBoostPhase.GetBoostCreatures(Map.ListSummonedCreature);
        }

        public void SetBeforeBattle(BattleCreatureInfo InvaderCreature, BattleCreatureInfo DefenderCreature)
        {
            SetBeforeBattle(InvaderCreature, DefenderCreature, BattleNumber + 1);
        }

        public void SetBeforeBattle(BattleCreatureInfo InvaderCreature, BattleCreatureInfo DefenderCreature, int BattleNumber)
        {
            InvaderCreature.HideBattleCard = DefenderCreature.HideBattleCard = false;
            InvaderCreature.EffectAnimation = DefenderCreature.EffectAnimation = null;
            InvaderCreature.DisplacedFromBattle = DefenderCreature.DisplacedFromBattle = false;
            InvaderCreature.DisplacementResolved = DefenderCreature.DisplacementResolved = false;
            InvaderCreature.ExitDestination = DefenderCreature.ExitDestination = BattleExitDestinations.VacantLand;
            InvaderCreature.ResetBattleResults();
            DefenderCreature.ResetBattleResults();
            InvaderDeathRecorded = false;
            Items.Reset();
            FirstAttacker = null;
            AbilityPlayback.ClearAnimations();
            AbilitySequence.Reset();
            EnchantHelper.ReapplyCreatureAbilities(this, InvaderCreature);
            EnchantHelper.ReapplyCreatureAbilities(this, DefenderCreature);
            SetPreparedCombatants(InvaderCreature, DefenderCreature, BattleNumber);
        }

        public void SetPreparedCombatants(BattleCreatureInfo InvaderCreature, BattleCreatureInfo DefenderCreature, int BattleNumber)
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
            this.SelfCreature = SelfCreature;
            this.OpponentCreature = OpponentCreature;
        }

        /// <summary>Aims the context at the creature of the battle whose abilities are about to play. The battle calls it before every ability: an ability may have aimed the context at something else, such as a creature it put on the board.</summary>
        public void SetBattleAbilityOwner(BattleCreatureInfo AbilityOwner, BattleCreatureInfo AbilityOpponent)
        {
            SelfCreature = AbilityOwner;
            OpponentCreature = AbilityOpponent;
            ActiveTerrain = BattleTerritory;
            EffectActivationPhase = EffectActivationPhases.Battle;
        }

        /// <summary>Aims the context at the invader on its turn and at the defender on the defender's turn.</summary>
        public void SetBattleAbilityOwnerForTurn(bool IsInvaderTurn)
        {
            if (IsInvaderTurn)
            {
                SetBattleAbilityOwner(InvaderCreature, DefenderCreature);
            }
            else
            {
                SetBattleAbilityOwner(DefenderCreature, InvaderCreature);
            }
        }

        /// <summary>Starts the abilities a creature of the battle has for one step of the battle.</summary>
        public void StartCreatureAbilities(BattleCreatureInfo AbilityOwner, string RequirementName)
        {
            BattleCreatureInfo AbilityOpponent = InvaderCreature;
            if (AbilityOwner == InvaderCreature)
            {
                AbilityOpponent = DefenderCreature;
            }

            SetBattleAbilityOwner(AbilityOwner, AbilityOpponent);
            AbilitySequence.StartAbilities(RequirementName);
        }

        /// <summary>Starts the abilities a creature only has once it is defeated.</summary>
        public void StartDefeatedCreatureAbilities(BattleCreatureInfo DefeatedCreature, string RequirementName)
        {
            if (DefeatedCreature.FinalHP > 0 || IsBattleParalyzed(DefeatedCreature) || !CanUseEndBattleEffects)
            {
                return;
            }

            StartCreatureAbilities(DefeatedCreature, RequirementName);
        }

        public void SetBattleTerritory(TerrainSorcererStreet BattleTerritory)
        {
            this.BattleTerritory = BattleTerritory;
            ActiveTerrain = BattleTerritory;
        }

        public static bool IsBattleParalyzed(BattleCreatureInfo Creature)
        {
            return Creature.Creature.IsParalyzed(EffectActivationPhases.Battle);
        }

        public int CountCreaturesByName(string CreatureName)
        {
            int CreatureCount = 0;

            foreach (TerrainSorcererStreet OccupiedTerritory in ListSummonedCreature)
            {
                if (OccupiedTerritory.DefendingCreature.Name.ToLower() == CreatureName)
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
            Items.Reset();
            FirstAttacker = null;
            CanUseEffectsOrAbilities = true;
            BattleSuppression = new BattleSuppressionState(true);
            InvaderCreature = null;
            DefenderCreature = null;
            ListBoostCreatureTerritory.Clear();
            Background = null;
            ArrayAttackPosition = null;
        }

        public void SetMapEffectTarget(SorcererStreetMap Map, CreatureCard SelfCreature, int SelfPlayerIndex, TerrainSorcererStreet ActiveTerrain, CreatureCard OpponentCreature,
            int OpponentPlayerIndex)
        {
            BattleCreatureInfo Self = CreateMapCreatureInfo(Map, SelfCreature, SelfPlayerIndex);
            BattleCreatureInfo Opponent = CreateMapCreatureInfo(Map, OpponentCreature, OpponentPlayerIndex);

            this.SelfCreature = Self;
            this.OpponentCreature = Opponent;
            SpellContext = null;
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
            Player Owner = Map.ListPlayer[PlayerIndex];
            Team OwnerTeam = Map.DicTeam[Owner.TeamIndex];
            return new BattleCreatureInfo(Creature, Owner, OwnerTeam) { PlayerIndex = PlayerIndex };
        }

        /// <summary>Keeps the creature that strikes first, fixed once the attack-order abilities have played.</summary>
        public void SetFirstAttacker(BattleCreatureInfo FirstAttacker)
        {
            if (this.FirstAttacker == null)
            {
                this.FirstAttacker = FirstAttacker;
            }
        }

        public BattleCreatureInfo GetCreatureInAttackOrder(int Index)
        {
            BattleCreatureInfo First = InvaderCreature;
            if (FirstAttacker != null)
            {
                First = FirstAttacker;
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

        /// <summary>The preparation stops as soon as a creature left the battle.</summary>
        public bool HasDisplacedCreature()
        {
            return InvaderCreature.DisplacedFromBattle || DefenderCreature.DisplacedFromBattle;
        }

        /// <summary>The original game compares the HP without the land bonus, and only after the numeric modifier phases.</summary>
        public bool HasCreatureWithoutHP()
        {
            return InvaderCreature.Creature.CurrentHP + InvaderCreature.BonusHP == 0 || DefenderCreature.Creature.CurrentHP + DefenderCreature.BonusHP == 0;
        }
    }

}
