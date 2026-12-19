namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One townsperson of npc1.cfg (NPC_INFO, NPC_BASE_DATA): number, name, how many abilities, the ability points given on joining (the most
    /// they recover to) and what each ability uses.
    /// </summary>
    public class DarkCloud2Townsperson
    {
        public const int AbilityCount = 4;

        public readonly int Number;
        public readonly string Name;
        public readonly int[] ArrayAbilityCost;
        public int AbilityNumber;
        public int MaximumPoints;

        public DarkCloud2Townsperson(int Number, string Name)
        {
            this.Number = Number;
            this.Name = Name;
            ArrayAbilityCost = new int[AbilityCount];
            AbilityNumber = 0;
            MaximumPoints = 0;
        }
    }
}
