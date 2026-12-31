using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a power of a Dark Cloud weapon does at one of the moments of WeaponPowerRequirement. The effects are in Project Eternity Bright Sky Effects; any
    /// DLL or script of Effects/Bright Sky can add others.
    /// </summary>
    public abstract class WeaponPowerEffect : BaseEffect
    {
        protected readonly WeaponPowerParams Params;

        protected WeaponPowerEffect(string EffectTypeName, WeaponPowerParams Params)
            : base(EffectTypeName, false)
        {
            this.Params = Params;
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        protected override void DoQuickLoad(BinaryReader BR, FormulaParser ActiveParser)
        {
        }

        protected override void DoQuickSave(BinaryWriter BW)
        {
        }

        protected override void ReactivateEffect()
        {
            DoExecuteEffect();
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
