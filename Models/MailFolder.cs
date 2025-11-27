using System;

namespace MailUserFoldersQueryFunctionApp.Models
{
    /// <summary>  
    /// Represents a mail folder entity synchronized from Microsoft Graph.  
    /// </summary>  
    /// <remarks>  
    /// Maps to table <c>mailfolders</c>, storing folder metadata for each organizational user.  
    /// </remarks>  
    public class MailFolder
    {
        /// <summary>Unique identifier for the folder.</summary>  
        public string Id { get; set; } = default!;

        /// <summary>Identifier of the organizational user owning this folder.</summary>  
        public string OrgUserId { get; set; } = default!;

        /// <summary>Display name of the folder (e.g., Inbox, Sent Items).</summary>  
        public string DisplayName { get; set; } = default!;

        /// <summary>Identifier of the parent folder.</summary>  
        public string ParentFolderId { get; set; } = default!;

        /// <summary>Optional path describing the folder hierarchy.</summary>  
        public string? FolderPath { get; set; }

        /// <summary>Date and time the folder record was created.</summary>  
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}