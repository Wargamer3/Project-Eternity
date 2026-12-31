namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The precision damage a Strike still deals when it fails without a critical failure: dice, and what their total is divided by, as half the damage of a finishing blow.
    public sealed class FailurePrecisionDice
    {
        public readonly int DiceCount;
        public readonly int DiceFaces;
        public readonly int Divisor;

        public FailurePrecisionDice(int DiceCount, int DiceFaces, int Divisor)
        {
            this.DiceCount = DiceCount;
            this.DiceFaces = DiceFaces;
            this.Divisor = Divisor;
        }

        // Its damage has the type of the attack. DieFace: the face every die shows, or 0 to roll them.
        public DamagePacket CreatePacket(string DamageType, int DieFace)
        {
            DamagePacket Dice = new DamagePacket();
            Dice.Count = DiceCount;
            Dice.Faces = DiceFaces;
            DamagePacket Packet = new DamagePacket();
            Packet.Type = DamageType;
            Packet.Flat = FightRoll.PacketAmount(Dice, DieFace, false, null, null) / Divisor;
            return Packet;
        }
    }
}
