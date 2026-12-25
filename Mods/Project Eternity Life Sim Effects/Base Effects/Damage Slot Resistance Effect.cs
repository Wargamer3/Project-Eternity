using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction of the character takes damage on raw magic: it spends a spell slot and resists all the damage by its rank, the lowest slot that is enough or else its
    // highest. Added at the Would Take Damage moment.
    public sealed class DamageSlotResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Damage Slot Resistance";

        public DamageSlotResistanceEffect()
            : base(Name, false)
        {
        }

        public DamageSlotResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return GetSlotRank() > 0;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Defender = Params.BattleContext.Self;
            int SlotRank = GetSlotRank();
            Defender.Combat.SpendSlotOfRank(SlotRank);
            Params.DamageContext.Reactions.ListProtection.Add(new DamageProtection(Defender, "All", SlotRank));
            return "Resistance " + SlotRank;
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        // The rank of the slot it spends. 0 when it has none left.
        private int GetSlotRank()
        {
            int IncomingDamage = 0;
            foreach (KeyValuePair<string, int> TypeDamage in Params.DamageContext.DicDamageByType)
            {
                IncomingDamage += TypeDamage.Value;
            }

            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            int SlotRank = 0;
            for (int R = 1; R < Combat.Slots.Length; R++)
            {
                if (Combat.HasSlotOfRank(R) && SlotRank < IncomingDamage)
                {
                    SlotRank = R;
                }
            }

            return SlotRank;
        }

        protected override BaseEffect DoCopy()
        {
            DamageSlotResistanceEffect NewEffect = new DamageSlotResistanceEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
