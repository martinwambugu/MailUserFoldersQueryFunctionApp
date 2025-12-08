using MailUserFoldersQueryFunctionApp.Infrastructure;
using MailUserFoldersQueryFunctionApp.Interfaces;
using MailUserFoldersQueryFunctionApp.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Attributes;
using Microsoft.Azure.WebJobs.Extensions.OpenApi.Core.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Models;
using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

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
            _orgUserRepo = orgUserRepo;
            _mailFolderRepo = mailFolderRepo;
        }

        /// <summary>  
        /// HTTP-triggered function that retrieves a user and their mail folders.  
        /// </summary>  
        /// <param name="req">HTTP request containing userId in JSON body.</param>  
        /// <returns>User details with associated mail folders.</returns>  
        [Function("GetUserWithMailFolders")]
        [OpenApiOperation(operationId: "GetUserWithMailFolders",tags: new[] { "Users" },Summary = "Get user details with associated mail folders.",
            Description = "Returns a user record and its mail folders from PostgreSQL.")]
        [OpenApiSecurity("ApiKeyAuth",SecuritySchemeType.ApiKey,Name = "x-api-key",In = OpenApiSecurityLocationType.Header)]
        [OpenApiRequestBody("application/json",typeof(RequestModel),Description = "Request body containing 'userId' property.")]
        [OpenApiResponseWithBody(HttpStatusCode.OK,"application/json",typeof(object),Description = "User details with mail folders.")]
        [OpenApiResponseWithBody(HttpStatusCode.BadRequest,"application/json",typeof(object),Description = "Invalid request.")]
        [OpenApiResponseWithBody(HttpStatusCode.NotFound,"application/json",typeof(object),Description = "User not found.")]
        [OpenApiResponseWithBody(HttpStatusCode.InternalServerError,"application/json",typeof(object),Description = "Internal server error.")]
        public async Task<HttpResponseData> RunAsync([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequestData req)
        {
            LogStart(nameof(GetUserWithMailFoldersFunction));

            try
            {
                var request = await req.ReadFromJsonAsync<RequestModel>();

                if (request == null || string.IsNullOrEmpty(request.UserId))
                    return await BadRequest(req, "Missing required property: UserId");

                var user = await _orgUserRepo.GetByIdAsync(request.UserId);

                if (user == null)
                    return await NotFound(req, $"User {request.UserId} not found.");

                var folders = await _mailFolderRepo.GetByOrgUserIdAsync(user.Id);

                var responseData = new
                {
                    user.Id,
                    user.UserPrincipalName,
                    user.DisplayName,
                    user.Mail,
                    MailFolders = folders.Select(f => new
                    {
                        f.Id,
                        f.DisplayName,
                        f.ParentFolderId
                    })
                };

                var response = req.CreateResponse(HttpStatusCode.OK);
                await response.WriteAsJsonAsync(responseData);

                LogEnd(nameof(GetUserWithMailFoldersFunction),
                    new { UserId = user.Id, FolderCount = folders.Count() });

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error in {Function}",
                    nameof(GetUserWithMailFoldersFunction));
                _telemetry.TrackException(ex);
                return await InternalServerError(req, "An unexpected error occurred.");
            }
        }
    }
}