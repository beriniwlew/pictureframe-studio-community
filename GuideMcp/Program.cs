using ModelContextProtocol.Server;
using ModelContextProtocol.Protocol;
using PictureFrame;
using System.Reflection;

static string Document(string name)
{
    using var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!);
    return reader.ReadToEnd();
}

var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Guide", "Current-step.txt"));
var options = new McpServerOptions
{
    ServerInfo = new Implementation { Name = "studio-practice", Version = "0.27" },
    ToolCollection = []
};
void Add(string name, string description, Func<string> read) =>
    options.ToolCollection.Add(McpServerTool.Create(read, new McpServerToolCreateOptions
    {
        Name = name, Description = description, ReadOnly = true, Destructive = false, OpenWorld = false
    }));
Add("practice_step", "Last saved fictional milestone only. May be stale. Confirm with the operator.", () => GuideCheckpoint.Read(path));
Add("practice_guide", "Read the fixed fictional walkthrough for this build.", () => Document("Walkthrough.md"));
Add("feedback_template", "Read a blank feedback template. No observations or saving.", () => Document("Feedback.md"));
await using var server = McpServer.Create(new StdioServerTransport(options), options);
await server.RunAsync();
