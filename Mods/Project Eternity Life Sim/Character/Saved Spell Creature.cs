using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature a saved spell affects, with what is left of the temporary Hit Points the spell gave it.
    public sealed class SavedSpellCreature
    {
        public readonly SavedCreature Creature;
        public readonly int TemporaryHitPoints;

        public SavedSpellCreature(SavedCreature Creature, int TemporaryHitPoints)
        {
            this.Creature = Creature;
            this.TemporaryHitPoints = TemporaryHitPoints;
        }

        public SavedSpellCreature(BinaryReader BR)
        {
            Creature = new SavedCreature(BR);
            TemporaryHitPoints = BR.ReadInt32();
        }

        public void Write(BinaryWriter BW)
        {
            Creature.Write(BW);
            BW.Write(TemporaryHitPoints);
        }
    }
}
