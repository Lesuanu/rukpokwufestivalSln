public class DuplicateApplicationException : Exception
{
    public string Status { get; }
    public string ApplicationId { get; }

    public DuplicateApplicationException(string applicationId, string status)
        : base("You have already submitted a pageant application.")
    {
        ApplicationId = applicationId;
        Status = status;
    }
}
