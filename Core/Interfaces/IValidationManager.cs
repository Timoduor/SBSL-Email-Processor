using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;

namespace SBSL.EmailFilesProcessor.Core.Interfaces;

public interface IValidationManager
{
    Task<ValidationResult> ValidateEmailFile(EmailFile emailFile, CancellationToken cancellationToken = default);
}