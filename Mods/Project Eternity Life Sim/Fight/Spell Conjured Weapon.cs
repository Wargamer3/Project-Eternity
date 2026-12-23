using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon a spell makes for each creature it affects, as a sword of fire. It appears in the creature's hands, or on the ground in its space when they aren't free, and
    // is gone when the spell ends, wherever it is.
    public sealed class SpellConjuredWeapon
    {
        // How far from the spell user the weapons it made are looked for on the ground.
        private const float SearchFeet = 1000f;

        private readonly string WeaponPath;
        private readonly string DamageType;
        // The damage of that type another creature takes each time it touches the weapon, Strikes with it or tries to Disarm it. 0 dice for none.
        private readonly int TouchDiceCount;
        private readonly int TouchDiceFaces;
        private readonly Dictionary<Weapon, PlayerCharacter> DicReceiverByWeapon;

        public SpellConjuredWeapon(string WeaponPath, string DamageType, int TouchDiceCount, int TouchDiceFaces)
        {
            this.WeaponPath = WeaponPath;
            this.DamageType = DamageType;
            this.TouchDiceCount = TouchDiceCount;
            this.TouchDiceFaces = TouchDiceFaces;
            DicReceiverByWeapon = new Dictionary<Weapon, PlayerCharacter>();
        }

        public Weapon CreateWeapon()
        {
            Weapon MadeWeapon = new Weapon(WeaponPath, null);
            MadeWeapon.EnsureTraits();
            MadeWeapon.DamageType = DamageType;
            return MadeWeapon;
        }

        public bool HasMade(Weapon HeldWeapon)
        {
            return HeldWeapon != null && DicReceiverByWeapon.ContainsKey(HeldWeapon);
        }

        public void Give(Skirmish Fight, PlayerCharacter Receiver)
        {
            Weapon MadeWeapon = CreateWeapon();
            DicReceiverByWeapon.Add(MadeWeapon, Receiver);
            if (WeaponGrip.CountUsableHands(Receiver) < MadeWeapon.GetRequiredHandCount() || !Receiver.Inventory.CanCarryAdditionalWeapon(MadeWeapon))
            {
                CombatFrame.FrameOf(Receiver).AddDroppedWeapon(MadeWeapon, Receiver.Position, Receiver);
                Fight.ReportOutcome(new CombatLogLine().AddText("The ").AddAction(MadeWeapon.Name).AddText(" falls to the ground at the feet of ").AddCombatant(Receiver).AddText("."));
                return;
            }

            Receiver.Combat.PickUpHeldWeapon(MadeWeapon);
            Receiver.Combat.HoldAsPrimary(MadeWeapon);
            Fight.ReportOutcome(new CombatLogLine().AddText("The ").AddAction(MadeWeapon.Name).AddText(" appears in the hands of ").AddCombatant(Receiver).AddText("."));
        }

        // The weapons vanish from the hands that hold them or from the ground.
        public void TakeBack(PlayerCharacter SpellUser)
        {
            List<PlayerCharacter> ListHolder = new List<PlayerCharacter>(DicReceiverByWeapon.Values);
            if (SpellUser.Combat.CombatEncounter != null)
            {
                ListHolder.AddRange(SpellUser.Combat.CombatEncounter.Fight.Bodies);
            }

            foreach (Weapon MadeWeapon in DicReceiverByWeapon.Keys)
            {
                foreach (PlayerCharacter Holder in ListHolder)
                {
                    if (Holder.Combat.ListWeapon != null && Holder.Combat.ListWeapon.Contains(MadeWeapon))
                    {
                        Holder.Combat.DiscardWeapon(MadeWeapon);
                    }
                }

                foreach (MapInfo SearchedChunk in ChunkCross.ChunksNear(CombatFrame.FrameOf(SpellUser), SpellUser.Position, PracticeMath.ToUnits(SearchFeet)))
                {
                    SearchedChunk.RemoveDroppedWeapon(MadeWeapon);
                }
            }

            DicReceiverByWeapon.Clear();
        }

        // A weapon a spell made hurts the creature that handles it, unless the creature cast the spell or the weapon was made for it.
        public static void HurtHandler(Skirmish Fight, PlayerCharacter Handler, Weapon HandledWeapon)
        {
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                foreach (ActiveSpell CastSpell in Combatant.ActiveSpells.GetCastSpells())
                {
                    if (Combatant != Handler && CastSpell.ConjuredWeapon != null && CastSpell.ConjuredWeapon.HasMade(HandledWeapon))
                    {
                        CastSpell.ConjuredWeapon.HurtOtherCreature(Fight, Handler, HandledWeapon);
                        return;
                    }
                }
            }
        }

        private void HurtOtherCreature(Skirmish Fight, PlayerCharacter Handler, Weapon HandledWeapon)
        {
            if (TouchDiceCount == 0 || DicReceiverByWeapon[HandledWeapon] == Handler)
            {
                return;
            }

            int Damage = 0;
            for (int D = 0; D < TouchDiceCount; D++)
            {
                Damage += RandomHelper.Next(TouchDiceFaces) + 1;
            }

            Fight.ReportOutcome(new CombatLogLine().AddText("The ").AddAction(HandledWeapon.Name).AddText(" burns ").AddCombatant(Handler).AddText(" for ").AddNumber(Damage)
                .AddText(" " + DamageType.ToLowerInvariant() + " damage."));
            LifeSimCombatOperations.ApplyDamage(Handler, DamageType, Damage, false);
        }
    }
}
