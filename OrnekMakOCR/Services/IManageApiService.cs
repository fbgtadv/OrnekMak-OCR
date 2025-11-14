using OrnekMakOCR.Models;

namespace OrnekMakOCR.Services;

public interface IManageApiService
{
    Task<string?> AuthenticateAsync(string username, string password, string licenseId);
    Task<bool> CreateRecordAsync(Order order, string authorizationToken);
}

