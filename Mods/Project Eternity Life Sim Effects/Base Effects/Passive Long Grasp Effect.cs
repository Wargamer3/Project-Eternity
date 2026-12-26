using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character reaches farther with every melee weapon without reach that it holds in both hands, as one whose vines hold it.
    public sealed class PassiveLongGraspEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Long Grasp";

        private int _ReachFeet = 5;

        public PassiveLongGraspEffect()
            : base(Name, false)
        {
        }

        public PassiveLongGraspEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReachFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ReachFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.ListWeaponReach.Add(new WeaponReach(_ReachFeet));
            return "Longer grasp";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveLongGraspEffect NewEffect = new PassiveLongGraspEffect(Params);
            NewEffect._ReachFeet = _ReachFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveLongGraspEffect CopyEffect = (PassiveLongGraspEffect)Copy;
            _ReachFeet = CopyEffect._ReachFeet;
        }

        #region Properties

        [Category("Weapon")]
        [Description("The feet added to its reach.")]
        [DefaultValue(5)]
        public int ReachFeet
        {
            get
            {
                return _ReachFeet;
            }

            set
            {
                _ReachFeet = value;
            }
        }

        #endregion
    }
}
