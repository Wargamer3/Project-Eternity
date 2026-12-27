using System.IO;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The first creature of its kind the sorcerer captured in the world. There is only one of each kind: the next ones they capture are common cards.
    /// It learns from each match it is played in, and its sorcerer chooses what it becomes.
    /// </summary>
    public sealed class FavoriteCreature
    {
        public const int MaximumBookCount = 2;

        // The common card of the creature, relative to the folder of the creature cards, without its extension.
        public readonly string CardPath;
        // What it is in the world, relative to the folder of the bestiary, without its extension. Empty for one that can't walk there.
        public readonly string BestiaryPath;
        // The model it wears in the world instead of the one of the bestiary. Empty for that one.
        public readonly string LookPath;
        public readonly FavoriteGrowth Growth;
        public string Name;
        public bool IsInBook;
        // It fell in a fight of the world, and stays in its card until its sorcerer rests or ends a match.
        public bool IsTired;
        // One more for each match it was played in.
        public int Age;
        // Every point it was given, spent or not.
        public int EarnedPoints;

        // Just captured: it has the name of its card.
        public FavoriteCreature(string CardPath, string BestiaryPath, string LookPath)
        {
            this.CardPath = CardPath;
            this.BestiaryPath = BestiaryPath;
            this.LookPath = LookPath;
            Growth = new FavoriteGrowth();
            CreatureCard CommonCard = new CreatureCard(CardPath, null, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
            Name = CommonCard.Name;
        }

        // From a save.
        public FavoriteCreature(BinaryReader BR)
        {
            CardPath = BR.ReadString();
            BestiaryPath = BR.ReadString();
            LookPath = BR.ReadString();
            Name = BR.ReadString();
            IsInBook = BR.ReadBoolean();
            IsTired = BR.ReadBoolean();
            Age = BR.ReadInt32();
            EarnedPoints = BR.ReadInt32();
            Growth = new FavoriteGrowth(BR);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(CardPath);
            BW.Write(BestiaryPath);
            BW.Write(LookPath);
            BW.Write(Name);
            BW.Write(IsInBook);
            BW.Write(IsTired);
            BW.Write(Age);
            BW.Write(EarnedPoints);
            Growth.Write(BW);
        }

        public bool CanWalk()
        {
            return BestiaryPath.Length > 0;
        }

        public int GetFreePoints()
        {
            return EarnedPoints - Growth.GetSpentPoints();
        }
    }
}
