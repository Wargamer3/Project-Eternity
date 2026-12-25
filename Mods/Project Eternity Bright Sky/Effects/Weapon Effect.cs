using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One special power of the weapons and attachments of Dark Cloud 2: a skill chain file of Content/Bright Sky 2/Weapon Effects, which they know by its
    /// name.
    /// </summary>
    public class WeaponEffect
    {
        public const string FileExtension = ".pesc";
        public const int NoIcon = -1;

        public readonly string Name;
        private readonly List<BaseAutomaticSkill> ListSkill;

        /// <summary>
        /// Its place among the twelve icons of the menu's status picture, or NoIcon.
        /// </summary>
        public int IconIndex;

        /// <summary>
        /// The effect that goes away with it when a weapon would have both, empty for none.
        /// </summary>
        public string OppositeName;

        public WeaponEffect(string FilePath, DarkCloud2EffectParams Params)
        {
            Name = Path.GetFileNameWithoutExtension(FilePath);
            IconIndex = NoIcon;
            OppositeName = string.Empty;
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

            Params.GlobalContext.DescribedEffect = this;
            Activate(DarkCloud2Requirement.DescriptionName);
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
