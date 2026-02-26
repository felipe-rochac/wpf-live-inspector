namespace LiveWpfInspector;

public sealed class InspectNodeDto
{
    public string Id { get; set; } = string.Empty;
    public string TypeName { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? AutomationId { get; set; }
    public string? DataContextType { get; set; }
    public RectDto? Bounds { get; set; }
    public Dictionary<string, string>? Properties { get; set; }
    public List<InspectNodeDto> Children { get; set; } = new();
}

public sealed class RectDto
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
}
