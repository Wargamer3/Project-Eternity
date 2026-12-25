using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetBattleContext
    {

        public enum EffectActivationPhases { None, Enchant, Battle }

        public enum BattleExitDestinations { VacantLand, Hand, OpposingHand }

        public enum ItemRecyclingDestinations { Hand, Book }


        public BattleCreatureInfo InvaderCreature;
        public BattleCreatureInfo DefenderCreature;
        public BattleCreatureInfo SelfCreature;
        public BattleCreatureInfo OpponentCreature;
        private BattleCreatureInfo FirstAttacker;
        public int BattleNumber;

        public bool InvaderDeathRecorded;
        public bool AttackerActsAgain;//Once the battle is over, its attacker gets another command on the land where its turn stopped.
        public List<CreatureCard> ListDeferredSpellDeathCreature;
        public TerrainSorcererStreet BattleTerritory;
        public Area BattleArea;//Area of the battle territory, for the length of its chains

        public Dictionary<CreatureCard.ElementalAffinity, byte> DicCreatureCountByElementType;
        public List<TerrainSorcererStreet> ListSummonedCreature;
        public WorldEnchant ActiveWorldEnchant;
        public WeatherAbility ActiveWeatherAbility;
        public List<TerrainSorcererStreet> ListBoostCreatureTerritory;
        public SorcererStreetTerrainHolder TerrainHolder;
        public TerrainSorcererStreet ActiveTerrain;
        public TerrainSorcererStreet BoostTerritory;
        public MovementAlgorithmTile[] ArrayAttackPosition;
        public int TotalCreaturesDestroyed;
        public int CurrentTurn;
        public int AttackerStrikeNumber;

        public SpellActivationContext SpellContext;
        public TerrainSorcererStreet PreviousTerrain;
        public Player EnchantmentSourcePlayer;
        public int LapBonusAmount;
        public int DiceRoll;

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
        public List<SorcererStreetEffect> ListActivatedEffect;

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
            ListActivatedEffect = new List<SorcererStreetEffect>();
        }

        public SorcererStreetBattleContext(SorcererStreetBattleContext Source)
        {
            InvaderCreature = Source.InvaderCreature;
            DefenderCreature = Source.DefenderCreature;
            SelfCreature = Source.SelfCreature;
            OpponentCreature = Source.OpponentCreature;
            ActiveTerrain = Source.ActiveTerrain;
            BattleTerritory = Source.BattleTerritory;
            BattleArea = Source.BattleArea;
            PreviousTerrain = Source.PreviousTerrain;
            EnchantmentSourcePlayer = Source.EnchantmentSourcePlayer;
            LapBonusAmount = Source.LapBonusAmount;
            DiceRoll = Source.DiceRoll;
            EffectActivationPhase = Source.EffectActivationPhase;
            SpellContext = Source.SpellContext;
            ActiveSkillActivation = Source.ActiveSkillActivation;
            ActiveSkillSource = Source.ActiveSkillSource;
            ActiveSkillItem = Source.ActiveSkillItem;
            TerrainHolder = Source.TerrainHolder;
            ListSummonedCreature = Source.ListSummonedCreature;
            ActiveWorldEnchant = Source.ActiveWorldEnchant;
            ActiveWeatherAbility = Source.ActiveWeatherAbility;
            DicCreatureCountByElementType = Source.DicCreatureCountByElementType;
            TotalCreaturesDestroyed = Source.TotalCreaturesDestroyed;
            CurrentTurn = Source.CurrentTurn;
        }

        public GlobalCreatureAbilities GetGlobalAbilities()
        {
            return GlobalCreatureAbilities.GetAllActiveGlobalAbilities(ListSummonedCreature, ActiveWorldEnchant, ActiveWeatherAbility);
        }

        public void Reset()
        {
            SpellContext = null;
            PreviousTerrain = null;
            EnchantmentSourcePlayer = null;
            LapBonusAmount = 0;
            DiceRoll = 0;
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
            BattleArea = null;
            Background = null;
        }

        public void SetBattlefield(SorcererStreetMap Map, TerrainSorcererStreet Destination)
        {
            TerrainHolder = Map.TerrainHolder;
            DicCreatureCountByElementType = Map.DicCreatureCountByElementType;
            ListSummonedCreature = Map.ListSummonedCreature;
            ActiveWorldEnchant = Map.ActiveWorldEnchant;
            ActiveWeatherAbility = Map.ActiveWeatherAbility;
            TotalCreaturesDestroyed = Map.TotalCreaturesDestroyed;
            CurrentTurn = Map.GameTurn;
            SetBattleTerritory(Destination);
            BattleArea = Map.GetTerrainArea(Destination);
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
            AttackerActsAgain = false;
            Items.Reset();
            FirstAttacker = null;
            AbilityPlayback.ClearAnimations();
            AbilitySequence.Reset();
            EnchantHelper.ReapplyCreatureAbilities(this, InvaderCreature);
            EnchantHelper.ReapplyCreatureAbilities(this, DefenderCreature);
            ++InvaderCreature.Creature.BattleCount;
            ++DefenderCreature.Creature.BattleCount;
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
            SelfCreature.NormalAttackDamageReceived = 0;
            OpponentCreature.NormalAttackDamageReceived = 0;
            SelfCreature.HPBeforeBattle = SelfCreature.Creature.CurrentHP;
            OpponentCreature.HPBeforeBattle = OpponentCreature.Creature.CurrentHP;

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

        public void SetBattleAbilityOwner(BattleCreatureInfo AbilityOwner, BattleCreatureInfo AbilityOpponent)
        {
            SelfCreature = AbilityOwner;
            OpponentCreature = AbilityOpponent;
            ActiveTerrain = BattleTerritory;
            EffectActivationPhase = EffectActivationPhases.Battle;
        }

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

        public void StartDefeatedCreatureAbilities(BattleCreatureInfo DefeatedCreature, string RequirementName)
        {
            if (!CanUseDefeatAbilities(DefeatedCreature))
            {
                return;
            }

            StartCreatureAbilities(DefeatedCreature, RequirementName);
        }

        public bool CanUseDefeatAbilities(BattleCreatureInfo DefeatedCreature)
        {
            return DefeatedCreature.FinalHP <= 0 && !DefeatedCreature.DefeatReturnSucceeded && CanUseEndBattleEffects;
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
                if (OccupiedTerritory.DefendingCreature.Name.ToLower().Replace(" ", "") == CreatureName)
                {
                    CreatureCount++;
                }
            }

            return CreatureCount;
        }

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
            DiceRoll = 0;
            TerrainHolder = Map.TerrainHolder;
            EffectActivationPhase = EffectActivationPhases.Enchant;
            this.DicCreatureCountByElementType = Map.DicCreatureCountByElementType;
            this.ListSummonedCreature = Map.ListSummonedCreature;
            ActiveWorldEnchant = Map.ActiveWorldEnchant;
            ActiveWeatherAbility = Map.ActiveWeatherAbility;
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

        public bool HasDisplacedCreature()
        {
            return InvaderCreature.DisplacedFromBattle || DefenderCreature.DisplacedFromBattle;
        }

        public bool HasCreatureWithoutHP()
        {
            return InvaderCreature.Creature.CurrentHP + InvaderCreature.BonusHP == 0 || DefenderCreature.Creature.CurrentHP + DefenderCreature.BonusHP == 0;
        }
    }

}
