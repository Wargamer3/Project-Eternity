using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell reaches uses an action of its own at once, for its reaction, at a creature it chooses, as a double of it that strikes again. Added at the
    // Spell Cast moment.
    public sealed class SpellTargetUsesActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Target Uses Action";

        private string _ActionPath = "";
        private bool _NeedsEarlierStrike = false;

        public SpellTargetUsesActionEffect()
            : base(Name, false)
        {
        }

        public SpellTargetUsesActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
            _NeedsEarlierStrike = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
            BW.Write(_NeedsEarlierStrike);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellTargetActionFollowUp(_ActionPath, _NeedsEarlierStrike));
            return "The target acts";
        }
        }

        protected override BaseEffect DoCopy()
        {
            SpellTargetUsesActionEffect NewEffect = new SpellTargetUsesActionEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            NewEffect._NeedsEarlierStrike = _NeedsEarlierStrike;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTargetUsesActionEffect CopyEffect = (SpellTargetUsesActionEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
            _NeedsEarlierStrike = CopyEffect._NeedsEarlierStrike;
        }

        #region Properties

        [Category("Action")]
        [Description("Path under Content/Life Sim/Spells of the action, whose user is the creature.")]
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
        [Description("True when only a creature that made a Strike on its last turn can use it.")]
        [DefaultValue(false)]
        public bool NeedsEarlierStrike
        {
            get
            {
                return _NeedsEarlierStrike;
            }

            set
            {
                _NeedsEarlierStrike = value;
            }
        }

        #endregion
    }
}
