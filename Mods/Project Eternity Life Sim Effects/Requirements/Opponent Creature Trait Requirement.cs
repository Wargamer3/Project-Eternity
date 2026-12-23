using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent has one of the creature traits, or none of them when they are excluded, such as a spell that affects only living creatures.
    public sealed class OpponentCreatureTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";
        private bool _Excluded = false;

        public OpponentCreatureTraitRequirement()
            : this(null)
        {
        }

        public OpponentCreatureTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Creature Trait", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            bool HasListedTrait = false;
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                bool CountsForSpell = Params.SpellCastContext.LastingSpell != null
                    && Opponent.ActiveSpells.CountsAsHavingTrait(TraitPath, Params.SpellCastContext.LastingSpell.CastSpell.RelativePath);
                if (Opponent.HasCreatureTrait(TraitPath) || CountsForSpell)
                {
                    HasListedTrait = true;
                }
            }

            return HasListedTrait != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentCreatureTraitRequirement NewRequirement = new OpponentCreatureTraitRequirement(Params);

            NewRequirement._TraitPaths = _TraitPaths;
            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentCreatureTraitRequirement CopyRequirement = (OpponentCreatureTraitRequirement)Copy;

            _TraitPaths = CopyRequirement._TraitPaths;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("Paths of the creature traits, separated by |, such as Pathfinder 2e/Traits/Undead [857d82cc5c].")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        [Category("Opponent")]
        [Description("True when the opponent must have none of the traits, such as Undead and Construct for a living creature.")]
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
