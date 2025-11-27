using System;

namespace MailUserFoldersQueryFunctionApp.Models
{
    /// <summary>  
    /// Represents an organizational user entity stored in PostgreSQL.  
    /// </summary>  
    /// <remarks>  
    /// Maps to table <c>orguser</c>, which tracks Azure AD users and journaling activation status.  
    /// </remarks>  
    public class OrgUser
    {
        /// <summary>Unique identifier for the organizational user.</summary>  
        public string Id { get; set; } = default!;

        /// <summary>User principal name (UPN), typically the email address.</summary>  
        public string UserPrincipalName { get; set; } = default!;

        /// <summary>Display name of the user.</summary>  
        public string DisplayName { get; set; } = default!;

        /// <summary>Primary email address of the user.</summary>  
        public string Mail { get; set; } = default!;

        /// <summary>User’s job title.</summary>  
        public string? JobTitle { get; set; }

        /// <summary>User’s department name.</summary>  
        public string? Department { get; set; }

        /// <summary>User’s mobile phone number.</summary>  
        public string? MobilePhone { get; set; }

        /// <summary>Date and time the record was created.</summary>  
        public DateTime CreatedAt { get; set; }

        /// <summary>Indicates whether journaling is activated for this user.</summary>  
        public bool IsJournalingActivated { get; set; }
    }
}