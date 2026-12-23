using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A mark a saved spell keeps on a creature for as long as it lasts (CreatureMark).
    public sealed class SavedCreatureMark
    {
        private readonly SavedCreature Creature;
        private readonly string MarkName;
        private readonly bool BarsAttacks;

        public SavedCreatureMark(SavedCreature Creature, CreatureMark KeptMark)
        {
            this.Creature = Creature;
            MarkName = KeptMark.MarkName;
            BarsAttacks = KeptMark.BarsAttacks;
        }

        public SavedCreatureMark(BinaryReader BR)
        {
            Creature = new SavedCreature(BR);
            MarkName = BR.ReadString();
            BarsAttacks = BR.ReadBoolean();
        }

        public void Write(BinaryWriter BW)
        {
            Creature.Write(BW);
            BW.Write(MarkName);
            BW.Write(BarsAttacks);
        }

        public void AddTo(ActiveSpell LastingSpell, DungeonParty Party)
        {
            PlayerCharacter MarkedCreature = Creature.GetCreature(LastingSpell.SpellUser, Party);
            if (MarkedCreature != null)
            {
                SpellClock MarkClock = new SpellClock(SpellClock.ClockEnds.SpellEnd, 0, MarkedCreature, LastingSpell.SpellUser, null);
                LastingSpell.AddMark(new CreatureMark(MarkedCreature, MarkName, MarkClock, BarsAttacks));
            }
        }
    }
}
