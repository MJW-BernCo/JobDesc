// Ignore Spelling: Levenshtein

using JobDesc;
using JobDesc.Configuration;

var builder = WebApplication.CreateBuilder(args);

// --- 1. SERVICE CONFIGURATION ---

// Add Razor Pages support
builder.Services.AddRazorPages();

// Logic to pick the connection string from AppSettings
var connectionKey = "DBConn";
var connString = builder.Configuration.GetConnectionString(connectionKey);

// Bind Fuzzy Settings for the search logic
builder.Services.Configure<FuzzySettings>(
		builder.Configuration.GetSection("FuzzyLogicSettings"));

// Register the DatabaseConfig as a Singleton for Injection into PageModels
builder.Services.AddSingleton(new DatabaseConfig { ConnectionString = connString });

var app = builder.Build();

// --- 2. MIDDLEWARE PIPELINE ---

if(!app.Environment.IsDevelopment())
{
	 // Use the custom Error page in production to hide technical details from bots
	 app.UseExceptionHandler("/Error");

	 // Enforce HSTS for secure nationwide access
	 app.UseHsts();
}
else
{
	 // Only show detailed errors in local development
	 app.UseDeveloperExceptionPage();
}

// Redirect HTTP traffic to HTTPS automatically
app.UseHttpsRedirection();

// Serve files from wwwroot (CSS, BernCo Images, JS)
app.UseStaticFiles();

// Set up routing for Razor Pages
app.UseRouting();

// Map the endpoints
app.MapRazorPages();

// Start the application
app.Run();

// --- 3. DATA MODELS ---

public class FuzzySettings
{
	 public double SimilarityThreshold { get; set; }
	 public bool EnableLevenshtein { get; set; }
}