using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can make the melee Strike of a reaction with the ranged weapon it holds, at a creature this close. Added at the Refresh Passive Bonuses moment.
    public sealed class PassiveRangedReactionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Ranged Reaction";

        private int _DistanceFeet = 5;

        public PassiveRangedReactionEffect()
            : base(Name, false)
        {
        }

        public PassiveRangedReactionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.RangedReactionFeet = Math.Max(Params.BattleContext.Self.Combat.RangedReactionFeet, _DistanceFeet);
            return "Ranged reactions";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveRangedReactionEffect NewEffect = new PassiveRangedReactionEffect(Params);
            NewEffect._DistanceFeet = _DistanceFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveRangedReactionEffect CopyEffect = (PassiveRangedReactionEffect)Copy;
            _DistanceFeet = CopyEffect._DistanceFeet;
        }

        #region Properties

        [Category("Reaction")]
        [Description("How close the creature must stand, in feet.")]
        [DefaultValue(5)]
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
