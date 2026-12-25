using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the spell took effect or was Sustained, its user can go on with another action, without spending anything, on a creature it chooses among those the action can
    // target, or on the first one without being asked. The action has the rank of the spell.
    public sealed class SpellActionOnChosenCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Action On Chosen Creature";

        private string _ActionPath = "";
        private bool _HarmsTarget = false;
        private bool _AsksUser = true;
        private bool _WithinSpellRange = false;

        public SpellActionOnChosenCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellActionOnChosenCreatureEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
            _HarmsTarget = BR.ReadBoolean();
            _AsksUser = BR.ReadBoolean();
            _WithinSpellRange = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
            BW.Write(_HarmsTarget);
            BW.Write(_AsksUser);
            BW.Write(_WithinSpellRange);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellChosenActionFollowUp(_ActionPath, _HarmsTarget, _AsksUser, _WithinSpellRange));
            return "Goes on with an action on a creature";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActionOnChosenCreatureEffect NewEffect = new SpellActionOnChosenCreatureEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            NewEffect._HarmsTarget = _HarmsTarget;
            NewEffect._AsksUser = _AsksUser;
            NewEffect._WithinSpellRange = _WithinSpellRange;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActionOnChosenCreatureEffect CopyEffect = (SpellActionOnChosenCreatureEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
            _HarmsTarget = CopyEffect._HarmsTarget;
            _AsksUser = CopyEffect._AsksUser;
            _WithinSpellRange = CopyEffect._WithinSpellRange;
        }

        #region Properties

        [Category("Action")]
        [Description("The action used, as Pathfinder 2e/Class Actions/Grasping Spirits Spell (Pull).")]
        [DefaultValue("")]
        public string ActionPath
        {
            get
            {
                return _ActionPath;
            }

            set
            {
                _ActionPath = value;
            }
        }

        [Category("Action")]
        [Description("The action harms its target: the AI uses it on a foe, and on a friend otherwise.")]
        [DefaultValue(false)]
        public bool HarmsTarget
        {
            get
            {
                return _HarmsTarget;
            }

            set
            {
                _HarmsTarget = value;
            }
        }

        [Category("Action")]
        [Description("Its user chooses the creature. When false, the action is used on the first creature it can target, as the only companion of its user.")]
        [DefaultValue(true)]
        public bool AsksUser
        {
            get
            {
                return _AsksUser;
            }

            set
            {
                _AsksUser = value;
            }
        }

        [Category("Action")]
        [Description("The creature must also be within the range of the spell.")]
        [DefaultValue(false)]
        public bool WithinSpellRange
        {
            get
            {
                return _WithinSpellRange;
            }

            set
            {
                _WithinSpellRange = value;
            }
        }

        #endregion
    }
}
