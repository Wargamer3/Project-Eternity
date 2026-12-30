using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The most serious affliction of some types the creature has goes down several stages, but not under the first. An affliction can be lowered so only once. Added at the
    // Spell Cast moment.
    public sealed class SpellLowersAfflictionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lowers Affliction";

        private string _AfflictionTypes = "Poison";
        private int _Stages = 2;

        public SpellLowersAfflictionEffect()
            : base(Name, false)
        {
        }

        public SpellLowersAfflictionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AfflictionTypes = BR.ReadString();
            _Stages = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AfflictionTypes);
            BW.Write(_Stages);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListAfflictionChange.Add(new SpellAfflictionChange("Always", _AfflictionTypes, SpellAfflictionChange.Changes.LowersStage, 0, false, _Stages));
            return "Lowers the stage by " + _Stages;
        }

        protected override BaseEffect DoCopy()
        {
            SpellLowersAfflictionEffect NewEffect = new SpellLowersAfflictionEffect(Params);
            NewEffect._AfflictionTypes = _AfflictionTypes;
            NewEffect._Stages = _Stages;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLowersAfflictionEffect CopyEffect = (SpellLowersAfflictionEffect)Copy;
            _AfflictionTypes = CopyEffect._AfflictionTypes;
            _Stages = CopyEffect._Stages;
        }

        #region Properties

        [Category("Affliction")]
        [Description("The types of affliction, separated by |: Curse, Disease or Poison.")]
        [DefaultValue("Poison")]
        public string AfflictionTypes
        {
            get
            {
                return _AfflictionTypes;
            }

            set
            {
                _AfflictionTypes = value;
            }
        }

        [Category("Affliction")]
        [Description("How many stages it goes down.")]
        [DefaultValue(2)]
        public int Stages
        {
            get
            {
                return _Stages;
            }

            set
            {
                _Stages = value;
            }
        }

        #endregion
    }
}
