using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a weapon of Dark Cloud 2 does at one of the moments of DarkCloud2Requirement. The effects are in Project Eternity Bright Sky Effects; any DLL or
    /// script of Effects/Bright Sky can add others.
    /// </summary>
    public abstract class DarkCloud2Effect : BaseEffect
    {
        protected readonly DarkCloud2EffectParams Params;

        protected DarkCloud2Effect(string EffectTypeName, DarkCloud2EffectParams Params)
            : base(EffectTypeName, false)
        {
            this.Params = Params;
        }

        public override bool CanActivate()
        {
            return true;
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
    }
}
