using System.IO;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The first creature of its kind the sorcerer captured in the world. There is only one of each kind: the next ones they capture are common cards.
    /// </summary>
    public sealed class FavoriteCreature
    {
        public const int MaximumBookCount = 2;

        // The common card of the creature, relative to the folder of the creature cards, without its extension.
        public readonly string CardPath;
        public readonly string Name;
        public bool IsInBook;

        // Just captured: it has the name of its card.
        public FavoriteCreature(string CardPath)
        {
            this.CardPath = CardPath;
            CreatureCard CommonCard = new CreatureCard(CardPath, null, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
            Name = CommonCard.Name;
        }

        // From a save.
        public FavoriteCreature(BinaryReader BR)
        {
            CardPath = BR.ReadString();
            Name = BR.ReadString();
            IsInBook = BR.ReadBoolean();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(CardPath);
            BW.Write(Name);
            BW.Write(IsInBook);
        }
    }
}
