using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class Domain
    {
        // The domains read so far, shared by every character.
        private static readonly Dictionary<string, Domain> DicDomainByPath = new Dictionary<string, Domain>();

        public string Name;
        public string Description;

        public string DomainSpellRelativePath;
        public Action DomainSpell;

        public string AdvancedDomainSpellRelativePath;
        public Action AdvancedDomainSpell;

        public string AdvancedLinkedDomainRelativePath;
        public Domain AdvancedLinkedDomain;

        public Domain(string DomainPath, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
            : this(DomainPath)
        {
        }

        public Domain(string DomainPath)
        {
            FileStream FS = new FileStream("Content/Life Sim/Domains/" + DomainPath + ".ped", FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            Name = BR.ReadString();
            Description = BR.ReadString();

            DomainSpellRelativePath = BR.ReadString();
            AdvancedDomainSpellRelativePath = BR.ReadString();
            AdvancedLinkedDomainRelativePath = BR.ReadString();

            BR.Close();
            FS.Close();
        }

        public static Domain GetDomain(string DomainPath)
        {
            Domain ReadDomain;
            if (!DicDomainByPath.TryGetValue(DomainPath, out ReadDomain))
            {
                ReadDomain = new Domain(DomainPath);
                DicDomainByPath.Add(DomainPath, ReadDomain);
            }

            return ReadDomain;
        }
    }
}
