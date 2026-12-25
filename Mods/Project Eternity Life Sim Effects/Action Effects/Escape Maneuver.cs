namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Escape, as an action of the creature that is held: an attack, with its multiple attack penalty.
    public sealed class EscapeManeuver : EncounterManeuver
    {
        private readonly EncounterEscapeEffect.CheckTypes Check;
        private readonly string CooldownKey;
        private readonly Weapon UnarmedAttack;

        public EscapeManeuver(EncounterEscapeEffect.CheckTypes Check, string CooldownKey, Weapon UnarmedAttack)
            : base(true, true, false, true, ManeuverMotion.Escape)
        {
            this.Check = Check;
            this.CooldownKey = CooldownKey;
            this.UnarmedAttack = UnarmedAttack;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return EscapeRules.IsHeld(Character) && !Character.Combat.HasEncounterCooldown(CooldownKey);
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            if (Target == Character)
            {
                return Character.Combat.GetEscapableCondition() != null;
            }

            return Character.Combat.IsHeldBy(Target);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            // The condition can end while the creature makes its motion.
            if (!CanTarget(Fight, Character, Target))
            {
                return;
            }

            int Penalty = PracticeMath.MapPenalty(Character.Combat.StrikesThisTurn);
            StrikeDegree Degree = EscapeRules.Escape(Fight, Character, Target, CreateCheck(Character), Natural, Penalty, CooldownKey);
            Character.Combat.StrikesThisTurn++;
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                Character.Combat.GrantStride(5);
            }
        }

        public int GetAIEscapePercent(PlayerCharacter Character, PlayerCharacter Obstacle)
        {
            return EscapeRules.GetAIEscapePercent(Character, Obstacle, CreateCheck(Character), PracticeMath.MapPenalty(Character.Combat.StrikesThisTurn));
        }

        private EscapeCheck CreateCheck(PlayerCharacter Character)
        {
            if (Check == EncounterEscapeEffect.CheckTypes.Unarmed)
            {
                return EscapeCheck.CreateUnarmed(Character, UnarmedAttack);
            }

            return EscapeCheck.CreateSkill(Character, Check.ToString());
        }
    }
}
