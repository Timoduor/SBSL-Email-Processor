using ExcelDataReader;
using Microsoft.Extensions.Logging;
using Microsoft.VisualBasic.FileIO;
using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;
using System.Data;


namespace SBSL.EmailFilesProcessor.Core;

public class ValidationManager : IValidationManager
{
    private readonly ILogger<ValidationManager> _logger;

    public ValidationManager(ILogger<ValidationManager> logger)
    {
        _logger = logger;
    }

    // Required headers (all must match)
    private static readonly List<string> RequiredHeaders = new()
    {
        "INVOICE NO",
        "INVOICE DATE",
        "PATIENT NAME",
        "SCHEME NAME",
        "INVOICE AMOUNT"
    };

    // Header synonyms (map variations to canonical header)
    private static readonly Dictionary<string, string> HeaderSynonyms = new(StringComparer.OrdinalIgnoreCase)
    {
        { "INVOICE NO", "INVOICE NO" },
        { "INVOICE NUMBER", "INVOICE NO" },
        { "NUMBER", "INVOICE NO" },

        { "INVOICE DATE", "INVOICE DATE" },
        { "DATE", "INVOICE DATE" },

        { "PATIENT NAME", "PATIENT NAME" },
        { "MEMBER NO", "PATIENT NAME" },

        { "SCHEME NAME", "SCHEME NAME" },
        { "DESCRIPTION", "SCHEME NAME" },

        { "INVOICE AMOUNT", "INVOICE AMOUNT" },
        { "AMOUNT", "INVOICE AMOUNT" },
        { "DEBIT", "INVOICE AMOUNT" }
    };

    private static string Normalize(string input) =>
        input?.Trim().Replace(" ", "", StringComparison.OrdinalIgnoreCase).ToUpperInvariant() ?? string.Empty;



    public Task<ValidationResult> ValidateEmailFile(EmailFile emailFile, CancellationToken cancellationToken = default)
    {
        ValidationResult result = new() { IsValid = true, Errors = new List<string>() };

        if (emailFile.Content == null || emailFile.Content.Length == 0)
        {
            result.IsValid = false;
            result.Errors.Add("File content is empty.");
            return Task.FromResult(result);
        }

        string fileName = emailFile.FileName ?? "";
        string ext = Path.GetExtension(fileName).ToLowerInvariant();

        if (ext == ".csv")
        {
            using MemoryStream ms = new(emailFile.Content);
            using StreamReader sr = new(ms);
            using TextFieldParser parser = new(sr) { TextFieldType = FieldType.Delimited };
            parser.SetDelimiters(",");

            if (!parser.EndOfData)
            {
                string[] headers = parser.ReadFields()!;
                var columnMap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var col in headers)
                {
                    if (HeaderSynonyms.TryGetValue(col.Trim(), out var canonical))
                        columnMap.Add(canonical);
                }

                var missing = RequiredHeaders.Where(r => !columnMap.Contains(r)).ToList();
                if (missing.Count == 0)
                {
                    
                }
                else
                {
                    
                    result.IsValid = false;
                    result.Errors.Add($"CSV missing headers: {string.Join(", ", missing)}");
                }
            }
            else
            {
                result.IsValid = false;
                result.Errors.Add("CSV file is empty.");
            }

            return Task.FromResult(result);
        }

        // ---- Excel handling (first sheet only) ----
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

        using MemoryStream stream = new(emailFile.Content);
        IExcelDataReader reader;
        try
        {
            reader = ExcelReaderFactory.CreateReader(stream);
        }
        catch (Exception ex)
        {
            result.IsValid = false;
            result.Errors.Add($"Invalid or unsupported file: {ex.Message}");
           
            return Task.FromResult(result);
        }

        using (reader)
        {
            var config = new ExcelDataSetConfiguration
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = true }
            };
            var dataSet = reader.AsDataSet(config);

            if (dataSet.Tables.Count == 0)
            {
                result.IsValid = false;
                result.Errors.Add("No sheets or tables found in the file.");
                return Task.FromResult(result);
            }

            var firstSheet = dataSet.Tables[0]; // ✅ only process first sheet

            if (firstSheet.Rows.Count == 0)
            {
                result.IsValid = false;
                result.Errors.Add("First sheet is empty.");
                return Task.FromResult(result);
            }


            var columnMap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataColumn col in firstSheet.Columns)
            {
                if (HeaderSynonyms.TryGetValue(col.ColumnName.Trim(), out var canonical))
                {
                    columnMap.Add(canonical);
                   
                }
            }

            var missing = RequiredHeaders.Where(r => !columnMap.Contains(r)).ToList();
            if (missing.Count == 0)
            {
                
            }
            else
            {
                result.IsValid = false;
                result.Errors.Add($"First sheet '{firstSheet.TableName}' missing headers: {string.Join(", ", missing)}");
            }
        }

        // ✅ method ends here cleanly
        return Task.FromResult(result);
        }
    }