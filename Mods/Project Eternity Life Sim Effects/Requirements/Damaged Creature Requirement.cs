using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the damaged creature is at the moments about damage dealt, such as a fiend reduced to 0 Hit Points.
    public sealed class DamagedCreatureRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";
        private bool _ReducedToZero = false;

        public DamagedCreatureRequirement()
            : this(null)
        {
        }

        public DamagedCreatureRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Damaged Creature", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _ReducedToZero = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_ReducedToZero);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter DamagedCreature = Params.BattleContext.ThreatenedCreature;
            if (_ReducedToZero && DamagedCreature.CurrentHP > 0)
            {
                return false;
            }

            string[] ArrayTraitPath = _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            foreach (string TraitPath in ArrayTraitPath)
            {
                if (DamagedCreature.HasCreatureTrait(TraitPath))
                {
                    return true;
                }
            }

            return ArrayTraitPath.Length == 0;
        }

        public override BaseSkillRequirement Copy()
        {
            DamagedCreatureRequirement NewRequirement = new DamagedCreatureRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            NewRequirement._ReducedToZero = _ReducedToZero;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            DamagedCreatureRequirement CopyRequirement = (DamagedCreatureRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
            _ReducedToZero = CopyRequirement._ReducedToZero;
        }

        #region Properties

        [Category("Creature")]
        [Description("Traits of which the creature has one, as paths under Life Sim/Traits, separated by |. Empty for any creature.")]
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

        [Category("Creature")]
        [Description("The damage reduced the creature to 0 Hit Points.")]
        [DefaultValue(false)]
        public bool ReducedToZero
        {
            get
            {
                return _ReducedToZero;
            }
            set
            {
                _ReducedToZero = value;
            }
        }

        #endregion
    }
}
