using System.Text.Json;
using System.Text.Json.Nodes;

namespace DocPlatform.Domain.Templates;

public static class TemplateValidator
{
    public static List<TemplateError> Validate(IReadOnlyList<SectionTemplate> sections)
    {
        var errors = new List<TemplateError>();
        var usedIds = new HashSet<string>();

        foreach (var section in sections)
            Visit(section.UiSchema, section, sections, usedIds, errors);

        return errors;
    }

    // Walks the UI schema tree: layouts contain "elements", controls have a "scope".
    private static void Visit(JsonObject element, SectionTemplate section,
        IReadOnlyList<SectionTemplate> all, HashSet<string> usedIds, List<TemplateError> errors)
    {
        if (Text(element["type"]) == "Control")
            CheckControl(element, section, all, usedIds, errors);

        if (element["elements"] is JsonArray children)
            foreach (var child in children.OfType<JsonObject>())
                Visit(child, section, all, usedIds, errors);
    }

    private static void CheckControl(JsonObject control, SectionTemplate section,
        IReadOnlyList<SectionTemplate> all, HashSet<string> usedIds, List<TemplateError> errors)
    {
        var options = control["options"] as JsonObject;
        var id = Text(options?["controlId"]);

        void Fail(string message) => errors.Add(new TemplateError(section.Key, id, message));

        if (string.IsNullOrWhiteSpace(id))
            Fail("Control has no controlId.");
        else if (!usedIds.Add(id))
            Fail($"Duplicate controlId '{id}'.");

        var scope = Text(control["scope"]);
        if (scope is null || !ScopeExists(section.Schema, scope))
            Fail($"Scope '{scope}' does not exist in the schema.");

        if (options?["rules"] is not JsonArray rules) return;

        foreach (var rule in rules.OfType<JsonObject>())
        {
            if (rule["conditions"] is not JsonArray conditions) continue;

            foreach (var condition in conditions.OfType<JsonObject>())
            {
                var target = Text(condition["scope"]);
                if (target is null || !FieldExists(all, target))
                    Fail($"Rule refers to missing field '{target}'.");
            }
        }
    }

    // A scope looks like "#/properties/address/properties/city".
    private static bool ScopeExists(JsonObject schema, string scope)
    {
        var parts = scope.Split('/');
        if (parts.Length < 3 || parts.Length % 2 == 0 || parts[0] != "#") return false;

        var current = schema;
        for (var i = 1; i < parts.Length; i += 2)
        {
            if (parts[i] != "properties") return false;
            if ((current["properties"] as JsonObject)?[parts[i + 1]] is not JsonObject next) return false;
            current = next;
        }
        return true;
    }

    // A rule target looks like "general.isContinuation".
    private static bool FieldExists(IReadOnlyList<SectionTemplate> sections, string target)
    {
        var parts = target.Split('.');
        if (parts.Length < 2) return false;

        var section = sections.FirstOrDefault(s => s.Key == parts[0]);
        if (section is null) return false;

        var scope = "#/properties/" + string.Join("/properties/", parts.Skip(1));
        return ScopeExists(section.Schema, scope);
    }

    private static string? Text(JsonNode? node) =>
        node?.GetValueKind() == JsonValueKind.String ? node.GetValue<string>() : null;
}