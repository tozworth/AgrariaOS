namespace AgrariaOS.Configuration;

public sealed class TodoRecord
{
    public string Id { get; set; } = "";
    public string Text { get; set; } = "";
    public bool Done { get; set; }
}

public sealed class NoteRecord
{
    public string Id { get; set; } = "";
    // "note" is flat text; "todo" is a checklist.
    public string Kind { get; set; } = "note";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public List<TodoRecord> Items { get; set; } = new();
}
