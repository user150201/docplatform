namespace DocPlatform.Domain.Entities;

public enum TemplateKind { Base, Document }
public enum TemplateStatus { Draft, Published }

public class Template
{
    public Guid Id { get; set; }
    public required string Type { get; set; }
    public TemplateKind Kind { get; set; }
    public int Version { get; set; }
    public TemplateStatus Status { get; set; }
    public int? BaseVersion { get; set; }
    public List<TemplateSection> Sections { get; set; } = [];
}

public class TemplateSection
{
    public Guid Id { get; set; }
    public Guid TemplateId { get; set; }
    public required string Key { get; set; }
    public int Order { get; set; }
    public required string SchemaJson { get; set; }
    public required string UiSchemaJson { get; set; }
}