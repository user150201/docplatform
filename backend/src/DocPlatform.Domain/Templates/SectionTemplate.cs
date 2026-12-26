using System.Text.Json.Nodes;

namespace DocPlatform.Domain.Templates;

public record SectionTemplate(string Key, JsonObject Schema, JsonObject UiSchema);

public record TemplateError(string Section, string? ControlId, string Message);