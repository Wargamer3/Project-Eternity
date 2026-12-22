namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One townsperson of npc1.cfg (NPC_INFO, NPC_BASE_DATA): number, name, how many abilities, the ability points given on joining (the most
    /// they recover to) and what each ability uses.
    /// </summary>
    public class DarkCloud2Townsperson
    {
        public const int AbilityCount = 4;

        /// <summary>
        /// The system's messages about each townsperson (_GET_PARTY_CHARA_MES_NO): 100 numbers each, of which their name, what they can do and why they refuse a house.
        /// </summary>
        public const int MessageAbility = 30;
        public const int MessageRefusal = 90;
        private static readonly int[] ArrayKindMessage = { 0, 10, 20, MessageAbility, 2 };
        private const int FirstMessage = 30000;
        private const int MessageStep = 100;

        public readonly int Number;
        public readonly string Name;
        public readonly string ModelName;
        public readonly int[] ArrayAbilityCost;
        public int AbilityNumber;
        public int MaximumPoints;

        /// <summary>
        /// The things only this townsperson does, which the talk at home offers over the three of everyone.
        /// </summary>
        public int ServiceCount;

        public DarkCloud2Townsperson(int Number, string Name, string ModelName)
        {
            this.Number = Number;
            this.Name = Name;
            this.ModelName = ModelName;
            ArrayAbilityCost = new int[AbilityCount];
            AbilityNumber = 0;
            MaximumPoints = 0;
            ServiceCount = 0;
        }

        /// <summary>
        /// The message of one of the kinds the scripts ask for (typetbl): the name, 3 what they can do, 4 what they offer at home.
        /// </summary>
        public static int GetKindMessageNumber(int TownspersonNumber, int Kind)
        {
            int Message = ArrayKindMessage[0];
            if (Kind >= 0 && Kind < ArrayKindMessage.Length)
            {
                Message = ArrayKindMessage[Kind];
            }

            return GetMessageNumber(TownspersonNumber, Message);
        }

        public static int GetMessageNumber(int TownspersonNumber, int Message)
        {
            return FirstMessage + TownspersonNumber * MessageStep + Message;
        }
    }
}
