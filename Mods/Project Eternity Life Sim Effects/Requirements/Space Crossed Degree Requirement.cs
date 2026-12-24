using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the check of the spell user to go through the space of the creature, as in a charge that shoves enemies aside, has one of these degrees. Read at the Spell
    // Space Crossed moment.
    public sealed class SpaceCrossedDegreeRequirement : LifeSimRequirement
    {
        private string _Degrees = "Success|CriticalSuccess";

        public SpaceCrossedDegreeRequirement()
            : this(null)
        {
        }

        public SpaceCrossedDegreeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Space Crossed Degree", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Degrees = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Degrees);
        }

        public override bool CanActivatePassive()
        {
            string CrossedDegree = Params.SpellCastContext.LastingSpell.CrossedDegree.ToString();
            foreach (string ListedDegree in _Degrees.Split('|'))
            {
                if (string.Equals(ListedDegree.Trim(), CrossedDegree, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            SpaceCrossedDegreeRequirement NewRequirement = new SpaceCrossedDegreeRequirement(Params);
            NewRequirement._Degrees = _Degrees;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpaceCrossedDegreeRequirement CopyRequirement = (SpaceCrossedDegreeRequirement)Copy;
            _Degrees = CopyRequirement._Degrees;
        }

        #region Properties

        [Category("Check")]
        [Description("The degrees that count, separated by |: CriticalSuccess, Success, Failure, CriticalFailure.")]
        [DefaultValue("Success|CriticalSuccess")]
        public string Degrees
        {
            get
            {
                return _Degrees;
            }
            set
            {
                _Degrees = value;
            }
        }

        #endregion
    }
}
