namespace JobDesc.Models
{
	 public class Job_Desc
	 {

			/// <summary>
			/// Data model representing a Job Description record, mapped directly to the dbo.Job_Desc SQL table.
			/// </summary>
			// --- Core Identity and Workday Fields ---
			public int Id { get; set; }
			public bool Is_Job_Public { get; set; } = true;

			// --- Dates ---
			public DateTime? Effective_Date { get; set; }
			public DateTime? Created_Date { get; set; }
			public DateTime? Rev_Date { get; set; }

			// --- Descriptive Fields ---
			public string? Name { get; set; }
			public string? Code { get; set; }
			public string? Title { get; set; }
			public string? Family { get; set; }
			public string? Profile { get; set; } // Matches the Profile column
			public string? Summary { get; set; }
			public string? Description { get; set; }
			public string? Add_Desc { get; set; } // New nullable column

			// --- Union Fields ---
			public string? Union_Member { get; set; }
			public string? Unions { get; set; } // New nullable column

			// --- Compensation Fields ---
			public string? Pay_Rate_Type { get; set; }

			//(Low, Avg, High) _Pay_Amount may be empty fields 
			// requiring calculation based upon Pay_Range_ (Min, Mid, Max) 
			// utilizing Pay_Rate_Type to multiply or divide for the calculation 
			public decimal? Low_Pay_Amount { get; set; }
			public decimal? Avg_Pay_Amount { get; set; }
			public decimal? High_Pay_Amount { get; set; }
			public string? Comp_Grd_Prof { get; set; }
			public string? Comp_Grade { get; set; }
			public string? Comp_Pay_Rng { get; set; } // The raw string range

			// These pay fields always have a decimal value 
			// It may be Hourly or Salary depending on Pay_Rate_Type 
			public decimal? Pay_Range_Min { get; set; }
			public decimal? Pay_Range_Mid { get; set; }
			public decimal? Pay_Range_Max { get; set; }
			public decimal? Segment_1 { get; set; }
			public decimal? Segment_3 { get; set; }
			public decimal? Segment_4 { get; set; }

			public string? RawXmlSnippet { get; set; }
			public string? FullRawDescription { get; set; }
			public string? FullHtmlOutput { get; set; }
	 }
}

