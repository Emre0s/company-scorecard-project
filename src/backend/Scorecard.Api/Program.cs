var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
await app.RunAsync().ConfigureAwait(false);

/// <summary>Entry point; public so the test host can reference it.</summary>
public partial class Program;
