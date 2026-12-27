using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell can use an action several times for free on its foes right after, as a mind that recalls all it knows at once. The offer closes once it does
    // anything else. Runs at the Spell Cast moment.
    public sealed class SpellRepeatsFreeActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Repeats Free Action";

        private string _CapabilityPath = "Encounter Actions/Recall Knowledge";
        private int _Uses = 6;

        public SpellRepeatsFreeActionEffect()
            : base(Name, false)
        {
        }

        public SpellRepeatsFreeActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CapabilityPath = BR.ReadString();
            _Uses = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CapabilityPath);
            BW.Write(_Uses);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellRepeatedFreeActionFollowUp(_CapabilityPath, _Uses));
            return "Offers " + _CapabilityPath + " " + _Uses + " times";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRepeatsFreeActionEffect NewEffect = new SpellRepeatsFreeActionEffect(Params);
            NewEffect._CapabilityPath = _CapabilityPath;
            NewEffect._Uses = _Uses;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRepeatsFreeActionEffect CopyEffect = (SpellRepeatsFreeActionEffect)Copy;
            _CapabilityPath = CopyEffect._CapabilityPath;
            _Uses = CopyEffect._Uses;
        }

        #region Properties

        [Category("Spell")]
        [Description("The path of the capability it can use.")]
        [DefaultValue("Encounter Actions/Recall Knowledge")]
        public string CapabilityPath
        {
            get
            {
                return _CapabilityPath;
            }

            set
            {
                _CapabilityPath = value;
            }
        }

        [Category("Spell")]
        [Description("How many times it can use it, whatever the foe.")]
        [DefaultValue(6)]
        public int Uses
        {
            get
            {
                return _Uses;
            }

            set
            {
                _Uses = value;
            }
        }

        #endregion
    }
}
