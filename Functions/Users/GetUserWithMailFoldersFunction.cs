using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using MailUserFoldersQueryFunctionApp.DTOs;
using MailUserFoldersQueryFunctionApp.Infrastructure;
using MailUserFoldersQueryFunctionApp.Interfaces;
using MailUserFoldersQueryFunctionApp.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Attributes;
using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Models;

namespace MailUserFoldersQueryFunctionApp.Functions.Users
{
    /// <summary>  
    /// Retrieves a user and their associated mail folders from PostgreSQL.  
    /// </summary>  
    public class GetUserWithMailFoldersFunction : BaseFunction
    {
        private readonly IOrgUserRepository _orgUserRepo;
        private readonly IMailFolderRepository _mailFolderRepo;

        public GetUserWithMailFoldersFunction(
            IOrgUserRepository orgUserRepo,
            IMailFolderRepository mailFolderRepo,
            ILogger<GetUserWithMailFoldersFunction> logger,
            ICustomTelemetry telemetry)
            : base(logger, telemetry)
        {
            _orgUserRepo = orgUserRepo ?? throw new ArgumentNullException(nameof(orgUserRepo));
            _mailFolderRepo = mailFolderRepo ?? throw new ArgumentNullException(nameof(mailFolderRepo));
        }

        /// <summary>  
        /// HTTP-triggered function that retrieves a user and their mail folders.  
        /// </summary>  
        /// <param name="req">HTTP request containing userId in JSON body.</param>  
        /// <param name="cancellationToken">Cancellation token for graceful shutdown.</param>  
        /// <returns>User details with associated mail folders.</returns>  
        [Function("GetUserWithMailFolders")]
        [OpenApiOperation(
            operationId: "GetUserWithMailFolders",
            tags: new[] { "Users" },
            Summary = "Get user details with associated mail folders.",
            Description = "Returns a user record and its mail folders from PostgreSQL.")]
        [OpenApiSecurity(
            "ApiKeyAuth",
            SecuritySchemeType.ApiKey,
            Name = "x-api-key",
            In = OpenApiSecurityLocationType.Header)]
        [OpenApiRequestBody(
            "application/json",
            typeof(RequestModel),
            Description = "Request body containing 'userId' (Azure AD object ID). Example: {\"userId\": \"00000000-0000-0000-0000-000000000000\"}",
            Required = true)]
        [OpenApiResponseWithBody(
            HttpStatusCode.OK,
            "application/json",
            typeof(UserWithMailFoldersResponse),
            Description = "User details with mail folders.")]
        [OpenApiResponseWithBody(
            HttpStatusCode.BadRequest,
            "application/json",
            typeof(ErrorResponse),
            Description = "Invalid request - missing or empty userId.")]
        [OpenApiResponseWithBody(
            HttpStatusCode.Unauthorized,
            "application/json",
            typeof(ErrorResponse),
            Description = "Invalid or missing API key or JWT token.")]
        [OpenApiResponseWithBody(
            HttpStatusCode.NotFound,
            "application/json",
            typeof(ErrorResponse),
            Description = "User not found.")]
        [OpenApiResponseWithBody(
            HttpStatusCode.InternalServerError,
            "application/json",
            typeof(ErrorResponse),
            Description = "Internal server error.")]
        public async Task<HttpResponseData> RunAsync(
            [HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req,
            CancellationToken cancellationToken) // ✅ Add cancellation token  
        {
            LogStart(nameof(GetUserWithMailFoldersFunction));

            try
            {
                // ✅ Validate request body  
                var request = await req.ReadFromJsonAsync<RequestModel>(cancellationToken);

                if (request == null || string.IsNullOrWhiteSpace(request.UserId))
                {
                    _logger.LogWarning("⚠️ Invalid request: missing or empty userId");
                    return await BadRequest(req, "Missing required property: userId");
                }

                // ✅ Fetch user with cancellation token  
                var user = await _orgUserRepo.GetByIdAsync(request.UserId, cancellationToken);

                if (user == null)
                {
                    _logger.LogWarning("⚠️ User {UserId} not found", request.UserId);
                    return await NotFound(req, $"User {request.UserId} not found.");
                }

                // ✅ Fetch folders with cancellation token  
                var folders = await _mailFolderRepo.GetByOrgUserIdAsync(user.Id, cancellationToken);
                var folderList = folders.ToList();

                var responseData = new UserWithMailFoldersResponse
                {
                    Id = user.Id,
                    UserPrincipalName = user.UserPrincipalName,
                    DisplayName = user.DisplayName,
                    Mail = user.Mail,
                    JobTitle = user.JobTitle,
                    Department = user.Department,
                    IsJournalingActivated = user.IsJournalingActivated,
                    MailFolders = folderList.Select(f => new MailFolderDto
                    {
                        Id = f.Id,
                        DisplayName = f.DisplayName,
                        ParentFolderId = f.ParentFolderId,
                        FolderPath = f.FolderPath
                    }).ToList()
                };

                var response = req.CreateResponse(HttpStatusCode.OK);
                await response.WriteAsJsonAsync(responseData, cancellationToken);

                LogEnd(nameof(GetUserWithMailFoldersFunction), new
                {
                    UserId = user.Id,
                    FolderCount = folderList.Count
                });

                return response;
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("⚠️ Request cancelled");
                return await BadRequest(req, "Request was cancelled");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Unhandled error in {Function}", nameof(GetUserWithMailFoldersFunction));
                _telemetry.TrackException(ex);
                return await InternalServerError(req, "An unexpected error occurred.");
            }
        }
    }
}