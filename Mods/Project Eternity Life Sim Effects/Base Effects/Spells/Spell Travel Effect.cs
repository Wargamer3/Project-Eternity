using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Outside an encounter, the spell takes its user and its companions to a town within the distance. A later one replaces it, such as a heightened rank. Added at the Spell Cast moment.
    public sealed class SpellTravelEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Travel";

        private int _MaxDistanceFeet = 528000;

        public SpellTravelEffect()
            : base(Name, false)
        {
        }

        public SpellTravelEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaxDistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaxDistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Travel.MaxDistanceFeet = _MaxDistanceFeet;
            return "Travel";
        }

        protected override BaseEffect DoCopy()
        {
            SpellTravelEffect NewEffect = new SpellTravelEffect(Params);
            NewEffect._MaxDistanceFeet = _MaxDistanceFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellTravelEffect CopyEffect = (SpellTravelEffect)Copy;
            _MaxDistanceFeet = CopyEffect._MaxDistanceFeet;
        }

        #region Properties

        [Category("Travel")]
        [Description("Farthest town the spell user can travel to, in feet, such as 528000 for 100 miles.")]
        [DefaultValue(528000)]
        public int MaxDistanceFeet
        {
            get
            {
                return _MaxDistanceFeet;
            }
            set
            {
                _MaxDistanceFeet = value;
            }
        }

        #endregion
    }
}
