using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The enchantment of the whole board. There is only one, a new one replaces it.
    /// </summary>
    public sealed class WorldEnchant
    {
        private const int RoundCount = 6;

        public readonly string Name;
        public readonly string SourceName;//Card that placed the enchantment
        public readonly string SourceDescription;
        public readonly int SourcePlayerIndex;
        public readonly GlobalCreatureAbilities Abilities;
        public readonly Enchant BattleEnchant;//Used by both creatures of every battle.
        public int RemainingRounds;

        public WorldEnchant(string Name, Card SourceCard, int SourcePlayerIndex, GlobalCreatureAbilities Abilities, Enchant BattleEnchant)
        {
            this.Name = Name;
            SourceName = SourceCard.Name;
            SourceDescription = SourceCard.Description;
            this.SourcePlayerIndex = SourcePlayerIndex;
            this.Abilities = Abilities;
            this.BattleEnchant = BattleEnchant;
            RemainingRounds = RoundCount;
        }

        public WorldEnchant(WorldEnchant Source, Enchant BattleEnchantCopy)
        {
            Name = Source.Name;
            SourceName = Source.SourceName;
            SourceDescription = Source.SourceDescription;
            SourcePlayerIndex = Source.SourcePlayerIndex;
            Abilities = Source.Abilities;
            BattleEnchant = BattleEnchantCopy;
            RemainingRounds = Source.RemainingRounds;
        }

        public WorldEnchant(BinaryReader BR, SorcererStreetMap Map)
        {
            Name = BR.ReadString();
            SourceName = BR.ReadString();
            SourceDescription = BR.ReadString();
            SourcePlayerIndex = BR.ReadInt32();
            RemainingRounds = BR.ReadInt32();
            Abilities = new GlobalCreatureAbilities(BR);
            if (BR.ReadBoolean())
            {
                BattleEnchant = new Enchant(BR, Map);
            }
        }

        public void Save(BinaryWriter BW, SorcererStreetMap Map)
        {
            BW.Write(Name);
            BW.Write(SourceName);
            BW.Write(SourceDescription);
            BW.Write(SourcePlayerIndex);
            BW.Write(RemainingRounds);
            Abilities.Save(BW);
            BW.Write(BattleEnchant != null);
            if (BattleEnchant != null)
            {
                BattleEnchant.Save(BW, Map);
            }
        }
    }
}
