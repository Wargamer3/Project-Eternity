using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion that lives by the life of the spell user goes on with a small action of its own on the creature the spell reached, as when both strike the same foe. Runs
    // at the Spell Cast moment.
    public sealed class SpellCompanionActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Companion Action";

        private string _ActionPath = "";
        private bool _SharesAttackPenalty = false;

        public SpellCompanionActionEffect()
            : base(Name, false)
        {
        }

        public SpellCompanionActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
            _SharesAttackPenalty = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
            BW.Write(_SharesAttackPenalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellCompanionActionFollowUp(_ActionPath, _SharesAttackPenalty));
            return "The companion acts too";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCompanionActionEffect NewEffect = new SpellCompanionActionEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            NewEffect._SharesAttackPenalty = _SharesAttackPenalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCompanionActionEffect CopyEffect = (SpellCompanionActionEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
            _SharesAttackPenalty = CopyEffect._SharesAttackPenalty;
        }

        #region Properties

        [Category("Action")]
        [Description("Path of the action of the companion under Life Sim/Spells, without the extension.")]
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
        [Description("The attack its user just made with the spell doesn't count for the multiple attack penalty of the companion's: both strike as one.")]
        [DefaultValue(false)]
        public bool SharesAttackPenalty
        {
            get
            {
                return _SharesAttackPenalty;
            }

            set
            {
                _SharesAttackPenalty = value;
            }
        }

        #endregion
    }
}
