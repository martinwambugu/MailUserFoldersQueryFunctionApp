using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MailUserFoldersQueryFunctionApp.Models;

namespace MailUserFoldersQueryFunctionApp.Interfaces
{
    /// <summary>  
    /// Defines data-access operations for mail folders stored in PostgreSQL.  
    /// </summary>  
    public interface IMailFolderRepository
    {
        /// <summary>  
        /// Retrieves all mail folders for a given organizational user.  
        /// </summary>  
        /// <param name="orgUserId">The unique identifier of the organizational user.</param>  
        /// <param name="cancellationToken">Cancellation token for the operation.</param>  
        /// <returns>A collection of <see cref="MailFolder"/> objects.</returns>  
        Task<IEnumerable<MailFolder>> GetByOrgUserIdAsync(string orgUserId, CancellationToken cancellationToken = default);
    }
}