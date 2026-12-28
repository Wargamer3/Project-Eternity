using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons of a fight left in the body of their target. Each one falls at its feet once it is pulled out, its bearer falls or the fight ends.
    public sealed class EncounterLodgedWeapons
    {
        private readonly Skirmish Fight;
        private readonly List<LodgedWeapon> ListLodgedWeapon;

        public EncounterLodgedWeapons(Skirmish Fight)
        {
            this.Fight = Fight;
            ListLodgedWeapon = new List<LodgedWeapon>();
        }

        // The weapon leaves the hand of its holder and stays in the bearer.
        public void Lodge(PlayerCharacter Holder, Weapon HeldWeapon, PlayerCharacter Bearer, ActiveCondition Condition)
        {
            Holder.Combat.RemoveHeldWeapon(HeldWeapon);
            Holder.Animation.PrepareWeaponClips();
            ListLodgedWeapon.Add(new LodgedWeapon(HeldWeapon, Holder, Bearer, Condition));
        }

        // Those the character left in a creature, which still belong to it.
        public List<Weapon> GetWeaponsOf(PlayerCharacter Holder)
        {
            List<Weapon> ListWeapon = new List<Weapon>();
            foreach (LodgedWeapon ActiveWeapon in ListLodgedWeapon)
            {
                if (ActiveWeapon.LastHolder == Holder)
                {
                    ListWeapon.Add(ActiveWeapon.Weapon);
                }
            }

            return ListWeapon;
        }

        // The condition of the weapon the creature bears that Interact actions pull out. Null for a creature that bears none.
        public ActiveCondition GetConditionOn(PlayerCharacter Bearer)
        {
            foreach (LodgedWeapon ActiveWeapon in ListLodgedWeapon)
            {
                if (ActiveWeapon.Bearer == Bearer && ActiveWeapon.IsLodged())
                {
                    return ActiveWeapon.Condition;
                }
            }

            return null;
        }

        public void Update()
        {
            for (int W = ListLodgedWeapon.Count - 1; W >= 0; W--)
            {
                if (!ListLodgedWeapon[W].IsLodged() || !Fight.Bodies.Contains(ListLodgedWeapon[W].Bearer))
                {
                    Drop(ListLodgedWeapon[W]);
                    ListLodgedWeapon.RemoveAt(W);
                }
            }
        }

        // Their bearers go on in this fight, with the weapons in them.
        public void TakeOver(EncounterLodgedWeapons MetWeapons)
        {
            ListLodgedWeapon.AddRange(MetWeapons.ListLodgedWeapon);
            MetWeapons.ListLodgedWeapon.Clear();
        }

        // The fight is over: every weapon comes out.
        public void DropAll()
        {
            foreach (LodgedWeapon ActiveWeapon in ListLodgedWeapon)
            {
                ActiveWeapon.Bearer.Combat.EndCondition(ActiveWeapon.Condition);
                Drop(ActiveWeapon);
            }

            ListLodgedWeapon.Clear();
        }

        private static void Drop(LodgedWeapon DroppedWeapon)
        {
            CombatFrame.FrameOf(DroppedWeapon.Bearer).AddDroppedWeapon(DroppedWeapon.Weapon, DroppedWeapon.Bearer.Position, DroppedWeapon.LastHolder);
        }
    }
}
