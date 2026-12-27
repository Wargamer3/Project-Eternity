using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The nearest allies of the character Sneak as it does in the terrain it knows (Life Sim Passive Terrain Stealth).
    public sealed class PassiveSharedTerrainStealthEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Shared Terrain Stealth";

        private int _AllyCount = 1;
        private int _DistanceFeet = 10;

        public PassiveSharedTerrainStealthEffect()
            : base(Name, false)
        {
        }

        public PassiveSharedTerrainStealthEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AllyCount = BR.ReadInt32();
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AllyCount);
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.WildSkills.ShareStealth(_AllyCount, _DistanceFeet);
            return "Shares its stealth";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSharedTerrainStealthEffect NewEffect = new PassiveSharedTerrainStealthEffect(Params);
            NewEffect._AllyCount = _AllyCount;
            NewEffect._DistanceFeet = _DistanceFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSharedTerrainStealthEffect CopyEffect = (PassiveSharedTerrainStealthEffect)Copy;
            _AllyCount = CopyEffect._AllyCount;
            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Sneak")]
        [Description("How many of them.")]
        [DefaultValue(1)]
        public int AllyCount
        {
            get
            {
                return _AllyCount;
            }

            set
            {
                _AllyCount = value;
            }
        }

        [Category("Sneak")]
        [Description("How near the character they must be, in feet.")]
        [DefaultValue(10)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        #endregion
    }
}
