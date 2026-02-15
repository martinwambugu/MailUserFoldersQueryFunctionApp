using System.Threading;
using System.Threading.Tasks;
using MailUserFoldersQueryFunctionApp.Models;

namespace MailUserFoldersQueryFunctionApp.Interfaces
{
    /// <summary>  
    /// Defines operations for accessing organizational user data in PostgreSQL.  
    /// </summary>  
    public interface IOrgUserRepository
    {
        /// <summary>  
        /// Retrieves a user record by its unique identifier.  
        /// </summary>  
        /// <param name="userId">The unique identifier of the user.</param>  
        /// <param name="cancellationToken">Cancellation token for the operation.</param>  
        /// <returns>An <see cref="OrgUser"/> object if found; otherwise null.</returns>  
        Task<OrgUser?> GetByIdAsync(string userId, CancellationToken cancellationToken = default);
    }
}