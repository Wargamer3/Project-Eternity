using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature the moment acts on can't move into the zones of the spell anymore, on a result of its save, as hazards it believes in. It can leave one it is in.
    public sealed class SpellZoneBarsCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Zone Bars Creature";

        private string _When = "CriticalFailure";

        public SpellZoneBarsCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellZoneBarsCreatureEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.BarsZonesWhen = _When;
            return "Zones barred";
        }

        protected override BaseEffect DoCopy()
        {
            SpellZoneBarsCreatureEffect NewEffect = new SpellZoneBarsCreatureEffect(Params);

            NewEffect._When = _When;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellZoneBarsCreatureEffect CopyEffect = (SpellZoneBarsCreatureEffect)Copy;

            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Zone")]
        [Description("The result that bars the creature, as CriticalFailure or Failure.")]
        [DefaultValue("CriticalFailure")]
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
