using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the opponent got on its save against the lasting spell, as the foe that fears a weapon. False for a creature that made none.
    public sealed class SpellSaveResultRequirement : LifeSimRequirement
    {
        private string _Degrees = "Failure";

        public SpellSaveResultRequirement()
            : this(null)
        {
        }

        public SpellSaveResultRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Save Result", Params)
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
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return Opponent != null && Params.SpellCastContext.LastingSpell.HasSaveResult(Opponent, _Degrees);
        }

        public override BaseSkillRequirement Copy()
        {
            SpellSaveResultRequirement NewRequirement = new SpellSaveResultRequirement(Params);
            NewRequirement._Degrees = _Degrees;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellSaveResultRequirement CopyRequirement = (SpellSaveResultRequirement)Copy;
            _Degrees = CopyRequirement._Degrees;
        }

        #region Properties

        [Category("Save")]
        [Description("Results that count, separated by |: CriticalSuccess is written Critical, then Success, FailureOnly and CriticalFailure.")]
        [DefaultValue("Failure")]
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
