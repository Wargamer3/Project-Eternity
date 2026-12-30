using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The blows of the images of a spell, one after the other. The foes are looked for as each one comes, once the images have moved.
    public sealed class EncounterImageBlows : EncounterSequence
    {
        private const float ReachFeet = 5f;

        private readonly Skirmish Fight;
        private readonly ActiveSpell CallingSpell;
        private readonly int DiceCount;
        private readonly int DieFaces;
        private readonly string DamageType;
        private readonly List<PlayerCharacter> ListImage;
        private int NextImageIndex;
        private EncounterSequence Blow;

        public EncounterImageBlows(Skirmish Fight, ActiveSpell CallingSpell, int DiceCount, int DieFaces, string DamageType)
        {
            this.Fight = Fight;
            this.CallingSpell = CallingSpell;
            this.DiceCount = DiceCount;
            this.DieFaces = DieFaces;
            this.DamageType = DamageType;
            ListImage = new List<PlayerCharacter>();
        }

        public override void PlayStages()
        {
            if (NextImageIndex == 0)
            {
                ListImage.Clear();
                ListImage.AddRange(CallingSpell.ListSummoned);
            }

            while (true)
            {
                if (Blow != null && !Blow.IsComplete)
                {
                    return;
                }

                Blow = null;
                if (NextImageIndex >= ListImage.Count)
                {
                    IsComplete = true;
                    return;
                }

                PlayerCharacter Image = ListImage[NextImageIndex];
                NextImageIndex++;
                PlayerCharacter Victim = null;
                if (Image.CurrentHP > 0)
                {
                    Victim = GetVictim(Fight, Image);
                }

                if (Victim != null)
                {
                    Blow = Strike(Image, Victim);
                }
            }
        }

        // Null when no foe is beside the image.
        public static PlayerCharacter GetVictim(Skirmish Fight, PlayerCharacter Image)
        {
            PlayerCharacter WeakestFoe = null;
            foreach (PlayerCharacter Foe in Fight.Bodies)
            {
                bool IsBeside = Foe.CurrentHP > 0 && Fight.Relations.IsHostile(Image, Foe) && OverworldEncounter.IsWithinRange(Image, Foe, ReachFeet);
                if (IsBeside && (WeakestFoe == null || Foe.CurrentHP < WeakestFoe.CurrentHP))
                {
                    WeakestFoe = Foe;
                }
            }

            return WeakestFoe;
        }

        private EncounterSequence Strike(PlayerCharacter Image, PlayerCharacter Victim)
        {
            DamagePacket BlowDamage = new DamagePacket();
            BlowDamage.Count = DiceCount;
            BlowDamage.Faces = DieFaces;
            BlowDamage.Type = DamageType;
            BlowDamage.When = "Hit";
            List<DamagePacket> ListDamage = new List<DamagePacket>();
            ListDamage.Add(BlowDamage);
            CombatLogLine OpeningLine = new CombatLogLine().AddCombatant(Image).AddText(" hurts ").AddCombatant(Victim).AddText(".");
            return Fight.Spells.CastAutomaticDamage(CallingSpell.SpellUser, Victim, CallingSpell.CastSpell.Name, CallingSpell.CastSpell.ListTraitsRelativePath, OpeningLine, ListDamage, false);
        }
    }
}
