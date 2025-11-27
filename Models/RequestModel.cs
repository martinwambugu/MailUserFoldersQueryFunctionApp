namespace MailUserFoldersQueryFunctionApp.Models
{
    /// <summary>  
    /// Represents the payload for the GetUserWithMailFolders request.  
    /// </summary>  
    public class RequestModel
    {
        /// <summary>The unique user identifier for which data should be retrieved.</summary>  
        public string UserId { get; set; } = default!;
    }
}