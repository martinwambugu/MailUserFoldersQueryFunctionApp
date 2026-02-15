namespace MailUserFoldersQueryFunctionApp.Models
{
    /// <summary>
    /// Represents the payload for the GetUserWithMailFolders request.
    /// </summary>
    public class RequestModel
    {
        /// <summary>
        /// Azure AD object ID of the user. Required. Example: "00000000-0000-0000-0000-000000000000".
        /// </summary>
        public string UserId { get; set; } = default!;
    }
}