using System.Security.Cryptography;
using System.Text;
using FarmAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace FarmAPI.Utils
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class ApiKeyAuthAttribute : Attribute, IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var settings = context.HttpContext.RequestServices
                .GetRequiredService<IOptionsMonitor<PublicApiSettings>>()
                .CurrentValue;

            var headerName = string.IsNullOrWhiteSpace(settings.HeaderName)
                ? "X-API-Key"
                : settings.HeaderName;

            var activeKeys = settings.ApiKeys
                .Where(k => k.IsActive && !string.IsNullOrWhiteSpace(k.Key))
                .ToList();

            if (activeKeys.Count == 0)
            {
                context.Result = new ObjectResult(new ProblemDetails
                {
                    Title = "API key authentication is not configured",
                    Detail = "No active B2B API keys are configured on the server.",
                    Status = StatusCodes.Status503ServiceUnavailable,
                    Instance = context.HttpContext.Request.Path
                })
                {
                    StatusCode = StatusCodes.Status503ServiceUnavailable
                };
                return;
            }

            if (!context.HttpContext.Request.Headers.TryGetValue(headerName, out var providedKeyValues) ||
                string.IsNullOrWhiteSpace(providedKeyValues.FirstOrDefault()))
            {
                context.Result = new UnauthorizedObjectResult(new ProblemDetails
                {
                    Title = "Missing API Key",
                    Detail = $"Provide a valid API key in the '{headerName}' request header.",
                    Status = StatusCodes.Status401Unauthorized,
                    Instance = context.HttpContext.Request.Path
                });
                return;
            }

            var providedKey = providedKeyValues.First()!.Trim();
            var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedKey));

            ApiKeyClient? matchedClient = null;
            foreach (var candidate in activeKeys)
            {
                var candidateHash = SHA256.HashData(Encoding.UTF8.GetBytes(candidate.Key));
                if (CryptographicOperations.FixedTimeEquals(providedHash, candidateHash))
                {
                    matchedClient = candidate;
                    break;
                }
            }

            if (matchedClient is null)
            {
                context.Result = new UnauthorizedObjectResult(new ProblemDetails
                {
                    Title = "Invalid API Key",
                    Detail = "The provided API key is invalid or inactive.",
                    Status = StatusCodes.Status401Unauthorized,
                    Instance = context.HttpContext.Request.Path
                });
                return;
            }

            context.HttpContext.Items["ApiKeyClient"] = matchedClient.Name;
            await next();
        }
    }
}
