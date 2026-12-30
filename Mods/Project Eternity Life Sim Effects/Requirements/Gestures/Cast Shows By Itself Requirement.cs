using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when what the cast has its user do is seen by itself: it Strikes, makes a maneuver, reloads a weapon or ducks behind something.
    public sealed class CastShowsByItselfRequirement : LifeSimRequirement
    {
        public CastShowsByItselfRequirement()
            : this(null)
        {
        }

        public CastShowsByItselfRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Cast Shows By Itself", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            bool MakesBlow = SpellCastContext.ListStrike.Count > 0 || SpellCastContext.ListManeuver.Count > 0;
            return MakesBlow || SpellCastContext.WeaponHandling.ReloadsWeapon || TakenCover.IsGivenBy(SpellCastContext);
        }

        public override BaseSkillRequirement Copy()
        {
            CastShowsByItselfRequirement NewRequirement = new CastShowsByItselfRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
