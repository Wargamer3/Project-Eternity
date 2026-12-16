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

        public readonly int OriginalMaxHP;
        public readonly int OriginalST;

        public int MaxHP;
        public int CurrentHP;
        public int CurrentST;
        public string Subtype;
        public readonly byte DiscardCardRequired;
        public readonly float BoardScale;//Size of the model standing on a square, relative to its battle size

        public ElementalAffinity[] ArrayLandLimit;
        public ItemCard.ItemTypes[] ArrayItemLimit;

        public Dictionary<ElementalAffinity, int> DicTerrainRequiement;//Number of owned terrain of a certain type

        public int DiscardCost;
        public float TollMultiplier = 1;

        public string AttackAnimationPath;
        public string InvaderDeathAnimationPath = string.Empty;
        public string DefenderDeathAnimationPath = string.Empty;
        public string DeathSoundPath = string.Empty;
        public string IdleAnimationPath = "Default";
        public string MoveInAnimationPath = "Move In";
        public string AttackStartAnimationPath = "Start";
        public string AttackEndAnimationPath = "End Hit";
        public bool UseCardAnimation = true;

        public SorcererStreetUnit GamePiece;

        private CardAbilities Abilities;
        private CardAbilities EnchantAbilities;//Based on Abilities
        private CardAbilities BattleAbilities;//Based on EnchantAbilities
        public readonly GlobalCreatureAbilities GlobalAbilities;

        private Enchant _Enchant;
        public readonly int TerritoryAbilityCost;
        public ManualSkill TerritoryAbility;
        public SpellAnimationSettings TerritoryAnimationSettings;
        public bool SacrificeAfterSpell;
        private readonly ContentManager TemplateModelContent;
        private ContentManager CardAssetContent;


        public CreatureCard(string Path)
            : base(Path, CreatureCardType)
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
            : this(Path, Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget, true)
        {
        }

        public CreatureCard(string Path, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget, bool LoadBoardModel)
            : this(Path)
        {
            using (BinaryReader BR = new BinaryReader(File.OpenRead(ProjectEternity.Core.ContentPaths.GetReadPath("Content/Sorcerer Street/Creature Cards/" + Path + ".pec")), Encoding.UTF8))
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
                OriginalMaxHP = BR.ReadInt32();
                OriginalST = BR.ReadInt32();
                Subtype = BR.ReadString();
                SkillChainName = BR.ReadString();
                TerritoryAbilityCost = BR.ReadInt32();

                LoadSpells(BR, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                LoadAffinitiesAndRestrictions(BR);

                string TerritoryAnimationPath = null;
                if (TerritoryAbility != null)
                {
                    TerritoryAnimationPath = ListSpellActivationAnimationPath[0];
                }
                TerritoryAnimationSettings = SpellAnimationSettings.ReadCardData(BR, TerritoryAnimationPath);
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
                LoadCardAssets(Content, LoadBoardModel);
                if (!LoadBoardModel && !string.IsNullOrEmpty(GamePiece.GltfPath))
                {
                    TemplateModelContent = Content;
                }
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
            : base(Clone.Path, CreatureCardType)
        {
            GlobalAbilities = new GlobalCreatureAbilities();
            Name = Clone.Name;
            Description = Clone.Description;

            OriginalMaxHP = Clone.OriginalMaxHP;
            OriginalST = Clone.OriginalST;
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
            if (Clone.TerritoryAnimationSettings != null)
            {
                TerritoryAnimationSettings = Clone.TerritoryAnimationSettings.Copy();
            }

            SkillChainName = Clone.SkillChainName;
            for (int S = 0; S < Clone.ListSpell.Count; ++S)
            {
                ManualSkill OriginalSpell = Clone.ListSpell[S];
                ManualSkill SpellCopy = new ManualSkill(OriginalSpell);
                if (DicManualSkillTarget != null)
                {
                    SpellCopy.ReloadSkills(DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                }
                ListSpell.Add(SpellCopy);
                ListSpellName.Add(Clone.ListSpellName[S]);
                ListSpellActivationAnimationPath.Add(Clone.ListSpellActivationAnimationPath[S]);
                if (Clone.TerritoryAbility == OriginalSpell)
                {
                    TerritoryAbility = SpellCopy;
                }
            }

            Abilities = new CardAbilities(Clone.Abilities);
            ArrayLandLimit = (ElementalAffinity[])Clone.ArrayLandLimit.Clone();
            ArrayItemLimit = (ItemCard.ItemTypes[])Clone.ArrayItemLimit.Clone();
            DicTerrainRequiement = new Dictionary<ElementalAffinity, int>(Clone.DicTerrainRequiement);

            if (!string.IsNullOrWhiteSpace(SkillChainName) && DicRequirement != null)
            {
                foreach (BaseAutomaticSkill OriginalSkill in Clone.ListActiveSkill)
                {
                    BaseAutomaticSkill SkillCopy = new BaseAutomaticSkill(OriginalSkill);
                    SkillCopy.ReloadSkills(DicRequirement, DicEffect, DicAutomaticSkillTarget);
                    ListActiveSkill.Add(SkillCopy);
                }
            }

            GamePiece = new SorcererStreetUnit();
            sprCard = Clone.sprCard;
            GamePiece.GltfPath = Clone.GamePiece.GltfPath;
            if (Clone.TemplateModelContent != null)
            {
                GamePiece.SetCreatureBoardModel(SorcererStreetGltf.LoadBoardModel(Clone.TemplateModelContent, sprCard, GamePiece.GltfPath));
            }
            else
            {
                GamePiece.SetCreatureBoardModel(Clone.GamePiece.UnitGltfModel);
            }
            if (string.IsNullOrEmpty(GamePiece.GltfPath) && Clone.GamePiece.Unit3DModel != null)
            {
                GamePiece.Unit3DModel = new AnimatedModelTransparent(Clone.GamePiece.Unit3DModel);
            }

            if (TextParser != null)
            {
                DescriptionText = TextParser.Copy();
            }

            ActivateOnCreatedSkills();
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
                TerritoryAbility = ListSpell[0];
                TerritoryAbility.ActivationCost = TerritoryAbilityCost;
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
                    InitSkillChainTarget(Skill, DicAutomaticSkillTarget);
                    ListActiveSkill.Add(Skill);
                }
            }
        }

        internal void ReloadCardAssets(ContentManager Content)
        {
            if (CardAssetContent != Content || sprCard.IsDisposed)
            {
                LoadCardAssets(Content, true);
            }
        }

        private void LoadCardAssets(ContentManager Content, bool LoadBoardModel)
        {
            Texture2D CardTexture = Content.Load<Texture2D>("Sorcerer Street/Creature Cards/" + Path);
            string ModelPath = "Sorcerer Street/Models/Creatures/" + Path + "/" + Name;
            string GlbPath = ContentPaths.GetReadPath(System.IO.Path.Combine("Content", ModelPath + ".glb"));
            if (File.Exists(GlbPath))
            {
                ProjectEternity.Core.Rendering.Animated3DModel BoardModel = null;
                if (LoadBoardModel)
                {
                    BoardModel = SorcererStreetGltf.LoadBoardModel(Content, CardTexture, GlbPath);
                }
                GamePiece.SetCreatureBoardModel(BoardModel);
                GamePiece.GltfPath = GlbPath;
                GamePiece.Unit3DModel = null;
            }
            else
            {
                AnimatedModelTransparent BoardModel = AnimatedModelTransparent.Load(Content, ModelPath);
                BoardModel.DisableLights();
                GamePiece.Unit3DModel = BoardModel;
                GamePiece.GltfPath = null;
                GamePiece.SetCreatureBoardModel(null);
            }

            sprCard = CardTexture;
            CardAssetContent = Content;
        }

        private void ActivateOnCreatedSkills()
        {
            string OnCreated = BaseSkillRequirement.OnCreatedRequirementName;
            BattleCreatureInfo CreatedCreature = null;
            foreach (BaseAutomaticSkill Skill in ListActiveSkill)
            {
                if (Skill.CurrentSkillLevel.ActivationsCount == 0)
                {
                    continue;
                }

                foreach (BaseSkillActivation Activation in Skill.CurrentSkillLevel.ListActivation)
                {
                    bool IsOnCreatedActivation = false;
                    foreach (BaseSkillRequirement Requirement in Activation.ListRequirement)
                    {
                        if (Requirement.SkillRequirementName == OnCreated)
                        {
                            IsOnCreatedActivation = true;
                            break;
                        }
                    }
                    if (!IsOnCreatedActivation || !Activation.CanActivate(OnCreated, Skill.Name))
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

        // An effect a card plays when it is created only knows that card: it has no opponent and belongs to no battle.
        private static void ExecuteCreatedEffect(SorcererStreetEffect Effect, BattleCreatureInfo CreatedCreature)
        {
            if (Effect.Params == null)
            {
                Effect.Params = new SorcererStreetBattleParams();
            }

            SorcererStreetBattleContext Context = Effect.Params.GlobalContext;
            Context.SelfCreature = CreatedCreature;
            Context.OpponentCreature = new BattleCreatureInfo();
            Context.EffectActivationPhase = SorcererStreetBattleContext.EffectActivationPhases.None;
            Effect.ExecuteEffect();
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

        public CreatureCard CopyForBattle()
        {
            CreatureCard Copy = new CreatureCard(this, null, null, null);
            Copy.MagicCost = MagicCost;
            Copy.Rarity = Rarity;
            Copy.CurrentHP = CurrentHP;
            Copy.MaxHP = MaxHP;
            Copy.CurrentST = CurrentST;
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

        public void InitBattleBonuses()
        {
            BattleAbilities = new CardAbilities(GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant));
        }

        public bool IsParalyzed(SorcererStreetBattleContext.EffectActivationPhases Phase)
        {
            return GetCurrentAbilities(Phase).EnchantParalysis;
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

        private static Texture2D GetElementIcon(CardSymbols Symbols, ElementalAffinity Affinity)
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
            return new ActionPanelConfirmCreatureSummon(Map, ActivePlayerIndex, this);
        }

        public void ClearEnchant()
        {
            if (Enchant != null)
            {
                Enchant = null;
                EnchantAbilities = null;
            }
        }

        public void ClearAbilities()
        {
            EnchantAbilities = null;
            BattleAbilities = null;
        }

        public override void DrawCardInfo(CustomSpriteBatch g, CardSymbols Symbols, SpriteFont fntCardInfo, Player ActivePlayer, float OffsetX, float OffsetY, SorcererStreetMap Map = null)
        {
            float InfoBoxX = Constants.Width - BoxWidth - 50 + OffsetX;
            float InfoBoxY = 108 + OffsetY;
            int IconWidth = 17;
            int IconHeight = 32;

            base.DrawCardInfo(g, Symbols, fntCardInfo, ActivePlayer, OffsetX, OffsetY, Map);

            float CurrentX = InfoBoxX + 10;
            float CurrentY = InfoBoxY + 50;

            for (int A = 0; A < Abilities.ArrayElementAffinity.Length; A++)
            {
                Texture2D Icon = GetElementIcon(Symbols, Abilities.ArrayElementAffinity[A]);
                if (Icon != null)
                {
                    float IconX = MathF.Truncate(InfoBoxX) + BoxWidth - 60 - 60 * A;
                    g.Draw(Icon, new Vector2(IconX, MathF.Truncate(CurrentY)), Color.White);
                }
            }

            CurrentX = InfoBoxX + 50;
            CurrentY += 48;
            int StatIconY = Convert.ToInt32(MathF.Truncate(CurrentY));

            g.Draw(Symbols.sprMenuST, new Rectangle(Convert.ToInt32(MathF.Truncate(CurrentX)), StatIconY, IconWidth, IconHeight), Color.White);
            g.DrawStringVerticallyAligned(fntCardInfo, CurrentST.ToString(), new Vector2(CurrentX + 20, CurrentY + IconHeight / 2 + 2), SorcererStreetMap.TextColor);

            CurrentX += 100;
            g.Draw(Symbols.sprMenuHP, new Rectangle(Convert.ToInt32(MathF.Truncate(CurrentX)), StatIconY, IconWidth, IconHeight), Color.White);
            g.DrawStringVerticallyAligned(fntCardInfo, CurrentHP.ToString(), new Vector2(CurrentX + 20, CurrentY + IconHeight / 2 + 2), SorcererStreetMap.TextColor);

            CurrentX += 100;
            g.Draw(Symbols.sprMenuMHP, new Rectangle(Convert.ToInt32(MathF.Truncate(CurrentX)), StatIconY, IconWidth, IconHeight), Color.White);
            g.DrawStringVerticallyAligned(fntCardInfo, MaxHP.ToString(), new Vector2(CurrentX + 20, CurrentY + IconHeight / 2 + 2), SorcererStreetMap.TextColor);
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
