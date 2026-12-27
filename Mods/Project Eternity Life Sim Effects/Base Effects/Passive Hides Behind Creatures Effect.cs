using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can Hide behind the creatures that stand between it and its foes, whose cover isn't enough for others.
    public sealed class PassiveHidesBehindCreaturesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Hides Behind Creatures";

        private bool _BehindAllies = false;
        private bool _BehindLargerCreatures = true;

        public PassiveHidesBehindCreaturesEffect()
            : base(Name, false)
        {
        }

        public PassiveHidesBehindCreaturesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BehindAllies = BR.ReadBoolean();
            _BehindLargerCreatures = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BehindAllies);
            BW.Write(_BehindLargerCreatures);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.HidesBehindAllies = Combat.HidesBehindAllies || _BehindAllies;
            Combat.HidesBehindLargerCreatures = Combat.HidesBehindLargerCreatures || _BehindLargerCreatures;
            return "Hides behind creatures";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveHidesBehindCreaturesEffect NewEffect = new PassiveHidesBehindCreaturesEffect(Params);
            NewEffect._BehindAllies = _BehindAllies;
            NewEffect._BehindLargerCreatures = _BehindLargerCreatures;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveHidesBehindCreaturesEffect CopyEffect = (PassiveHidesBehindCreaturesEffect)Copy;
            _BehindAllies = CopyEffect._BehindAllies;
            _BehindLargerCreatures = CopyEffect._BehindLargerCreatures;
        }

        #region Properties

        [Category("Hide")]
        [Description("True for one that Hides behind its allies, whatever their size.")]
        [DefaultValue(false)]
        public bool BehindAllies
        {
            get
            {
                return _BehindAllies;
            }

            set
            {
                _BehindAllies = value;
            }
        }

        [Category("Hide")]
        [Description("True for one that Hides and Sneaks behind any creature at least one size larger than it.")]
        [DefaultValue(true)]
        public bool BehindLargerCreatures
        {
            get
            {
                return _BehindLargerCreatures;
            }

            set
            {
                _BehindLargerCreatures = value;
            }
        }

        #endregion
    }
}
