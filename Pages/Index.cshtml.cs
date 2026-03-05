using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using JobDesc.Configuration;
using JobDesc.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace JobDesc.Pages
{
	 public class IndexModel:PageModel
	 {
			private readonly DatabaseConfig _config;
			private readonly IWebHostEnvironment _env;

			// Inject both Config and Environment
			public IndexModel(DatabaseConfig config, IWebHostEnvironment env)
			{
				 _config = config;
				 _env = env;
			}

			[BindProperty(SupportsGet = true)]
			public string ViewMode { get; set; } = "Alpha";

			[BindProperty(SupportsGet = true)]
			public string SelectedFamily { get; set; }

			[BindProperty(SupportsGet = true)]
			public string SearchTerm { get; set; }

			[BindProperty(SupportsGet = true)]
			public string Code { get; set; }

			public Job_Desc SelectedJob { get; set; }
			public List<string> JobFamilies { get; set; } = new();
			public List<Job_Desc> FilteredResults { get; set; } = new();
			public Dictionary<char, List<Job_Desc>> AlphaJobs { get; set; } = new();
			public bool IsFuzzyMatch { get; set; } = false;

			public IActionResult OnGetDownloadPdf(string code)
			{
				 // Instead of fighting the PDF engine, just reload the page 
				 // and tell the JavaScript to fire the print dialog immediately.
				 return RedirectToPage("Index", new { Code = code, ViewMode = "Detail", TriggerPrint = "true" });
			}

			public void OnGet()
			{
				 foreach(char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ")
						AlphaJobs[c] = new List<Job_Desc>();

				 using var conn = new SqlConnection(_config.ConnectionString);
				 conn.Open();
				 LoadDropdown(conn);

				 if(!string.IsNullOrEmpty(Code))
				 {
						this.ViewMode = "Detail";
						LoadJobDetail(conn, Code);
				 }
				 else if(this.ViewMode == "Search" || !string.IsNullOrEmpty(SearchTerm))
				 {
						this.ViewMode = "Search";
						ExecuteFuzzySearch(conn);
				 }
				 else if(this.ViewMode == "Family" && !string.IsNullOrEmpty(SelectedFamily))
				 {
						LoadFilteredJobs(conn, "SELECT Code, Name FROM Job_Desc WHERE RTRIM(Family) = @p ORDER BY Name", SelectedFamily);
				 }
				 else
				 {
						this.ViewMode = "Alpha";
						LoadAlphaJobs(conn);
				 }
			}

			private void ExecuteFuzzySearch(SqlConnection conn)
			{
				 if(string.IsNullOrEmpty(SearchTerm))
						return;

				 string cleanTerm = System.Text.RegularExpressions.Regex.Replace(SearchTerm, @"[^a-zA-Z0-9\s]", "");
				 cleanTerm = cleanTerm.Trim().ToLower();

				 if(string.IsNullOrEmpty(cleanTerm))
						return;

				 bool foundExact = false;
				 string sql = @"
                SELECT Code, Name, 1 AS Priority FROM Job_Desc 
                WHERE Name LIKE @p OR Code LIKE @p
                UNION ALL
                SELECT Code, Name, 2 AS Priority FROM Job_Desc
                WHERE Name LIKE @raw + '%'
                UNION ALL
                SELECT Code, Name, 3 AS Priority FROM Job_Desc 
                WHERE (LEN(Name) < 100)
                AND dbo.Levenshtein(LOWER(RTRIM(LTRIM(LEFT(Name, LEN(@raw) + 2)))), @raw) <= 2
                ORDER BY Priority, Name";

				 using var cmd = new SqlCommand(sql, conn);
				 cmd.Parameters.AddWithValue("@p", $"%{cleanTerm}%");
				 cmd.Parameters.AddWithValue("@raw", cleanTerm);

				 using var reader = cmd.ExecuteReader();
				 while(reader.Read())
				 {
						string code = reader["Code"]?.ToString();
						int priority = Convert.ToInt32(reader["Priority"]);
						if(priority == 1)
							 foundExact = true;

						if(!FilteredResults.Any(j => j.Code == code))
						{
							 FilteredResults.Add(new Job_Desc { Code = code, Name = reader["Name"]?.ToString() });
						}
				 }
				 IsFuzzyMatch = FilteredResults.Any() && !foundExact;
			}

			private void LoadJobDetail(SqlConnection conn, string code)
			{
				 Job_Desc? job = null;
				 using(var cmd = new SqlCommand("SELECT * FROM Job_Desc WHERE Code = @code", conn))
				 {
						cmd.Parameters.AddWithValue("@code", code);
						using var reader = cmd.ExecuteReader();
						if(reader.Read())
						{
							 job = new Job_Desc
							 {
									Name = reader["Name"]?.ToString(),
									Code = reader["Code"]?.ToString(),
									Pay_Rate_Type = reader["Pay_Rate_Type"]?.ToString(),
									Comp_Pay_Rng = reader["Comp_Pay_Rng"]?.ToString(),
									Comp_Grade = reader["Comp_Grade"]?.ToString(),
									Unions = reader["Unions"]?.ToString(),
									Summary = reader["Summary"]?.ToString(),
									Description = reader["Description"]?.ToString(),
									Add_Desc = reader["Add_Desc"]?.ToString(),
									Rev_Date = reader["Rev_Date"] as DateTime?,
									Pay_Range_Min = reader["Pay_Range_Min"] as decimal?,
									Pay_Range_Max = reader["Pay_Range_Max"] as decimal?
							 };
						}
				 }

				 if(job != null)
				 {
						// Correct Core pathing for templates
						string templatePath = Path.Combine(_env.WebRootPath, "templates", "Raw_PDF.html");

						if(System.IO.File.Exists(templatePath))
						{
							 string html = System.IO.File.ReadAllText(templatePath);

							 string hourlyStr = "N/A";
							 string annualStr = "N/A";
							 if(job.Pay_Range_Min.HasValue && job.Pay_Range_Max.HasValue)
							 {
									if(job.Pay_Rate_Type?.ToLower() == "hourly")
									{
										 hourlyStr = $"{job.Pay_Range_Min:C2} - {job.Pay_Range_Max:C2}";
										 annualStr = $"{(job.Pay_Range_Min * 2080):C0} - {(job.Pay_Range_Max * 2080):C0}";
									}
									else
									{
										 annualStr = $"{job.Pay_Range_Min:C0} - {job.Pay_Range_Max:C0}";
										 hourlyStr = $"{(job.Pay_Range_Min / 2080):C2} - {(job.Pay_Range_Max / 2080):C2}";
									}
							 }

							 job.FullHtmlOutput = html.Replace("[Name]", job.Name)
												.Replace("[Code]", job.Code)
												.Replace("[Pay_Rate_Type]", job.Pay_Rate_Type)
												.Replace("[Comp_Pay_Rng]", job.Comp_Pay_Rng)
												.Replace("[Comp_Grade]", job.Comp_Grade)
												.Replace("[Hourly_Rng]", hourlyStr)
												.Replace("[Annual_Rng]", annualStr)
												.Replace("[Unions]", job.Unions ?? "N/A")
												.Replace("[Summary]", job.Summary)
												.Replace("[Description]", job.Description)
												.Replace("[Add_Desc]", job.Add_Desc)
												.Replace("[Rev_Date]", job.Rev_Date?.ToString("MM/dd/yyyy") ?? "N/A");
						}
						SelectedJob = job;
				 }
			}

			private void LoadFilteredJobs(SqlConnection conn, string sql, string paramValue)
			{
				 using var cmd = new SqlCommand(sql, conn);
				 cmd.Parameters.AddWithValue("@p", paramValue);
				 using var reader = cmd.ExecuteReader();
				 while(reader.Read())
				 {
						FilteredResults.Add(new Job_Desc { Code = reader["Code"]?.ToString() ?? string.Empty, Name = reader["Name"]?.ToString() ?? string.Empty });
				 }
			}

			private void LoadAlphaJobs(SqlConnection conn)
			{
				 using var cmd = new SqlCommand("SELECT Code, Name FROM Job_Desc ORDER BY Name", conn);
				 using var reader = cmd.ExecuteReader();
				 while(reader.Read())
				 {
						var name = reader["Name"].ToString();
						if(!string.IsNullOrEmpty(name))
						{
							 char first = char.ToUpper(name[0]);
							 if(AlphaJobs.ContainsKey(first))
									AlphaJobs[first].Add(new Job_Desc { Code = reader["Code"].ToString(), Name = name });
						}
				 }
			}

			private void LoadDropdown(SqlConnection conn)
			{
				 using var cmd = new SqlCommand("SELECT DISTINCT Family FROM Job_Desc WHERE Family IS NOT NULL AND Family <> '' ORDER BY Family", conn);
				 using var reader = cmd.ExecuteReader();
				 while(reader.Read())
				 {
						var family = reader[0]?.ToString();
						if(!string.IsNullOrEmpty(family))
							 JobFamilies.Add(family);
				 }
			}
	 }
}