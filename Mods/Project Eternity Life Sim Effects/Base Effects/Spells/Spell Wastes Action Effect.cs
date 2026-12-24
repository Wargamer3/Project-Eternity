using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On the degree of its save, the action the creature is taking is wasted: it does nothing, and what it cost is spent. Runs at the Uses An Action and Targeted By Hostile
    // Action moments.
    public sealed class SpellWastesActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Wastes Action";

        private string _When = "Failure";

        public SpellWastesActionEffect()
            : base(Name, false)
        {
        }

        public SpellWastesActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.WastesActionWhen = _When;
            Params.SpellCastContext.Outcome.WastedAction = Params.BattleContext.TriggeringAction;
            return "Action wasted";
        }

        protected override BaseEffect DoCopy()
        {
            SpellWastesActionEffect NewEffect = new SpellWastesActionEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWastesActionEffect CopyEffect = (SpellWastesActionEffect)Copy;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Result")]
        [Description("The degrees at which the action is wasted, separated by |, as Failure for a failure or worse, FailureOnly, Hit or Always.")]
        [DefaultValue("Failure")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        #endregion
    }
}
