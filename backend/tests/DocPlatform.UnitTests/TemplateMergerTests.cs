using System.Text.Json.Nodes;
using DocPlatform.Domain.Templates;

namespace DocPlatform.UnitTests;

public class TemplateMergerTests
{
    private static SectionTemplate Load(string template, string key)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "templates")))
            dir = dir.Parent;

        var folder = Path.Combine(dir!.FullName, "templates", template, "1", key);
        JsonObject Read(string file) =>
            JsonNode.Parse(File.ReadAllText(Path.Combine(folder, file)))!.AsObject();

        return new SectionTemplate(key, Read("schema.json"), Read("ui-schema.json"));
    }

    private static List<SectionTemplate> Base() => [Load("base", "budget")];

    private static List<SectionTemplate> Document() =>
    [
        Load("project-application", "general"),
        Load("project-application", "workPlan"),
        Load("project-application", "budget")
    ];

    [Fact]
    public void Merged_template_is_valid_and_keeps_document_order()
    {
        var form = TemplateMerger.Merge(Base(), Document());

        Assert.Equal(["general", "workPlan", "budget"], form.Sections.Select(s => s.Key));
        Assert.Empty(TemplateValidator.Validate(form.Sections));
    }

    [Fact]
    public void Base_and_document_fields_are_combined()
    {
        var form = TemplateMerger.Merge(Base(), Document());
        var fields = form.Schema["properties"]!["budget"]!["properties"]!.AsObject();

        Assert.True(fields.ContainsKey("declarationAccepted"));
        Assert.True(fields.ContainsKey("requestedAmount"));
    }

    [Fact]
    public void Combined_ui_schema_has_full_scopes()
    {
        var form = TemplateMerger.Merge(Base(), Document());
        var scope = form.UiSchema["elements"]![0]!["elements"]![0]!["elements"]![0]!["scope"];

        Assert.Equal("#/properties/general/properties/title", scope!.GetValue<string>());
    }

    [Fact]
    public void Document_cannot_redefine_a_base_field()
    {
        var baseSections = Base();
        var clash = new SectionTemplate("budget",
            baseSections[0].Schema.DeepClone().AsObject(), baseSections[0].UiSchema);

        Assert.Throws<InvalidOperationException>(
            () => TemplateMerger.Merge(baseSections, [clash]));
    }

    [Fact]
    public void Merge_does_not_change_its_input()
    {
        var document = Document();
        var before = document[0].UiSchema.ToJsonString();

        TemplateMerger.Merge(Base(), document);

        Assert.Equal(before, document[0].UiSchema.ToJsonString());
    }
}
