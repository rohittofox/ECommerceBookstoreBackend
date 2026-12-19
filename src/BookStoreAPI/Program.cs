using System.Text.Json.Serialization;
using BookStoreAPI.Data;
using BookStoreAPI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------
// Services
// ---------------------------------------------------------------------------

// Database: AppDbContext is scoped (one instance per HTTP request).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Application services: scoped, so each request shares one AppDbContext.
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddScoped<IOrderService, OrderService>();

// Turns every error response (exceptions, 404, 405, ...) into a standard ProblemDetails JSON body
// and adds the request's traceId so a problem can be found in the logs.
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);

builder.Services.AddControllers()
    // Read and write enums as text ("Pending") instead of numbers (0). Applies to order status.
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    // Make validation errors (400) clean and consistent.
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = new Dictionary<string, string[]>();

            foreach (var (key, entry) in context.ModelState.Where(e => e.Value?.Errors.Count > 0))
            {
                // JSON problems (malformed body, wrong data type, unknown enum text) have keys that start
                // with "$". Their default messages expose parser details, so replace them with a clear one.
                var isJsonError = key.StartsWith('$');

                var messages = entry!.Errors
                    .Select(e => isJsonError
                        ? (key == "$" ? "The request body is not valid JSON." : "The value has the wrong type or is not an allowed value.")
                        : e.ErrorMessage)
                    .Distinct()
                    .ToArray();

                errors[ToCamelCasePath(key)] = messages;
            }

            // When the body couldn't be read, the framework also reports "the dto field is required".
            // That is just noise next to the real JSON error, so drop it.
            if (errors.Keys.Any(k => k.StartsWith('$')) && errors.ContainsKey("dto"))
            {
                errors.Remove("dto");
            }

            var problem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
                Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
            };
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

            return new BadRequestObjectResult(problem);
        });

// OpenAPI document (/openapi/v1.json) that the Scalar UI reads.
builder.Services.AddOpenApi();

var app = builder.Build();

// ---------------------------------------------------------------------------
// Middleware pipeline (the order matters)
// ---------------------------------------------------------------------------

// 1. Catches any unhandled exception, logs it, and returns a 500 ProblemDetails
//    without leaking stack traces or SQL details to the client.
app.UseExceptionHandler();

// 2. Gives empty error responses (unknown URL -> 404, wrong HTTP method -> 405) a ProblemDetails body.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();            // /openapi/v1.json
    app.MapScalarApiReference(); // /scalar  (interactive API documentation and test UI)
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// "Items[0].Quantity" -> "items[0].quantity", so error keys match the camelCase JSON property names.
// Keys that start with "$" (JSON path errors such as "$.status") are left as they are.
static string ToCamelCasePath(string path) =>
    path.StartsWith('$')
        ? path
        : string.Join('.', path.Split('.').Select(part =>
            part.Length == 0 ? part : char.ToLowerInvariant(part[0]) + part[1..]));
