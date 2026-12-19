using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each Stride of the character ignores some difficult terrain until it leaves its stance, as in Dragon Stance.
    public sealed class PassiveStanceStrideTerrainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Stance Stride Terrain";

        private int _IgnoredTerrainFeet;

        public PassiveStanceStrideTerrainEffect()
            : base(Name, false)
        {
        }

        public PassiveStanceStrideTerrainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IgnoredTerrainFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_IgnoredTerrainFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter TraitOwner = Params.BattleContext.Self;
            TraitOwner.Combat.StanceIgnoredTerrainFeet = Math.Max(TraitOwner.Combat.StanceIgnoredTerrainFeet, _IgnoredTerrainFeet);

            return "Strides ignore " + _IgnoredTerrainFeet + " feet of difficult terrain";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveStanceStrideTerrainEffect NewEffect = new PassiveStanceStrideTerrainEffect(Params);

            NewEffect._IgnoredTerrainFeet = _IgnoredTerrainFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveStanceStrideTerrainEffect CopyEffect = (PassiveStanceStrideTerrainEffect)Copy;

            _IgnoredTerrainFeet = CopyEffect._IgnoredTerrainFeet;
        }

        #region Properties

        [Category("Stride")]
        [Description("Distance in feet from which to remove one tier of difficult terrain for each Stride while in the stance.")]
        [DefaultValue(0)]
        public int IgnoredTerrainFeet
        {
            get
            {
                return _IgnoredTerrainFeet;
            }

            set
            {
                _IgnoredTerrainFeet = value;
            }
        }

        #endregion
    }
}
