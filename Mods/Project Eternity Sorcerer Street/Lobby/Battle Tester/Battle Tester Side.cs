using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class BattleTesterSide
    {
        private const int CardWidth = 800;
        private const int CardHeight = 1000;
        private const int ItemWidth = 320;
        private const int ItemHeight = 400;
        private const int CardOffsetY = 80;
        private const int TextMargin = 20;

        public readonly string SideName;
        public readonly BattleCreatureInfo Combatant;
        private readonly bool IsDefender;

        public CreatureCard Creature;
        public Card Item;
        private Enchant CreatureEnchant;
        private Enchant PlayerEnchant;
        private string CreatureEnchantName;
        private string PlayerEnchantName;
        public int HP;
        public int ST;
        public int SupportSTBonus;

        public BattleTesterSide(string SideName, BattleCreatureInfo Combatant, bool IsDefender)
        {
            this.SideName = SideName;
            this.Combatant = Combatant;
            this.IsDefender = IsDefender;
            CreatureEnchantName = string.Empty;
            PlayerEnchantName = string.Empty;
            SupportSTBonus = 1;
        }

        public void SetCreature(CreatureCard ChosenCreature)
        {
            Creature = ChosenCreature;
            UpdateEnchantNames(string.Empty);
            HP = ChosenCreature.OriginalMaxHP;
            ST = ChosenCreature.OriginalST;
        }

        public void RemoveEnchants()
        {
            Creature.Enchant = null;
            Combatant.Owner.Enchant = null;
            UpdateEnchantNames(string.Empty);
        }

        public void UpdateEnchantNames(string NewEnchantName)
        {
            if (Creature.Enchant != CreatureEnchant)
            {
                CreatureEnchant = Creature.Enchant;
                CreatureEnchantName = GetEnchantName(CreatureEnchant, NewEnchantName);
            }

            if (Combatant.Owner.Enchant != PlayerEnchant)
            {
                PlayerEnchant = Combatant.Owner.Enchant;
                PlayerEnchantName = GetEnchantName(PlayerEnchant, NewEnchantName);
            }
        }

        private static string GetEnchantName(Enchant AppliedEnchant, string NewEnchantName)
        {
            if (AppliedEnchant == null || NewEnchantName.Length > 0)
            {
                return NewEnchantName;
            }

            return AppliedEnchant.Skill.Name;
        }

        public bool HasEnchant()
        {
            return CreatureEnchantName.Length > 0 || PlayerEnchantName.Length > 0;
        }

        public string GetEnchantNames()
        {
            if (!HasEnchant())
            {
                return "None";
            }

            if (CreatureEnchantName.Length == 0)
            {
                return PlayerEnchantName;
            }

            if (PlayerEnchantName.Length == 0)
            {
                return CreatureEnchantName;
            }

            return CreatureEnchantName + ", " + PlayerEnchantName;
        }

        public string GetItemName()
        {
            if (Item == null)
            {
                return "None";
            }

            return Item.Name;
        }

        public void ReturnCardsToBattle()
        {
            Combatant.Creature = Creature;
            Combatant.Item = Item;
        }

        public void ResetStats()
        {
            Creature.CurrentHP = HP;
            Creature.CurrentST = ST;
            Combatant.BonusHP = 0;
            Combatant.BonusST = 0;
            Combatant.LandHP = 0;
            Combatant.DamageNeutralizedByOpponent = 0;
            Combatant.DamageReceived = 0;
            Combatant.DamageReflectedByOpponent = 0;
            Combatant.DamageReceivedIgnoreLandBonus = false;
            Combatant.Animation = CreatureCardAnimation.CreateStandingCard(Creature, IsDefender);
        }

        public void Draw(CustomSpriteBatch g, SpriteFont fntText, int X, int Y, Color ColorText)
        {
            float Ratio = Constants.Height / 2160f;
            int CardY = Y + CardOffsetY;
            Rectangle CreatureRectangle = new Rectangle((int)(X * Ratio), (int)(CardY * Ratio), (int)(CardWidth * Ratio), (int)(CardHeight * Ratio));

            g.DrawString(fntText, SideName + ": " + Creature.Name, new Vector2((int)(X * Ratio), (int)(Y * Ratio)), ColorText);
            g.Draw(Creature.sprCard, CreatureRectangle, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.9f);

            if (Item != null)
            {
                int ItemX = X + CardWidth - ItemWidth;
                int ItemY = CardY + CardHeight - ItemHeight;
                Rectangle ItemRectangle = new Rectangle((int)(ItemX * Ratio), (int)(ItemY * Ratio), (int)(ItemWidth * Ratio), (int)(ItemHeight * Ratio));
                g.Draw(Item.sprCard, ItemRectangle, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.9f);
            }

            string StatsText = "ST " + ST + "   HP " + HP + "/" + Creature.MaxHP;
            g.DrawString(fntText, StatsText, new Vector2((int)(X * Ratio), (int)((CardY + CardHeight + TextMargin) * Ratio)), ColorText);
        }
    }
}
