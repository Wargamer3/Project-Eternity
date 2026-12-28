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
    public class SpellCard : Card
    {

        public enum SpellTypes
        {
            SingleFlash,//Offsensive attack for a single target
            MultiFlash,
            SingleEnchant,//Enchant a creature or a Player
            MultiEnchant,
            World,//??
            Secret//??
        }

        public const string SpellCardType = "Spell";
        private const string DiscardedCardRequirementName = "Sorcerer Street Discarded Card";

        public SpellTypes SpellType;

        public bool Doublecast;
        public int DiscardCost;
        public SpellAnimationSettings AnimationSettings;

        public SpellCard(string Path, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : base(Path, SpellCardType)
        {
            using FileStream FS = new FileStream(ProjectEternity.Core.ContentPaths.GetReadPath("Content/" + AssetPath + ".pec"), FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
            Name = BR.ReadString();
            Description = BR.ReadString();
            FlavorText = BR.ReadString();
            Tags = BR.ReadString();
            Doublecast = BR.ReadBoolean();
            IsHidden = BR.ReadBoolean();
            MagicCost = BR.ReadInt32();
            DiscardCost = BR.ReadByte();
            Rarity = (CardRarities)BR.ReadByte();
            SpellType = (SpellTypes)BR.ReadByte();
            byte ListSpellCount = BR.ReadByte();
            ListSpell = new List<ManualSkill>(ListSpellCount);
            ListSpellName = new List<string>(ListSpellCount);
            ListSpellActivationAnimationPath = new List<string>(ListSpellCount);
            for (int S = 0; S < ListSpellCount; ++S)
            {
                string SpellName = BR.ReadString();
                string SpellActivationAnimationPath = BR.ReadString();
                if (!string.IsNullOrEmpty(SpellName))
                {
                    ListSpell.Add(new ManualSkill("Content/Sorcerer Street/Spells/" + SpellName + ".pes", DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget));
                    ListSpellName.Add(SpellName);
                    ListSpellActivationAnimationPath.Add(SpellActivationAnimationPath);
                }
            }

            ListActiveSkill = new List<BaseAutomaticSkill>();
            string SpellVisual = null;
            if (ListSpell.Count != 0)
            {
                SpellVisual = ListSpellActivationAnimationPath[0];
            }
            AnimationSettings = SpellAnimationSettings.ReadCardData(BR, SpellVisual);
            BR.Close();
            FS.Close();
            if (Content != null)
            {
                LoadCardAssets(Content);
            }
        }

        public SpellCard(SpellCard Clone, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : base(Clone.Path, SpellCardType)
        {
            Name = Clone.Name;
            Description = Clone.Description;
            FlavorText = Clone.FlavorText;
            Tags = Clone.Tags;
            SpellType = Clone.SpellType;
            Doublecast = Clone.Doublecast;
            DiscardCost = Clone.DiscardCost;
            if (Clone.AnimationSettings != null)
            {
                AnimationSettings = Clone.AnimationSettings.Copy();
            }

            SkillChainName = Clone.SkillChainName;
            ListSpell = new List<ManualSkill>(Clone.ListSpell.Count);
            ListSpellName = new List<string>(Clone.ListSpell.Count);
            ListSpellActivationAnimationPath = new List<string>(Clone.ListSpell.Count);

            for (int S = 0; S < Clone.ListSpell.Count; ++S)
            {
                ManualSkill Spell = new ManualSkill(Clone.ListSpell[S]);
                Spell.ReloadSkills(DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);

                ListSpell.Add(Spell);
                ListSpellName.Add(Clone.ListSpellName[S]);
                ListSpellActivationAnimationPath.Add(Clone.ListSpellActivationAnimationPath[S]);
            }

            sprCard = Clone.sprCard;
        }

        public override bool IsSpellOfType(SpellTypes SpellType)
        {
            return this.SpellType == SpellType;
        }

        public override Card DoCopy(Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffects, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            return new SpellCard(this, DicRequirement, DicEffects, DicAutomaticSkillTarget, DicManualSkillTarget);
        }

        public override void LoadCardAssets(ContentManager Content)
        {
            sprCard = LoadIllustration(Content);
        }

        public override Texture2D LoadIllustration(ContentManager Content)
        {
            return Content.Load<Texture2D>(AssetPath);
        }

        public override void DrawCardInfo(CustomSpriteBatch g, CardSymbols Symbols, SpriteFont fntCardInfo, Player ActivePlayer, float OffsetX, float OffsetY, SorcererStreetMap Map = null)
        {
            base.DrawCardInfo(g, Symbols, fntCardInfo, ActivePlayer, OffsetX, OffsetY, Map);

            switch (SpellType)
            {
                case SpellTypes.SingleEnchant:
                    DrawTypeIcon(g, Symbols.sprEnchantSingle, OffsetX, OffsetY);
                    break;

                case SpellTypes.MultiEnchant:
                    DrawTypeIcon(g, Symbols.sprEnchantMultiple, OffsetX, OffsetY);
                    break;

                case SpellTypes.SingleFlash:
                    DrawTypeIcon(g, Symbols.sprSpellsSingle, OffsetX, OffsetY);
                    break;

                case SpellTypes.MultiFlash:
                    DrawTypeIcon(g, Symbols.sprSpellsMultiple, OffsetX, OffsetY);
                    break;
            }

            List<Texture2D> ListConditionIcon = new List<Texture2D>();
            for (int C = 0; C < DiscardCost; ++C)
            {
                ListConditionIcon.Add(Symbols.sprDiscardedCard);
            }

            DrawConditionIcons(g, ListConditionIcon, OffsetX, OffsetY);
        }

        public bool IsEnchant()
        {
            return SpellType == SpellTypes.SingleEnchant || SpellType == SpellTypes.MultiEnchant;
        }

        public bool CanActivateOnMap(SorcererStreetMap Map, Player SpellUser)
        {
            if (ListSpell.Count == 0)
            {
                return false;
            }

            ManualSkill Spell = ListSpell[0];
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            SpellActivationContext UntargetedSpellContext = new SpellActivationContext(SpellUser, this);
            UntargetedSpellContext.Target = null;
            Params.GlobalSpellContext = UntargetedSpellContext;

            return Spell.Target.CanActivateOnTarget(Spell);
        }

        public override ActionPanelSorcererStreet ActivateOnMap(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            OpenSpell(Map, new SpellActivationContext(Map.ListPlayer[ActivePlayerIndex], this));
            return null;
        }

        /// <summary>
        /// Opens the first choice of the spell: the discarded card with a Synthesis, otherwise the target.
        /// </summary>
        public void OpenSpell(SorcererStreetMap Map, SpellActivationContext SpellContext)
        {
            Map.SorcererStreetParams.GlobalSpellContext = SpellContext;
            if (!HasSynthesis())
            {
                ListSpell[0].ActiveSkillFromMenu();
                return;
            }

            List<Card> ListDiscardChoice = new List<Card>(ActionPanelSpellDiscards.GetDiscardChoices(SpellContext.SpellUser, this, new List<Card>(), null));
            if (ListDiscardChoice.Count == 0)
            {
                ActionPanelSpellChoiceMessage.ShowCastFailure(Map, SpellContext.SpellUser, this, SpellContext.Source, "Not enough cards to pay the discard cost.");
                return;
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSynthesisDiscard(Map, SpellContext, ListDiscardChoice));
        }

        /// <summary>
        /// The second spell of the card is its version after a Synthesis.
        /// </summary>
        public override bool HasSynthesis()
        {
            return ListSpell.Count > 1;
        }

        public bool IsSynthesizedBy(SorcererStreetMap Map, SpellActivationContext SpellContext, Card DiscardedCard)
        {
            SpellActivationContext DiscardContext = new SpellActivationContext(SpellContext);
            DiscardContext.ListDiscardedCard = new List<Card>() { DiscardedCard };
            return GetSpellForDiscard(Map, DiscardContext) != ListSpell[0];
        }

        public ManualSkill GetSpellForDiscard(SorcererStreetMap Map, SpellActivationContext SpellContext)
        {
            if (!HasSynthesis())
            {
                return ListSpell[0];
            }

            Map.GlobalSorcererStreetBattleContext.SpellContext = SpellContext;
            foreach (BaseSkillRequirement SynthesisRequirement in ListSpell[1].ListRequirement)
            {
                if (SynthesisRequirement.SkillRequirementName == DiscardedCardRequirementName && !SynthesisRequirement.CanActivatePassive())
                {
                    return ListSpell[0];
                }
            }

            return ListSpell[1];
        }

        public override BoardCardReward.RewardCategories GetRewardCategory()
        {
            switch (SpellType)
            {
                case SpellTypes.SingleFlash:
                    return BoardCardReward.RewardCategories.SingleFlash;

                case SpellTypes.MultiFlash:
                    return BoardCardReward.RewardCategories.MultiFlash;

                case SpellTypes.SingleEnchant:
                    return BoardCardReward.RewardCategories.SingleEnchant;

                case SpellTypes.MultiEnchant:
                    return BoardCardReward.RewardCategories.MultiEnchant;

                default:
                    return BoardCardReward.RewardCategories.None;
            }
        }

        public override List<Texture2D> GetIcons(CardSymbols Symbols)
        {
            switch (SpellType)
            {
                case SpellTypes.SingleEnchant:
                    return new List<Texture2D>() { Symbols.sprEnchantSingle };

                case SpellTypes.MultiEnchant:
                    return new List<Texture2D>() { Symbols.sprEnchantMultiple };

                case SpellTypes.SingleFlash:
                    return new List<Texture2D>() { Symbols.sprSpellsSingle };

                case SpellTypes.MultiFlash:
                    return new List<Texture2D>() { Symbols.sprSpellsMultiple };
            }

            return null;
        }
    }
}
