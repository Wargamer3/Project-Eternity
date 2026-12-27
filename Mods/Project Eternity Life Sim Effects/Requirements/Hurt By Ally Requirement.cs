using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hurt that triggered the reaction comes from an ally of the character near it.
    public sealed class HurtByAllyRequirement : LifeSimRequirement
    {
        private int _DistanceFeet = 30;

        public HurtByAllyRequirement()
            : this(null)
        {
        }

        public HurtByAllyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Hurt By Ally", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter HurtSource = Params.SpellCastContext.Trigger.Hurt.Source;
            PlayerCharacter Self = Params.BattleContext.Self;
            if (HurtSource == null || HurtSource == Self || !Params.BattleContext.Fight.Relations.IsAllied(Self, HurtSource))
            {
                return false;
            }

            return _DistanceFeet <= 0 || CombatFrame.Distance(Self, HurtSource) <= OverworldEncounter.GetReachUnits(Self, HurtSource, _DistanceFeet);
        }

        public override BaseSkillRequirement Copy()
        {
            HurtByAllyRequirement NewRequirement = new HurtByAllyRequirement(Params);
            NewRequirement._DistanceFeet = _DistanceFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            HurtByAllyRequirement CopyRequirement = (HurtByAllyRequirement)Copy;
            _DistanceFeet = CopyRequirement._DistanceFeet;
        }

        #region Properties

        [Category("Reaction")]
        [Description("How near the ally must be, in feet. 0 for any distance.")]
        [DefaultValue(30)]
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
