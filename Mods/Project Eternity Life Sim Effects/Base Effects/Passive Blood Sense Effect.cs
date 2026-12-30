using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character senses the creatures that bleed, and those that lost half their Hit Points, by the blood they shed.
    public sealed class PassiveBloodSenseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Blood Sense";

        private int _RangeFeet = 60;
        private bool _IsPrecise = true;

        public PassiveBloodSenseEffect()
            : base(Name, false)
        {
        }

        public PassiveBloodSenseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
            _IsPrecise = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
            BW.Write(_IsPrecise);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListPassiveSense.Add(new ActiveSpellSense(_RangeFeet, _IsPrecise, "", "", "", "", false, "", true));
            return "Senses blood " + _RangeFeet + " feet";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveBloodSenseEffect NewEffect = new PassiveBloodSenseEffect(Params);
            NewEffect._RangeFeet = _RangeFeet;
            NewEffect._IsPrecise = _IsPrecise;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveBloodSenseEffect CopyEffect = (PassiveBloodSenseEffect)Copy;
            _RangeFeet = CopyEffect._RangeFeet;
            _IsPrecise = CopyEffect._IsPrecise;
        }

        #region Properties

        [Category("Sense")]
        [Description("How far the sense reaches, in feet.")]
        [DefaultValue(60)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }

            set
            {
                _RangeFeet = value;
            }
        }

        [Category("Sense")]
        [Description("The sense tells where a creature is as clear sight does.")]
        [DefaultValue(true)]
        public bool IsPrecise
        {
            get
            {
                return _IsPrecise;
            }

            set
            {
                _IsPrecise = value;
            }
        }

        #endregion
    }
}
