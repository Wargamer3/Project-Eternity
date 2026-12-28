using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The damage of one effect to a creature, which the reactions to damage are asked about: who deals it, what deals it, its damage by type rolled with its save
    /// known and before the creature's defenses, and the reactions used against it. Once the creature took it: what each type left after its resistances,
    /// the Hit Points it lost and the persistent damage the effect inflicted.
    /// </summary>
    public sealed class DamageEvent
    {
        public readonly PlayerCharacter Source;
        // The creatures the effect damages, the creature first, as all the creatures in an area.
        public readonly List<PlayerCharacter> ListThreatenedCreature;
        public readonly PlayerCharacter Target;
        public readonly LifeSimDamageContext.DamageKinds Kind;
        public readonly Dictionary<string, int> DicDamageByType;
        // The roll of the effect, which the requirements on a Strike's weapon read: that of the first hit for several Strikes combined. Null for an effect without one.
        public readonly StrikeRoll Roll;
        public readonly string EffectName;
        public readonly DamageReactions Reactions;
        // Empty and 0 while the creature would take the damage.
        public readonly Dictionary<string, int> DicDamageTakenByType;
        public readonly int DamageTaken;
        public readonly List<string> ListInflictedPersistentType;

        // The damage the creatures would take.
        public DamageEvent(PlayerCharacter Source, List<PlayerCharacter> ListThreatenedCreature, LifeSimDamageContext.DamageKinds Kind, Dictionary<string, int> DicDamageByType,
            StrikeRoll Roll, string EffectName, DamageReactions Reactions)
            : this(Source, ListThreatenedCreature, Kind, DicDamageByType, Roll, EffectName, Reactions, new Dictionary<string, int>(), 0, new List<string>())
        {
        }

        // The damage one creature took.
        public DamageEvent(PlayerCharacter Source, PlayerCharacter Target, LifeSimDamageContext.DamageKinds Kind, Dictionary<string, int> DicDamageByType, StrikeRoll Roll,
            string EffectName, DamageReactions Reactions, Dictionary<string, int> DicDamageTakenByType, int DamageTaken, List<string> ListInflictedPersistentType)
            : this(Source, CreateList(Target), Kind, DicDamageByType, Roll, EffectName, Reactions, DicDamageTakenByType, DamageTaken, ListInflictedPersistentType)
        {
        }

        private DamageEvent(PlayerCharacter Source, List<PlayerCharacter> ListThreatenedCreature, LifeSimDamageContext.DamageKinds Kind, Dictionary<string, int> DicDamageByType,
            StrikeRoll Roll, string EffectName, DamageReactions Reactions, Dictionary<string, int> DicDamageTakenByType, int DamageTaken, List<string> ListInflictedPersistentType)
        {
            this.Source = Source;
            this.ListThreatenedCreature = ListThreatenedCreature;
            Target = ListThreatenedCreature[0];
            this.Kind = Kind;
            this.DicDamageByType = DicDamageByType;
            this.Roll = Roll;
            this.EffectName = EffectName;
            this.Reactions = Reactions;
            this.DicDamageTakenByType = DicDamageTakenByType;
            this.DamageTaken = DamageTaken;
            this.ListInflictedPersistentType = ListInflictedPersistentType;
        }

        private static List<PlayerCharacter> CreateList(PlayerCharacter Target)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Target);
            return ListTarget;
        }

        // The weapon of the Strike that deals the damage. Null for another effect.
        public Weapon GetStrikeWeapon()
        {
            if (Kind != LifeSimDamageContext.DamageKinds.Strike || Roll == null)
            {
                return null;
            }

            return Roll.Weapon;
        }

        // The damage before the creature's defenses, all types together.
        public int GetRolledDamage()
        {
            int TotalDamage = 0;
            foreach (int TypeDamage in DicDamageByType.Values)
            {
                TotalDamage += TypeDamage;
            }

            return TotalDamage;
        }

        // Writes the damage in the context its reactions read (LifeSimDamageContext).
        public void WriteContext(LifeSimDamageContext DamageContext)
        {
            DamageContext.Source = Source;
            DamageContext.Kind = Kind;
            DamageContext.EffectName = EffectName;
            DamageContext.DicDamageByType = DicDamageByType;
            DamageContext.DicDamageTakenByType = DicDamageTakenByType;
            DamageContext.DamageTaken = DamageTaken;
            DamageContext.ListInflictedPersistentType = ListInflictedPersistentType;
            DamageContext.Reactions = Reactions;
        }
    }
}
