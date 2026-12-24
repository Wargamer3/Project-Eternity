using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground hinders the character less, as a guide used to the wilds. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveIgnoresTerrainEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Ignores Terrain";

        private int _IgnoredMoveCost = 1;
        private bool _IgnoresHazards = false;

        public PassiveIgnoresTerrainEffect()
            : base(Name, false)
        {
        }

        public PassiveIgnoresTerrainEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IgnoredMoveCost = BR.ReadInt32();
            _IgnoresHazards = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_IgnoredMoveCost);
            BW.Write(_IgnoresHazards);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.IgnoredMoveCost = Math.Max(Combat.IgnoredMoveCost, _IgnoredMoveCost);
            Combat.IgnoresHazardousTerrain |= _IgnoresHazards;
            return "Ignores difficult terrain";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveIgnoresTerrainEffect NewEffect = new PassiveIgnoresTerrainEffect(Params);
            NewEffect._IgnoredMoveCost = _IgnoredMoveCost;
            NewEffect._IgnoresHazards = _IgnoresHazards;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveIgnoresTerrainEffect CopyEffect = (PassiveIgnoresTerrainEffect)Copy;
            _IgnoredMoveCost = CopyEffect._IgnoredMoveCost;
            _IgnoresHazards = CopyEffect._IgnoresHazards;
        }

        #region Properties

        [Category("Terrain")]
        [Description("1 ignores difficult terrain and treats greater difficult terrain as difficult terrain. 2 ignores both.")]
        [DefaultValue(1)]
        public int IgnoredMoveCost
        {
            get
            {
                return _IgnoredMoveCost;
            }
            set
            {
                _IgnoredMoveCost = value;
            }
        }

        [Category("Terrain")]
        [Description("The ground that hurts those who cross it doesn't hurt the character.")]
        [DefaultValue(false)]
        public bool IgnoresHazards
        {
            get
            {
                return _IgnoresHazards;
            }
            set
            {
                _IgnoresHazards = value;
            }
        }

        #endregion
    }
}
