using System.Text.Json.Nodes;

namespace DocPlatform.Domain.Templates;

public record MergedForm(JsonObject Schema, JsonObject UiSchema, IReadOnlyList<SectionTemplate> Sections);

// Pure functions: they never change their input and never read files or databases.
public static class TemplateMerger
{
    public static MergedForm Merge(IReadOnlyList<SectionTemplate> baseSections,
        IReadOnlyList<SectionTemplate> documentSections)
    {
        // Module injection will be added between these two steps later.
        var sections = Overlay(baseSections, documentSections);
        return Assemble(sections);
    }

    // Step 1: combine base and document sections that have the same key.
    public static List<SectionTemplate> Overlay(IReadOnlyList<SectionTemplate> baseSections,
        IReadOnlyList<SectionTemplate> documentSections)
    {
        // The document decides the order. Sections found only in the base go last.
        var result = documentSections
            .Select(doc => baseSections.FirstOrDefault(b => b.Key == doc.Key) is { } match
                ? Combine(match, doc)
                : doc)
            .ToList();

        result.AddRange(baseSections.Where(b => documentSections.All(d => d.Key != b.Key)));
        return result;
    }

    private static SectionTemplate Combine(SectionTemplate baseSection, SectionTemplate doc)
    {
        var schema = baseSection.Schema.DeepClone().AsObject();

        foreach (var (name, value) in doc.Schema)
        {
            if (name == "properties")
            {
                var target = schema["properties"] as JsonObject;
                if (target is null) schema["properties"] = target = new JsonObject();

                foreach (var (field, definition) in value!.AsObject())
                {
                    if (target.ContainsKey(field))
                        throw new InvalidOperationException(
                            $"Section '{doc.Key}' cannot redefine base field '{field}'.");
                    target[field] = definition?.DeepClone();
                }
            }
            else if (name == "required" && schema["required"] is JsonArray required)
            {
                foreach (var item in value!.AsArray())
                    if (!required.Any(r => JsonNode.DeepEquals(r, item)))
                        required.Add(item?.DeepClone());
            }
            else if (!schema.ContainsKey(name))
            {
                schema[name] = value?.DeepClone();
            }
            else if (!JsonNode.DeepEquals(schema[name], value))
            {
                throw new InvalidOperationException(
                    $"Section '{doc.Key}' cannot change base keyword '{name}'.");
            }
        }

        var ui = new JsonObject
        {
            ["type"] = "VerticalLayout",
            ["elements"] = new JsonArray(baseSection.UiSchema.DeepClone(), doc.UiSchema.DeepClone())
        };

        return new SectionTemplate(doc.Key, schema, ui);
    }

    // Step 2: build one schema and one UI schema (a tab per section).
    public static MergedForm Assemble(IReadOnlyList<SectionTemplate> sections)
    {
        var properties = new JsonObject();
        var tabs = new JsonArray();

        foreach (var section in sections)
        {
            var schema = section.Schema.DeepClone().AsObject();
            schema.Remove("$schema");
            properties[section.Key] = schema;

            var content = section.UiSchema.DeepClone().AsObject();
            PrefixScopes(content, section.Key);

            tabs.Add(new JsonObject
            {
                ["type"] = "Category",
                ["label"] = section.Schema["title"]?.GetValue<string>() ?? section.Key,
                ["elements"] = new JsonArray(content)
            });
        }

        return new MergedForm(
            new JsonObject
            {
                ["$schema"] = "https://json-schema.org/draft/2020-12/schema",
                ["type"] = "object",
                ["properties"] = properties
            },
            new JsonObject { ["type"] = "Categorization", ["elements"] = tabs },
            sections);
    }

    // "#/properties/title" becomes "#/properties/general/properties/title".
    private static void PrefixScopes(JsonObject element, string key)
    {
        if (element["scope"]?.GetValue<string>() is { } scope && scope.StartsWith("#/"))
            element["scope"] = $"#/properties/{key}/{scope[2..]}";

        if (element["elements"] is JsonArray children)
            foreach (var child in children.OfType<JsonObject>())
                PrefixScopes(child, key);
    }
}
