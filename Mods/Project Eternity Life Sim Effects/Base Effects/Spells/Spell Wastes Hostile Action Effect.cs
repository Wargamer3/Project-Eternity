using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On the degree of its save, the hostile action the creature is taking is wasted: it does nothing, and what it cost is spent. Runs at the Targeted By Hostile Action moment.
    public sealed class SpellWastesHostileActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Wastes Hostile Action";

        private string _When = "Failure";

        public SpellWastesHostileActionEffect()
            : base(Name, false)
        {
        }

        public SpellWastesHostileActionEffect(LifeSimCharacterParams Params)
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
            return "Hostile action wasted";
        }

        protected override BaseEffect DoCopy()
        {
            SpellWastesHostileActionEffect NewEffect = new SpellWastesHostileActionEffect(Params);
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellWastesHostileActionEffect CopyEffect = (SpellWastesHostileActionEffect)Copy;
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
