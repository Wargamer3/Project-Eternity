using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when a trait or a feat of the character lets it Strike as a reaction to what an opponent does, as Reactive Strike.
    public sealed class CharacterHasReactionStrikeRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public CharacterHasReactionStrikeRequirement()
            : this(null)
        {
        }

        public CharacterHasReactionStrikeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Has Reaction Strike", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return HasReactionStrike(Params.BattleContext.Self) != _Excluded;
        }

        private static bool HasReactionStrike(PlayerCharacter Reactor)
        {
            foreach (BaseAutomaticSkill OwnSkill in Reactor.GetTraitSkills())
            {
                foreach (BaseSkillActivation OwnActivation in OwnSkill.CurrentSkillLevel.ListActivation)
                {
                    foreach (BaseEffect GivenEffect in OwnActivation.ListEffect)
                    {
                        if (GivenEffect.EffectTypeName == MovementReactionStrikeEffect.Name)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHasReactionStrikeRequirement NewRequirement = new CharacterHasReactionStrikeRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHasReactionStrikeRequirement CopyRequirement = (CharacterHasReactionStrikeRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Character")]
        [Description("Valid when it has no such reaction instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
