using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One power of a Dark Cloud weapon: a skill chain file of Content/Bright Sky/Weapon Effects, which the weapons know by its name.
    /// </summary>
    public class WeaponPower
    {
        private readonly List<BaseAutomaticSkill> ListSkill;

        /// <summary>
        /// What the menus say in place of the weapon's own description, empty to keep it.
        /// </summary>
        public readonly string Description;

        public WeaponPower(string FilePath, WeaponPowerParams Params)
        {
            ListSkill = new List<BaseAutomaticSkill>();

            FileStream FS = new FileStream(FilePath, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            int ListSkillCount = BR.ReadInt32();
            for (int S = 0; S < ListSkillCount; ++S)
            {
                ListSkill.Add(new BaseAutomaticSkill(BR, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget));
            }

            BR.Close();
            FS.Close();

            Params.GlobalContext.Message = string.Empty;
            Activate(WeaponPowerRequirement.DescriptionName);
            Description = Params.GlobalContext.Message;
            Params.GlobalContext.Message = string.Empty;
        }

        public void Activate(string RequirementName)
        {
            foreach (BaseAutomaticSkill ActiveSkill in ListSkill)
            {
                ActiveSkill.AddSkillEffectsToTarget(RequirementName);
            }
        }
    }
}
