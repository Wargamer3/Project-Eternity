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
    public class ItemCard : Card
    {
        public enum ItemTypes { Weapon, Armor, Tools, Scrolls }

        public const string ItemCardType = "Item";

        public ItemTypes ItemType;

        public string ItemActivationAnimationPath;
        public string InvaderDeathAnimationPath;
        public string DefenderDeathAnimationPath;


        public ItemCard(string Path, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            :base(Path, ItemCardType)
        {
            FileStream FS = new FileStream(ProjectEternity.Core.ContentPaths.GetReadPath("Content/Sorcerer Street/Item Cards/" + Path + ".pec"), FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            Name = BR.ReadString();
            Description = BR.ReadString();

            MagicCost = BR.ReadInt32();
            Rarity = (CardRarities)BR.ReadByte();
            ItemType = (ItemTypes)BR.ReadByte();

            SkillChainName = BR.ReadString();
            ItemActivationAnimationPath = BR.ReadString();
            InvaderDeathAnimationPath = BR.ReadString();
            DefenderDeathAnimationPath = BR.ReadString();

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

            if (!string.IsNullOrWhiteSpace(SkillChainName) && DicRequirement != null)
            {
                FileStream FSSkillChain = new FileStream(ProjectEternity.Core.ContentPaths.GetReadPath("Content/Sorcerer Street/Skill Chains/" + SkillChainName + ".pesc"), FileMode.Open, FileAccess.Read);
                BinaryReader BRSkillChain = new BinaryReader(FSSkillChain, Encoding.UTF8);
                BRSkillChain.BaseStream.Seek(0, SeekOrigin.Begin);

                int tvSkillsNodesCount = BRSkillChain.ReadInt32();
                ListActiveSkill = new List<BaseAutomaticSkill>(tvSkillsNodesCount);
                for (int N = 0; N < tvSkillsNodesCount; ++N)
                {
                    BaseAutomaticSkill ActiveSkill = new BaseAutomaticSkill(BRSkillChain, DicRequirement, DicEffect, DicAutomaticSkillTarget);

                    InitSkillChainTarget(ActiveSkill, DicAutomaticSkillTarget);

                    ListActiveSkill.Add(ActiveSkill);
                }

                BRSkillChain.Close();
                FSSkillChain.Close();
            }
            else
            {
                ListActiveSkill = new List<BaseAutomaticSkill>();
            }
            BR.Close();
            FS.Close();

            if (Content != null)
            {
                LoadCardAssets(Content);
            }
        }

        public ItemCard(ItemCard Clone, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget)
            : base(Clone.Path, ItemCardType)
        {
            Name = Clone.Name;
            Description = Clone.Description;
            ItemType = Clone.ItemType;
            ItemActivationAnimationPath = Clone.ItemActivationAnimationPath;
            InvaderDeathAnimationPath = Clone.InvaderDeathAnimationPath;
            DefenderDeathAnimationPath = Clone.DefenderDeathAnimationPath;

            SkillChainName = Clone.SkillChainName;

            if (!string.IsNullOrWhiteSpace(SkillChainName) && DicRequirement != null)
            {
                ListActiveSkill = new List<BaseAutomaticSkill>(Clone.ListActiveSkill.Count);

                for (int N = 0; N < Clone.ListActiveSkill.Count; ++N)
                {
                    BaseAutomaticSkill CloneSkill = new BaseAutomaticSkill(Clone.ListActiveSkill[N]);
                    CloneSkill.ReloadSkills(DicRequirement, DicEffect, DicAutomaticSkillTarget);

                    ListActiveSkill.Add(CloneSkill);
                }
            }
            else
            {
                ListActiveSkill = new List<BaseAutomaticSkill>();
            }

            ListSpell = new List<ManualSkill>();
            ListSpellName = new List<string>(Clone.ListSpellName);
            ListSpellActivationAnimationPath = new List<string>(Clone.ListSpellActivationAnimationPath);
            foreach (ManualSkill Spell in Clone.ListSpell)
            {
                ListSpell.Add(new ManualSkill(Spell));
            }

            sprCard = Clone.sprCard;
        }

        public override void LoadCardAssets(ContentManager Content)
        {
            sprCard = Content.Load<Texture2D>("Sorcerer Street/Item Cards/" + Path);
        }

        public override bool IsEquipmentRestricted(CreatureCard Creature)
        {
            return Array.IndexOf(Creature.ArrayItemLimit, ItemType) >= 0;
        }

        public override Card DoCopy(Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffects, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            ItemCard Copy = new ItemCard(this, DicRequirement, DicEffects, DicAutomaticSkillTarget);
            if (DicManualSkillTarget != null)
            {
                foreach (ManualSkill Spell in Copy.ListSpell)
                {
                    Spell.ReloadSkills(DicRequirement, DicEffects, DicAutomaticSkillTarget, DicManualSkillTarget);
                }
            }

            return Copy;
        }

        public override void DrawCardInfo(CustomSpriteBatch g, CardSymbols Symbols, SpriteFont fntCardInfo, Player ActivePlayer, float OffsetX, float OffsetY, SorcererStreetMap Map = null)
        {
            int BoxWidth = 620;
            int BoxHeight = 540;
            float InfoBoxX = Constants.Width - BoxWidth - 50 + OffsetX;
            float InfoBoxY = 108;
            int IconWidth = 17;
            int IconHeight = 32;

            float CurrentX = InfoBoxX + 10;
            float CurrentY = InfoBoxY + Constants.Height / 24;

            base.DrawCardInfo(g, Symbols, fntCardInfo, ActivePlayer, OffsetX, OffsetY, Map);

            switch (ItemType)
            {
                case ItemTypes.Weapon:
                    g.Draw(Symbols.sprItemsWeapon, new Vector2((int)InfoBoxX + BoxWidth - Constants.Width / 38, (int)CurrentY), Color.White);
                    break;

                case ItemTypes.Armor:
                    g.Draw(Symbols.sprItemsArmor, new Vector2((int)InfoBoxX + BoxWidth - Constants.Width / 38, (int)CurrentY), Color.White);
                    break;

                case ItemTypes.Tools:
                    g.Draw(Symbols.sprItemsTool, new Vector2((int)InfoBoxX + BoxWidth - Constants.Width / 38, (int)CurrentY), Color.White);
                    break;

                case ItemTypes.Scrolls:
                    g.Draw(Symbols.sprItemsArmor, new Vector2((int)InfoBoxX + BoxWidth - Constants.Width / 38, (int)CurrentY), Color.White);
                    break;
            }
        }

        public override BoardCardReward.RewardCategories GetRewardCategory()
        {
            switch (ItemType)
            {
                case ItemTypes.Weapon:
                    return BoardCardReward.RewardCategories.Weapon;

                case ItemTypes.Armor:
                    return BoardCardReward.RewardCategories.Armor;

                case ItemTypes.Tools:
                    return BoardCardReward.RewardCategories.Tool;

                default:
                    return BoardCardReward.RewardCategories.Scroll;
            }
        }

        public override List<Texture2D> GetIcons(CardSymbols Symbols)
        {
            switch (ItemType)
            {
                case ItemTypes.Weapon:
                    return new List<Texture2D>() { Symbols.sprItemsWeapon };

                case ItemTypes.Armor:
                    return new List<Texture2D>() { Symbols.sprItemsArmor };

                case ItemTypes.Tools:
                    return new List<Texture2D>() { Symbols.sprItemsTool };

                case ItemTypes.Scrolls:
                    return new List<Texture2D>() { Symbols.sprItemsScroll };
            }

            return null;
        }
    }
}
