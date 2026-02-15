using System.Collections.Generic;

namespace MailUserFoldersQueryFunctionApp.DTOs
{
    // ✅ Add response DTOs for better OpenAPI documentation  
    public class UserWithMailFoldersResponse
    {
        public string Id { get; set; } = default!;
        public string UserPrincipalName { get; set; } = default!;
        public string DisplayName { get; set; } = default!;
        public string Mail { get; set; } = default!;
        public string? JobTitle { get; set; }
        public string? Department { get; set; }
        public bool IsJournalingActivated { get; set; }
        public List<MailFolderDto> MailFolders { get; set; } = new();
    }

    public class MailFolderDto
    {
        public string Id { get; set; } = default!;
        public string DisplayName { get; set; } = default!;
        public string ParentFolderId { get; set; } = default!;
        public string? FolderPath { get; set; }
    }

    public class ErrorResponse
    {
        public string Error { get; set; } = default!;
    }
}
