using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using TownOfHost.Roles.Core;

namespace TownOfHost;

public static class JsonManager
{
    public static bool RoleInitialized = false;
    public class OptionJsonData
    {
        public int Id { get; set; }
        public OptionTypes Type { get; set; }
        public string Name { get; set; }
        public int Value { get; set; }
        public float? Max { get; set; }
        public float? Min { get; set; }
        public float? Step { get; set; }
        public int DefaultValue { get; set; }
        public int ParentId { get; set; }

        public enum OptionTypes
        {
            Assign,
            Boolean,
            Filter,
            Float,
            Integer,
            Preset,
            String,
            Object
        }
    }
    public class RoleJsonData
    {
        public int ConfigId { get; set; }
        public string Name { get; set; }
        public CustomRoleTypes Team { get; set; }
        public string Intro { get; set; }
    }
    public static void OptionsParseJson()
    {
        if (RoleInitialized) return;
        if (!Directory.Exists(Main.SourceCodeFolder)) return;
        RoleInitialized = true;

        var data = OptionItem.AllOptions
            .Select(x => new OptionJsonData
            {
                Id = x.Id,
                Type = x switch
                {
                    AssignOptionItem => OptionJsonData.OptionTypes.Assign,
                    BooleanOptionItem => OptionJsonData.OptionTypes.Boolean,
                    FilterOptionItem => OptionJsonData.OptionTypes.Filter,
                    FloatOptionItem => OptionJsonData.OptionTypes.Float,
                    IntegerOptionItem => OptionJsonData.OptionTypes.Integer,
                    PresetOptionItem => OptionJsonData.OptionTypes.Preset,
                    StringOptionItem => OptionJsonData.OptionTypes.String,
                    ObjectOptionitem => OptionJsonData.OptionTypes.Object,
                    _ => throw new NotImplementedException()
                },
                Name = x.Name,
                Value = x.CurrentValue,
                Max = x switch
                {
                    AssignOptionItem item => item.Rule.MaxValue,
                    BooleanOptionItem => null,
                    FilterOptionItem item => item.Rule.MaxValue,
                    FloatOptionItem item => item.Rule.MaxValue,
                    IntegerOptionItem item => item.Rule.MaxValue,
                    PresetOptionItem item => item.Rule.MaxValue,
                    StringOptionItem => null,
                    ObjectOptionitem => null,
                    _ => throw new NotImplementedException()
                },
                Min = x switch
                {
                    AssignOptionItem item => item.Rule.MinValue,
                    BooleanOptionItem => null,
                    FilterOptionItem item => item.Rule.MinValue,
                    FloatOptionItem item => item.Rule.MinValue,
                    IntegerOptionItem item => item.Rule.MinValue,
                    PresetOptionItem item => item.Rule.MinValue,
                    StringOptionItem => null,
                    ObjectOptionitem => null,
                    _ => throw new NotImplementedException()
                },
                Step = x switch
                {
                    AssignOptionItem item => item.Rule.Step,
                    BooleanOptionItem => null,
                    FilterOptionItem item => item.Rule.Step,
                    FloatOptionItem item => item.Rule.Step,
                    IntegerOptionItem item => item.Rule.Step,
                    PresetOptionItem item => item.Rule.Step,
                    StringOptionItem => null,
                    ObjectOptionitem => null,
                    _ => throw new NotImplementedException()
                },
                DefaultValue = x.DefaultValue,
                ParentId = x.Parent?.Id ?? -1
            })
            .ToList();
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        File.WriteAllText(Main.SourceCodeFolder + "Options.json", json);
    }
    public static void RolesParseJson()
    {
        if (!Directory.Exists(Main.SourceCodeFolder)) return;

        var data = CustomRolesHelper.AllRoles.Where(x => x.IsMainRole() && !x.IsCombinationRole() && x.GetRoleInfo() != null)
            .Select(x => new RoleJsonData
            {
                ConfigId = x.GetRoleInfo().ConfigId,
                Name = UtilsRoleText.GetRoleName(x),
                Team = x.GetCustomRoleTypes(),
                Intro = $"{x}Info".GetString()
            })
            .ToList();
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        File.WriteAllText(Main.SourceCodeFolder + "Roles.json", json);
    }
}
