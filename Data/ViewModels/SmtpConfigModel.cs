namespace SBSL.EmailFilesProcessor.Data.ViewModels;

public class SmtpConfigModel
{
    public string? Name { get; set; }

    public string? EmailAddress { get; set; }

    public string SmtpServer { get; set; }

    public int Port { get; set; }

    public string? UserName { get; set; }

    public string? Password { get; set; }

    public string DefaultRecipients { get; set; }

    public bool UseSsl { get; set; }

    public bool UseDefaultCredentials { get; set; }
}