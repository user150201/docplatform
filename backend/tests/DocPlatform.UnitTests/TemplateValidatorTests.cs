using System.Text.Json.Nodes;
using DocPlatform.Domain.Templates;

namespace DocPlatform.UnitTests;

public class TemplateValidatorTests
{
    // Finds the "templates" folder by walking up from the test output folder.
    private static SectionTemplate LoadGeneral()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "templates")))
            dir = dir.Parent;

        var folder = Path.Combine(dir!.FullName, "templates", "project-application", "1", "general");
        JsonObject Load(string file) =>
            JsonNode.Parse(File.ReadAllText(Path.Combine(folder, file)))!.AsObject();

        return new SectionTemplate("general", Load("schema.json"), Load("ui-schema.json"));
    }

    private static JsonObject Control(SectionTemplate s, int index) =>
        s.UiSchema["elements"]![index]!.AsObject();

    [Fact]
    public void Seed_section_is_valid()
    {
        Assert.Empty(TemplateValidator.Validate([LoadGeneral()]));
    }

    [Fact]
    public void Reports_broken_scope()
    {
        var section = LoadGeneral();
        Control(section, 0)["scope"] = "#/properties/titel";

        var error = Assert.Single(TemplateValidator.Validate([section]));
        Assert.Contains("does not exist", error.Message);
    }

    [Fact]
    public void Reports_duplicate_control_id()
    {
        var section = LoadGeneral();
        Control(section, 1)["options"]!["controlId"] = "general.title";

        var error = Assert.Single(TemplateValidator.Validate([section]));
        Assert.Contains("Duplicate", error.Message);
    }

    [Fact]
    public void Reports_rule_pointing_to_missing_field()
    {
        var section = LoadGeneral();
        Control(section, 2)["options"]!["rules"]![0]!["conditions"]![0]!["scope"] = "general.nothing";

        var error = Assert.Single(TemplateValidator.Validate([section]));
        Assert.Contains("missing field", error.Message);
    }
}