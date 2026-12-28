using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CreatureCard : Card
    {
        public enum ElementalAffinity { Neutral, Fire, Water, Earth, Air }

        public const string CreatureCardType = "Creature";
        public const float DefaultBoardScale = 0.8f;
        private const string AbilitySeparator = " / ";

        public readonly int OriginalMaxHP;
        public readonly int OriginalST;

        public int MaxHP;
        public int CurrentHP;
        public int CurrentST;
        public string Subtype;
        public int BattleCount;//Battles fought since the creature was summoned, the current one included.
        public bool IsFatigued;//No territory command until its owner completes a lap or stops on a fort or the castle.
        public readonly byte DiscardCardRequired;
        public readonly float BoardScale;

        public ElementalAffinity[] ArrayLandLimit;
        public ItemCard.ItemTypes[] ArrayItemLimit;

        public Dictionary<ElementalAffinity, int> DicTerrainRequiement;//Number of owned terrain of a certain type

        public int DiscardCost;
        public float TollMultiplier = 1;

        public string AttackAnimationPath;
        public string InvaderDeathAnimationPath = string.Empty;
        public string DefenderDeathAnimationPath = string.Empty;
        public string DeathSoundPath = string.Empty;
        public string ModelPath = string.Empty;
        public string IdleAnimationPath = "Default";
        public string MoveInAnimationPath = "Move In";
        public string AttackStartAnimationPath = "Start";
        public string AttackEndAnimationPath = "End Hit";
        public bool UseCardAnimation = true;

        public SorcererStreetUnit GamePiece;

        private CardAbilities Abilities;
        private CardAbilities AbilitiesBeforeOnLoad;
        private CardAbilities EnchantAbilities;//Based on Abilities
        private CardAbilities BattleAbilities;//Based on EnchantAbilities
        public readonly GlobalCreatureAbilities GlobalAbilities;

        private Enchant _Enchant;
        public readonly int TerritoryAbilityCost;
        private ManualSkill OwnTerritoryAbility;
        private SpellAnimationSettings OwnTerritoryAnimationSettings;

        public ManualSkill TerritoryAbility
        {
            get
            {
                if (OwnTerritoryAbility == null)
                {
                    return GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).GrantedTerritoryAbility;
                }

                return OwnTerritoryAbility;
            }
        }

        public SpellAnimationSettings TerritoryAnimationSettings
        {
            get
            {
                if (OwnTerritoryAnimationSettings == null)
                {
                    return GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).GrantedAbilityAnimation;
                }

                return OwnTerritoryAnimationSettings;
            }
        }

        public bool SacrificeAfterSpell;


        public CreatureCard(string Path)
            : this(Path, GetAssetPath(CreatureCardType, Path))
        {
        }

        private CreatureCard(string Path, string AssetPath)
            : base(Path, CreatureCardType, AssetPath, null)
        {
            GlobalAbilities = new GlobalCreatureAbilities();
            Name = string.Empty;
            Description = string.Empty;
            AttackAnimationPath = "Sorcerer Street/New Item";
            GamePiece = new SorcererStreetUnit();
            BoardScale = DefaultBoardScale;
            Abilities = new CardAbilities();
            ArrayLandLimit = Array.Empty<ElementalAffinity>();
            ArrayItemLimit = Array.Empty<ItemCard.ItemTypes>();
            DicTerrainRequiement = new Dictionary<ElementalAffinity, int>();
        }

        public CreatureCard(string Path, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : this(Path, GetAssetPath(CreatureCardType, Path), Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget)
        {
        }

        public CreatureCard(string Path, string AssetPath, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : this(Path, AssetPath)
        {
            using (BinaryReader BR = new BinaryReader(File.OpenRead(ProjectEternity.Core.ContentPaths.GetReadPath("Content/" + AssetPath + ".pec")), Encoding.UTF8))
            {
                Name = BR.ReadString();
                Description = BR.ReadString();
                MagicCost = BR.ReadInt32();
                DiscardCardRequired = BR.ReadByte();
                Rarity = (CardRarities)BR.ReadByte();
                AttackAnimationPath = BR.ReadString();
                InvaderDeathAnimationPath = BR.ReadString();
                DefenderDeathAnimationPath = BR.ReadString();
                DeathSoundPath = BR.ReadString();
                ModelPath = BR.ReadString();
                OriginalMaxHP = BR.ReadInt32();
                OriginalST = BR.ReadInt32();
                Subtype = BR.ReadString();
                SkillChainName = BR.ReadString();
                TerritoryAbilityCost = BR.ReadInt32();

                LoadSpells(BR, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                LoadAffinitiesAndRestrictions(BR);

                string TerritoryAnimationPath = null;
                if (OwnTerritoryAbility != null)
                {
                    TerritoryAnimationPath = ListSpellActivationAnimationPath[0];
                }
                OwnTerritoryAnimationSettings = SpellAnimationSettings.ReadCardData(BR, TerritoryAnimationPath);
                BoardScale = BR.ReadSingle();
            }

            MaxHP = OriginalMaxHP;
            CurrentHP = OriginalMaxHP;
            CurrentST = OriginalST;

            if (!string.IsNullOrWhiteSpace(SkillChainName) && DicRequirement != null)
            {
                LoadSkillChain(DicRequirement, DicEffect, DicAutomaticSkillTarget);
            }

            if (Content != null)
            {
                LoadCardAssets(Content);
            }
            ActivateOnCreatedSkills();
        }

        public CreatureCard(int MaxHP, int MaxST)
            : this(string.Empty)
        {
            OriginalMaxHP = MaxHP;
            OriginalST = MaxST;
            this.MaxHP = MaxHP;
            CurrentHP = MaxHP;
            CurrentST = MaxST;
        }

        public CreatureCard(CreatureCard Clone, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget = null)
            : this(Clone, Clone.RaisedCreature, Clone.OriginalMaxHP, Clone.OriginalST, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget)
        {
        }

        public CreatureCard(CreatureCard FormCard, RaisedCreature RaisedCreature, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : this(FormCard, RaisedCreature, RaisedCreature.HP, RaisedCreature.ST, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget)
        {
            Name = RaisedCreature.GetName();
            MagicCost = RaisedCreature.GetTotalMagicCost();
            Rarity = FormCard.Rarity;

            foreach (RaisingPart InstalledPart in RaisedCreature.GetInstalledParts())
            {
                CreatureCard PartCard = InstalledPart.Card;
                DiscardCardRequired += PartCard.DiscardCardRequired;
                TerritoryAbilityCost += PartCard.TerritoryAbilityCost;
                AddOwnElementRequirement(PartCard);
                if (InstalledPart.PartType == RaisingPart.PartTypes.Ability)
                {
                    AddDescription(PartCard.Description);
                }

                CopyAbilities(PartCard, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
            }

            ActivateOnCreatedSkills();
        }

        private CreatureCard(CreatureCard Clone, RaisedCreature RaisedCreature, int OriginalMaxHP, int OriginalST, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : base(Clone.Path, CreatureCardType, Clone.AssetPath, RaisedCreature)
        {
            GlobalAbilities = new GlobalCreatureAbilities();
            Name = Clone.Name;
            Description = Clone.Description;

            this.OriginalMaxHP = OriginalMaxHP;
            this.OriginalST = OriginalST;
            MaxHP = OriginalMaxHP;
            CurrentHP = OriginalMaxHP;
            CurrentST = OriginalST;
            DiscardCardRequired = Clone.DiscardCardRequired;
            BoardScale = Clone.BoardScale;
            Subtype = Clone.Subtype;
            TerritoryAbilityCost = Clone.TerritoryAbilityCost;

            AttackAnimationPath = Clone.AttackAnimationPath;
            InvaderDeathAnimationPath = Clone.InvaderDeathAnimationPath;
            DefenderDeathAnimationPath = Clone.DefenderDeathAnimationPath;
            DeathSoundPath = Clone.DeathSoundPath;
            ModelPath = Clone.ModelPath;
            SkillChainName = Clone.SkillChainName;
            CopyAbilities(Clone, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);

            Abilities = new CardAbilities(Clone.Abilities);
            if (Clone.AbilitiesBeforeOnLoad != null)
            {
                AbilitiesBeforeOnLoad = new CardAbilities(Clone.AbilitiesBeforeOnLoad);
            }

            ArrayLandLimit = (ElementalAffinity[])Clone.ArrayLandLimit.Clone();
            ArrayItemLimit = (ItemCard.ItemTypes[])Clone.ArrayItemLimit.Clone();
            DicTerrainRequiement = new Dictionary<ElementalAffinity, int>(Clone.DicTerrainRequiement);

            GamePiece = new SorcererStreetUnit();
            sprCard = Clone.sprCard;
            GamePiece.GltfPath = Clone.GamePiece.GltfPath;
            GamePiece.SetCreatureBoardModel(Clone.GamePiece.UnitGltfModel);

            ActivateOnCreatedSkills();
        }

        private void CopyAbilities(CreatureCard Source, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            for (int S = 0; S < Source.ListSpell.Count; ++S)
            {
                ManualSkill OriginalSpell = Source.ListSpell[S];
                ManualSkill SpellCopy = new ManualSkill(OriginalSpell);
                if (DicManualSkillTarget != null)
                {
                    SpellCopy.ReloadSkills(DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                }
                ListSpell.Add(SpellCopy);
                ListSpellName.Add(Source.ListSpellName[S]);
                ListSpellActivationAnimationPath.Add(Source.ListSpellActivationAnimationPath[S]);
                if (Source.OwnTerritoryAbility == OriginalSpell)
                {
                    OwnTerritoryAbility = SpellCopy;
                }
            }

            if (Source.OwnTerritoryAnimationSettings != null)
            {
                OwnTerritoryAnimationSettings = Source.OwnTerritoryAnimationSettings.Copy();
            }

            if (DicRequirement == null)
            {
                return;
            }

            foreach (BaseAutomaticSkill OriginalSkill in Source.ListActiveSkill)
            {
                BaseAutomaticSkill SkillCopy = new BaseAutomaticSkill(OriginalSkill);
                SkillCopy.ReloadSkills(DicRequirement, DicEffect, DicAutomaticSkillTarget);
                ListActiveSkill.Add(SkillCopy);
            }
        }

        /// <summary>
        /// Whatever land a part asks for, it has to be of the element of the creature.
        /// </summary>
        private void AddOwnElementRequirement(CreatureCard PartCard)
        {
            ElementalAffinity Element = RaisedCreature.GetElement();
            DicTerrainRequiement.TryGetValue(Element, out int RequiredTerritoryCount);
            foreach (int PartTerritoryCount in PartCard.DicTerrainRequiement.Values)
            {
                RequiredTerritoryCount += PartTerritoryCount;
            }

            DicTerrainRequiement[Element] = RequiredTerritoryCount;
        }

        private void AddDescription(string AbilityDescription)
        {
            if (Description.Length > 0 && AbilityDescription.Length > 0)
            {
                Description += AbilitySeparator;
            }

            Description += AbilityDescription;
        }

        public string GetDeathSoundPath()
        {
            if (DeathSoundPath.Length == 0)
            {
                return null;
            }

            return ProjectEternity.Core.ContentPaths.GetReadPath(System.IO.Path.Combine("Content", DeathSoundPath));
        }

        private void LoadSpells(BinaryReader BR, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            int SpellCount = BR.ReadByte();
            for (int S = 0; S < SpellCount; ++S)
            {
                string SpellName = BR.ReadString();
                string SpellAnimationPath = BR.ReadString();
                if (string.IsNullOrEmpty(SpellName))
                {
                    continue;
                }

                ListSpell.Add(new ManualSkill("Content/Sorcerer Street/Spells/" + SpellName + ".pes", DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget));
                ListSpellName.Add(SpellName);
                ListSpellActivationAnimationPath.Add(SpellAnimationPath);
            }

            if (ListSpell.Count > 0)
            {
                OwnTerritoryAbility = ListSpell[0];
                OwnTerritoryAbility.ActivationCost = TerritoryAbilityCost;
            }
        }

        private void LoadAffinitiesAndRestrictions(BinaryReader BR)
        {
            int ArrayAffinityLength = BR.ReadInt32();
            Abilities.ArrayElementAffinity = new ElementalAffinity[ArrayAffinityLength];
            for (int A = 0; A < ArrayAffinityLength; ++A)
            {
                Abilities.ArrayElementAffinity[A] = (ElementalAffinity)BR.ReadByte();
            }

            int ArrayLandLimitLength = BR.ReadInt32();
            ArrayLandLimit = new ElementalAffinity[ArrayLandLimitLength];
            for (int L = 0; L < ArrayLandLimitLength; ++L)
            {
                ArrayLandLimit[L] = (ElementalAffinity)BR.ReadByte();
            }

            int ArrayItemLimitLength = BR.ReadInt32();
            ArrayItemLimit = new ItemCard.ItemTypes[ArrayItemLimitLength];
            for (int I = 0; I < ArrayItemLimitLength; ++I)
            {
                ArrayItemLimit[I] = (ItemCard.ItemTypes)BR.ReadByte();
            }

            int TerrainRequirementCount = BR.ReadInt32();
#if !WINDOWS_UAP
            DicTerrainRequiement.EnsureCapacity(TerrainRequirementCount);
#endif
            for (int R = 0; R < TerrainRequirementCount; ++R)
            {
                DicTerrainRequiement.Add((ElementalAffinity)BR.ReadByte(), BR.ReadInt32());
            }
        }

        private void LoadSkillChain(Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget)
        {
            using (BinaryReader BR = new BinaryReader(File.OpenRead(ProjectEternity.Core.ContentPaths.GetReadPath("Content/Sorcerer Street/Skill Chains/" + SkillChainName + ".pesc")), Encoding.UTF8))
            {
                int SkillCount = BR.ReadInt32();
                ListActiveSkill.Capacity = SkillCount;
                for (int S = 0; S < SkillCount; ++S)
                {
                    BaseAutomaticSkill Skill = new BaseAutomaticSkill(BR, DicRequirement, DicEffect, DicAutomaticSkillTarget);
                    ListActiveSkill.Add(Skill);
                }
            }
        }

        public override void LoadCardAssets(ContentManager Content)
        {
            sprCard = LoadIllustration(Content);
            GamePiece.GltfPath = GetModelFilePath();
        }

        public override Texture2D LoadIllustration(ContentManager Content)
        {
            return Content.Load<Texture2D>(AssetPath);
        }

        public string GetModelFilePath()
        {
            return ContentPaths.GetReadPath(System.IO.Path.Combine("Content", ModelPath + ".glb"));
        }

        /// <summary>
        /// The global abilities of skills that no creature in play carries.
        /// </summary>
        public static GlobalCreatureAbilities GetGlobalAbilities(List<BaseAutomaticSkill> ListSourceSkill)
        {
            CreatureCard AbilityCarrier = new CreatureCard(0, 0);
            AbilityCarrier.ListActiveSkill.AddRange(ListSourceSkill);
            AbilityCarrier.ActivateOnCreatedSkills();

            return AbilityCarrier.GlobalAbilities;
        }

        private void ActivateOnCreatedSkills()
        {
            if (ListActiveSkill.Count == 0)
            {
                return;
            }

            if (AbilitiesBeforeOnLoad != null)
            {
                Abilities = new CardAbilities(AbilitiesBeforeOnLoad);
            }

            ActivateCardSkills(BaseSkillRequirement.OnCreatedRequirementName);
            AbilitiesBeforeOnLoad = new CardAbilities(Abilities);
            ActivateCardSkills(SorcererStreetOnCreateRequirement.Name);
        }

        private void ActivateCardSkills(string RequirementName)
        {
            BattleCreatureInfo CreatedCreature = null;
            foreach (BaseAutomaticSkill Skill in ListActiveSkill)
            {
                if (Skill.CurrentSkillLevel.ActivationsCount == 0)
                {
                    continue;
                }

                foreach (BaseSkillActivation Activation in Skill.CurrentSkillLevel.ListActivation)
                {
                    if (!BattleSkillActivation.ActivationHasRequirement(Activation, RequirementName) || !Activation.CanActivate(RequirementName, Skill.Name) || !Activation.RollActivationChance())
                    {
                        continue;
                    }

                    if (CreatedCreature == null)
                    {
                        CreatedCreature = new BattleCreatureInfo();
                        CreatedCreature.Creature = this;
                    }

                    foreach (BaseEffect SourceEffect in Activation.ListEffect)
                    {
                        if (SourceEffect is SorcererStreetEffect)
                        {
                            SorcererStreetEffect CardEffect = (SorcererStreetEffect)SourceEffect.Copy();
                            ExecuteCreatedEffect(CardEffect, CreatedCreature);
                        }
                    }
                }
            }
        }

        private static void ExecuteCreatedEffect(SorcererStreetEffect Effect, BattleCreatureInfo CreatedCreature)
        {
            if (Effect.Params == null)
            {
                Effect.Params = new SorcererStreetBattleParams();
            }

            SorcererStreetBattleContext Context = Effect.Params.GlobalContext;
            BattleCreatureInfo PreviousSelfCreature = Context.SelfCreature;
            BattleCreatureInfo PreviousOpponentCreature = Context.OpponentCreature;
            SorcererStreetBattleContext.EffectActivationPhases PreviousActivationPhase = Context.EffectActivationPhase;
            bool PreviousRememberEffects = Effect.Params.RememberEffects;

            Context.SelfCreature = CreatedCreature;
            Context.OpponentCreature = new BattleCreatureInfo();
            Context.EffectActivationPhase = SorcererStreetBattleContext.EffectActivationPhases.None;
            Effect.Params.RememberEffects = false;
            Effect.ExecuteEffect();

            Context.SelfCreature = PreviousSelfCreature;
            Context.OpponentCreature = PreviousOpponentCreature;
            Context.EffectActivationPhase = PreviousActivationPhase;
            Effect.Params.RememberEffects = PreviousRememberEffects;
        }

        public override bool HasSynthesis()
        {
            return HasActivationForRequirement(CreatureSynthesis.RequirementName);
        }

        public override bool HasElement(ElementalAffinity Element)
        {
            return Array.IndexOf(GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity, Element) >= 0;
        }

        public override bool IsEquipmentRestricted(CreatureCard Creature)
        {
            if (KeepsAbilitiesWhenEquipped())
            {
                return false;
            }

            CardAbilities ItemUserAbilities = Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            if (ItemUserAbilities.SupportCreature)
            {
                return false;
            }

            foreach (ElementalAffinity CreatureElement in GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity)
            {
                if (ItemUserAbilities.ListSupportElement.Contains(CreatureElement))
                {
                    return false;
                }
            }

            return true;
        }

        public bool HasSummoningConditions()
        {
            if (DiscardCardRequired > 0)
            {
                return true;
            }

            foreach (int RequiredTerritoryCount in DicTerrainRequiement.Values)
            {
                if (RequiredTerritoryCount > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public override bool KeepsAbilitiesWhenEquipped()
        {
            return GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ItemCreature;
        }

        public override Card DoCopy(Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffects, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            return new CreatureCard(this, DicRequirement, DicEffects, DicAutomaticSkillTarget, DicManualSkillTarget);
        }

        public CreatureCard CopyForHand(SorcererStreetBattleParams Params)
        {
            return (CreatureCard)Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
        }

        public void BecomeFatigued()
        {
            if (!GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Vigorous)
            {
                IsFatigued = true;
            }
        }

        public CreatureCard CopyForBattle()
        {
            CreatureCard Copy = new CreatureCard(this, null, null, null);
            Copy.MagicCost = MagicCost;
            Copy.Rarity = Rarity;
            Copy.CurrentHP = CurrentHP;
            Copy.MaxHP = MaxHP;
            Copy.CurrentST = CurrentST;
            Copy.BattleCount = BattleCount;
            Copy.IsFatigued = IsFatigued;
            Copy.GamePiece.SetPosition(GamePiece.Position);
            Copy.GlobalAbilities.Add(GlobalAbilities);
            if (EnchantAbilities != null)
            {
                Copy.EnchantAbilities = new CardAbilities(EnchantAbilities);
            }
            return Copy;
        }

        public void CopyBattleEnchant(Enchant BattleEnchant)
        {
            _Enchant = BattleEnchant;
            if (EnchantAbilities != null && EnchantAbilities.SelfDamageAfterHitSource != null)
            {
                EnchantAbilities.SelfDamageAfterHitSource = BattleEnchant;
            }
        }

        public string GetCurrentSubtype(SorcererStreetBattleContext.EffectActivationPhases Phase)
        {
            string ReplacementSubtype = GetCurrentAbilities(Phase).ReplacementSubtype;
            if (ReplacementSubtype.Length > 0)
            {
                return ReplacementSubtype;
            }

            return Subtype;
        }

        public void InitBattleBonuses()
        {
            BattleAbilities = new CardAbilities(GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant));
        }

        public bool IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases Phase)
        {
            return GetCurrentAbilities(Phase).EnchantParalysis;
        }

        public bool IsHPProtected(SorcererStreetBattleContext.EffectActivationPhases Phase)
        {
            return GetCurrentAbilities(Phase).HPProtection && !IsParalyzed(Phase);
        }

        public bool IsProtectedFromDamage(SorcererStreetBattleContext.EffectActivationPhases Phase)
        {
            CardAbilities Abilities = GetCurrentAbilities(Phase);
            return (Abilities.HPProtection || Abilities.DamageProtection) && !IsParalyzed(Phase);
        }

        public void ApplyEnchantParalysis()
        {
            SetEnchantParalysis(true);
        }

        private void SetEnchantParalysis(bool EnchantParalysis)
        {
            if (EnchantParalysis || EnchantAbilities != null)
            {
                GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).EnchantParalysis = EnchantParalysis;
            }
            if (BattleAbilities != null)
            {
                BattleAbilities.EnchantParalysis = EnchantParalysis;
            }
        }

        public CardAbilities GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases EffectActivationPhase)
        {
            if (EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Enchant)
            {
                if (EnchantAbilities == null)
                {
                    EnchantAbilities = new CardAbilities(Abilities);
                }
                return EnchantAbilities;
            }

            if (EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                if (BattleAbilities == null)
                {
                    InitBattleBonuses();
                }
                return BattleAbilities;
            }

            return Abilities;
        }

        public override BoardCardReward.RewardCategories GetRewardCategory()
        {
            ElementalAffinity[] ArrayElementAffinity = GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity;
            if (ArrayElementAffinity.Length > 1)
            {
                return BoardCardReward.RewardCategories.MultiElementCreature;
            }

            switch (ArrayElementAffinity[0])
            {
                case ElementalAffinity.Fire:
                    return BoardCardReward.RewardCategories.FireCreature;

                case ElementalAffinity.Water:
                    return BoardCardReward.RewardCategories.WaterCreature;

                case ElementalAffinity.Earth:
                    return BoardCardReward.RewardCategories.EarthCreature;

                case ElementalAffinity.Air:
                    return BoardCardReward.RewardCategories.AirCreature;

                default:
                    return BoardCardReward.RewardCategories.NeutralCreature;
            }
        }

        public override List<Texture2D> GetIcons(CardSymbols Symbols)
        {
            List<Texture2D> ListIcon = new List<Texture2D>();

            foreach (ElementalAffinity Affinity in Abilities.ArrayElementAffinity)
            {
                Texture2D Icon = GetElementIcon(Symbols, Affinity);
                if (Icon != null)
                {
                    ListIcon.Add(Icon);
                }
            }

            return ListIcon;
        }

        public static Texture2D GetElementIcon(CardSymbols Symbols, ElementalAffinity Affinity)
        {
            switch (Affinity)
            {
                case ElementalAffinity.Neutral:
                    return Symbols.sprElementNeutral;

                case ElementalAffinity.Fire:
                    return Symbols.sprElementFire;

                case ElementalAffinity.Water:
                    return Symbols.sprElementWater;

                case ElementalAffinity.Earth:
                    return Symbols.sprElementEarth;

                case ElementalAffinity.Air:
                    return Symbols.sprElementAir;

                default:
                    return null;
            }
        }

        public override ActionPanelSorcererStreet ActivateOnMap(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            return new ActionPanelConfirmCreatureSummon(Map, ActivePlayerIndex, this, Map.GetTerrain(Map.ListPlayer[ActivePlayerIndex].GamePiece.Position));
        }

        public void ClearEnchant()
        {
            if (Enchant != null)
            {
                Enchant = null;
                EnchantAbilities = null;
            }
        }

        public void ClearOnLoadAbilities()
        {
            if (AbilitiesBeforeOnLoad == null)
            {
                AbilitiesBeforeOnLoad = new CardAbilities(Abilities);
                return;
            }

            Abilities = new CardAbilities(AbilitiesBeforeOnLoad);
        }

        public void ClearAbilities()
        {
            EnchantAbilities = null;
            BattleAbilities = null;
        }

        public override void DrawCardInfo(CustomSpriteBatch g, CardSymbols Symbols, SpriteFont fntCardInfo, Player ActivePlayer, float OffsetX, float OffsetY, SorcererStreetMap Map = null)
        {
            base.DrawCardInfo(g, Symbols, fntCardInfo, ActivePlayer, OffsetX, OffsetY, Map);

            float Ratio = Constants.Height / 720f;
            for (int A = 0; A < Abilities.ArrayElementAffinity.Length; A++)
            {
                Texture2D Icon = GetElementIcon(Symbols, Abilities.ArrayElementAffinity[A]);
                if (Icon != null)
                {
                    DrawTypeIcon(g, Icon, OffsetX - 36 * A * Ratio, OffsetY);
                }
            }

            float WindowX = InfoWindowX * Ratio + OffsetX;
            float StatY = (InfoWindowY + 95) * Ratio + OffsetY;
            DrawInfoValue(g, fntCardInfo, Symbols.sprMenuST, CurrentST, new Vector2(WindowX + 39 * Ratio, StatY));
            DrawInfoValue(g, fntCardInfo, Symbols.sprMenuHP, CurrentHP, new Vector2(WindowX + 129 * Ratio, StatY));
            DrawInfoValue(g, fntCardInfo, Symbols.sprMenuMHP, MaxHP, new Vector2(WindowX + 219 * Ratio, StatY));

            List<Texture2D> ListConditionIcon = new List<Texture2D>();
            foreach (KeyValuePair<ElementalAffinity, int> TerrainRequirement in DicTerrainRequiement)
            {
                for (int T = 0; T < TerrainRequirement.Value; ++T)
                {
                    ListConditionIcon.Add(GetElementIcon(Symbols, TerrainRequirement.Key));
                }
            }

            for (int C = 0; C < DiscardCardRequired; ++C)
            {
                ListConditionIcon.Add(Symbols.sprDiscardedCard);
            }

            DrawConditionIcons(g, ListConditionIcon, OffsetX, OffsetY);
        }

        #region Properties

        public Enchant Enchant
        {
            get
            {
                return _Enchant;
            }
            set
            {
                if (_Enchant != value)
                {
                    SetEnchantParalysis(false);
                }
                _Enchant = value;
            }
        }

        #endregion
    }
}
