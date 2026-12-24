namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Damage a Strike adds under a name, as that of a rage. Several sources of it don't add up: the highest amount counts, with its type.
    public sealed class NamedDamage
    {
        public readonly DamagePacket Packet;
        // True once a source gave it an amount: until then the Strike doesn't deal it.
        public bool IsDealt;
        private int Amount;
        // How many times the Strike deals the amount.
        private int Times;

        public NamedDamage(DamagePacket Packet)
        {
            this.Packet = Packet;
            Times = 1;
        }

        public void Raise(int SourceAmount, string SourceType, string StrikeType)
        {
            // Of the same amount, one with a type of its own takes the place of one with the type of the weapon.
            if (SourceAmount < Amount || (SourceAmount == Amount && SourceType.Length == 0))
            {
                return;
            }

            Amount = SourceAmount;
            Packet.Flat = Amount * Times;
            Packet.Type = SourceType;
            if (SourceType.Length == 0)
            {
                Packet.Type = StrikeType;
            }
        }

        public void Repeat()
        {
            Times++;
            Packet.Flat = Amount * Times;
        }
    }
}
