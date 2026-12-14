// The application's entry point on .NET 10. MVC 5 runs inside UseMvc6(); anything else from .NET 10 goes around it.
using Microsoft.AspNetCore.Builder;

var builder = WebApplication.CreateBuilder(args);
builder.AddMvc6();
var app = builder.Build();
app.UseMvc6();
app.Run();
