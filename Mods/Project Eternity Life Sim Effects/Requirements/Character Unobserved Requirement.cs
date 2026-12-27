using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when no enemy near the character observes it: it is hidden from each of them, or undetected.
    public sealed class CharacterUnobservedRequirement : LifeSimRequirement
    {
        private int _DistanceFeet = 60;

        public CharacterUnobservedRequirement()
            : this(null)
        {
        }

        public CharacterUnobservedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Unobserved", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            Skirmish Fight = Params.BattleContext.Fight;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.CurrentHP <= 0 || !Fight.Relations.IsEnemy(Self, Combatant))
                {
                    continue;
                }

                bool IsNear = _DistanceFeet == 0 || CombatFrame.Distance(Self, Combatant) <= PracticeMath.ToUnits(_DistanceFeet);
                if (IsNear && EncounterAwareness.GetDetectionState(Fight, Combatant, Self) == EncounterAwareness.DetectionStates.Observed)
                {
                    return false;
                }
            }

            return true;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterUnobservedRequirement NewRequirement = new CharacterUnobservedRequirement(Params);
            NewRequirement._DistanceFeet = _DistanceFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterUnobservedRequirement CopyRequirement = (CharacterUnobservedRequirement)Copy;
            _DistanceFeet = CopyRequirement._DistanceFeet;
        }

        #region Properties

        [Category("Character")]
        [Description("How near the enemies are, in feet. 0 for all those of the fight.")]
        [DefaultValue(60)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
