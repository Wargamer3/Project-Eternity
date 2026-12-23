using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A lasting spell as the save of its user keeps it. Once loaded, it starts again on each creature it was on as soon as that creature is in the world, for the time it
    // has left.
    public sealed class SavedSpell
    {
        private const int UnarmedIndex = -1;

        private readonly Spell CastSpell;
        private readonly int CastRank;
        private readonly int ActionsSpent;
        private readonly string Choice;
        private readonly string LastChoice;
        private readonly bool Amped;
        // The item the spell was cast from. Empty for a spell its user cast on its own.
        private readonly string SourceItemPath;
        // The spell was cast at a creature, not only on its user or around it.
        private readonly bool HasCastTarget;
        private readonly int CastDieResult;
        private readonly int StoredDamage;
        // The weapon the spell is on, among those of the creature it affects, and its name, in case the creature changed weapons since.
        private readonly bool IsOnWeapon;
        private readonly int WeaponIndex;
        private readonly string WeaponName;
        private readonly List<SavedCreatureMark> ListMark;
        // The creatures the spell hasn't started on again yet.
        private readonly List<SavedSpellCreature> ListCreature;
        private readonly WorldRoundCounter RoundCounter;
        private int RoundsLeft;

        public SavedSpell(ActiveSpell LastingSpell, DungeonParty Party)
        {
            ListMark = new List<SavedCreatureMark>();
            ListCreature = new List<SavedSpellCreature>();
            RoundCounter = new WorldRoundCounter(LastingSpell.SpellUser.SimHour);
            CastSpell = LastingSpell.CastSpell;
            CastRank = LastingSpell.CastRank;
            ActionsSpent = LastingSpell.ActionsSpent;
            Choice = LastingSpell.Choice;
            LastChoice = LastingSpell.LastChoice;
            Amped = LastingSpell.Amped;
            SourceItemPath = LastingSpell.SourceCastableSpell.GetSourceItemPath();
            HasCastTarget = LastingSpell.CastTarget != null;
            CastDieResult = LastingSpell.CastDieResult;
            StoredDamage = LastingSpell.StoredDamage;
            RoundsLeft = LastingSpell.RoundsLeft;
            IsOnWeapon = LastingSpell.EnchantedWeapon != null;
            WeaponIndex = UnarmedIndex;
            WeaponName = string.Empty;
            if (IsOnWeapon && LastingSpell.EnchantedWeapon.HeldWeapon != null)
            {
                WeaponIndex = GetWeaponIndex(LastingSpell.EnchantedWeapon);
                WeaponName = LastingSpell.EnchantedWeapon.HeldWeapon.Name;
            }

            foreach (CreatureMark ActiveMark in LastingSpell.GetMarks())
            {
                if (ActiveMark.Clock.EndsWithSpell() && SavedCreature.HasSave(ActiveMark.Creature, LastingSpell.SpellUser, Party))
                {
                    ListMark.Add(new SavedCreatureMark(new SavedCreature(ActiveMark.Creature, LastingSpell.SpellUser, Party), ActiveMark));
                }
            }

            foreach (PlayerCharacter AffectedCreature in LastingSpell.ListAffected)
            {
                if (SavedCreature.HasSave(AffectedCreature, LastingSpell.SpellUser, Party))
                {
                    int TemporaryHitPoints = 0;
                    if (LastingSpell.HoldsTemporaryHitPointsOf(AffectedCreature))
                    {
                        TemporaryHitPoints = AffectedCreature.Combat.TempHP;
                    }

                    ListCreature.Add(new SavedSpellCreature(new SavedCreature(AffectedCreature, LastingSpell.SpellUser, Party), TemporaryHitPoints));
                }
            }
        }

        public SavedSpell(BinaryReader BR, double WorldHour)
        {
            ListMark = new List<SavedCreatureMark>();
            ListCreature = new List<SavedSpellCreature>();
            RoundCounter = new WorldRoundCounter(WorldHour);
            CastSpell = new Spell(BR.ReadString());
            CastRank = BR.ReadInt32();
            ActionsSpent = BR.ReadInt32();
            Choice = BR.ReadString();
            LastChoice = BR.ReadString();
            Amped = BR.ReadBoolean();
            SourceItemPath = BR.ReadString();
            HasCastTarget = BR.ReadBoolean();
            CastDieResult = BR.ReadInt32();
            StoredDamage = BR.ReadInt32();
            RoundsLeft = BR.ReadInt32();
            IsOnWeapon = BR.ReadBoolean();
            WeaponIndex = BR.ReadInt32();
            WeaponName = BR.ReadString();
            int MarkCount = BR.ReadInt32();
            for (int M = 0; M < MarkCount; M++)
            {
                ListMark.Add(new SavedCreatureMark(BR));
            }

            int CreatureCount = BR.ReadInt32();
            for (int C = 0; C < CreatureCount; C++)
            {
                ListCreature.Add(new SavedSpellCreature(BR));
            }
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(CastSpell.RelativePath);
            BW.Write(CastRank);
            BW.Write(ActionsSpent);
            BW.Write(Choice);
            BW.Write(LastChoice);
            BW.Write(Amped);
            BW.Write(SourceItemPath);
            BW.Write(HasCastTarget);
            BW.Write(CastDieResult);
            BW.Write(StoredDamage);
            BW.Write(RoundsLeft);
            BW.Write(IsOnWeapon);
            BW.Write(WeaponIndex);
            BW.Write(WeaponName);
            BW.Write(ListMark.Count);
            foreach (SavedCreatureMark KeptMark in ListMark)
            {
                KeptMark.Write(BW);
            }

            BW.Write(ListCreature.Count);
            foreach (SavedSpellCreature WaitingCreature in ListCreature)
            {
                WaitingCreature.Write(BW);
            }
        }

        public bool EndsAtDailyPreparations()
        {
            return CastSpell.Duration == Spell.Durations.UntilDailyPreparations;
        }

        // Nothing is left to start: its time is over, or it is on each of its creatures again.
        public bool IsOver()
        {
            return RoundsLeft <= 0 || ListCreature.Count == 0;
        }

        // The time of the world passes for the creatures the spell waits for, except while its user fights, as for a spell on an ally left behind.
        public void CountWorldTime(PlayerCharacter SpellUser)
        {
            if (SpellUser.Combat.CombatEncounter != null)
            {
                RoundCounter.SkipTo(SpellUser.SimHour);
                return;
            }

            RoundsLeft -= RoundCounter.CountRounds(SpellUser.SimHour, RoundsLeft);
        }

        // Starts the spell again on the creatures that are in the world and don't fight. The others keep waiting.
        public void StartOnPresentCreatures(PlayerCharacter SpellUser, DungeonParty Party)
        {
            List<PlayerCharacter> ListPresentCreature = new List<PlayerCharacter>();
            List<int> ListTemporaryHitPoints = new List<int>();
            foreach (SavedSpellCreature WaitingCreature in new List<SavedSpellCreature>(ListCreature))
            {
                PlayerCharacter PresentCreature = WaitingCreature.Creature.GetCreature(SpellUser, Party);
                if (PresentCreature != null && PresentCreature.Combat.CombatEncounter == null)
                {
                    ListPresentCreature.Add(PresentCreature);
                    ListTemporaryHitPoints.Add(Math.Max(PresentCreature.Combat.TempHP, WaitingCreature.TemporaryHitPoints));
                    ListCreature.Remove(WaitingCreature);
                }
            }

            if (ListPresentCreature.Count == 0 || (IsOnWeapon && !HasWeapon(ListPresentCreature[0])))
            {
                return;
            }

            ActiveSpell LastingSpell = new ActiveSpell(CreateCastableSpell(SpellUser, ListPresentCreature[0]), CastRank, RoundsLeft);
            LastingSpell.LastChoice = LastChoice;
            LastingSpell.CastDieResult = CastDieResult;
            LastingSpell.StoredDamage = StoredDamage;
            LastingSpell.ActionsSpent = ActionsSpent;
            if (HasCastTarget)
            {
                LastingSpell.CastTarget = ListPresentCreature[0];
            }

            foreach (SavedCreatureMark KeptMark in ListMark)
            {
                KeptMark.AddTo(LastingSpell, Party);
            }

            LastingSpell.SourceCastableSpell.StartAgain(LastingSpell, ListPresentCreature);
            for (int C = 0; C < ListPresentCreature.Count; C++)
            {
                if (LastingSpell.TemporaryHitPoints > 0)
                {
                    ListPresentCreature[C].Combat.SetTemporaryHitPoints(ListTemporaryHitPoints[C], false);
                }
            }
        }

        private CastableSpell CreateCastableSpell(PlayerCharacter SpellUser, PlayerCharacter WeaponHolder)
        {
            Item SourceItem = null;
            if (SourceItemPath.Length > 0)
            {
                SourceItem = new Item(SourceItemPath, null);
            }

            CastableSpell StartedSpell = new CastableSpell(SpellUser, CastSpell, Choice, SourceItem, CastRank, false);
            if (Amped)
            {
                StartedSpell = StartedSpell.CreateAmped();
            }

            if (!IsOnWeapon)
            {
                return StartedSpell;
            }

            Weapon HeldWeapon = null;
            if (WeaponIndex != UnarmedIndex)
            {
                HeldWeapon = WeaponHolder.Combat.ListWeapon[WeaponIndex];
            }

            return StartedSpell.CreateOnWeapon(new EnchantedWeapon(WeaponHolder, HeldWeapon));
        }

        private bool HasWeapon(PlayerCharacter WeaponHolder)
        {
            if (WeaponIndex == UnarmedIndex)
            {
                return true;
            }

            List<Weapon> ListWeapon = WeaponHolder.Combat.ListWeapon;
            return ListWeapon != null && WeaponIndex < ListWeapon.Count && ListWeapon[WeaponIndex].Name == WeaponName;
        }

        // Where the save of its holder writes the weapon.
        private static int GetWeaponIndex(EnchantedWeapon SpellWeapon)
        {
            List<Weapon> ListWeapon = CharacterSave.GetSavedWeapons(SpellWeapon.Holder.Combat);
            for (int W = 0; W < ListWeapon.Count; W++)
            {
                if (SpellWeapon.HeldWeapon.IsSameObjectAs(ListWeapon[W]))
                {
                    return W;
                }
            }

            return ListWeapon.Count;
        }
    }
}
