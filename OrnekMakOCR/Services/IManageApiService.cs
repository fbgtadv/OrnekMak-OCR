using OrnekMakOCR.Models;

namespace OrnekMakOCR.Services;

public interface IManageApiService
{
    Task<string?> AuthenticateAsync(string username, string password, string licenseId);
    Task<CreateRecordResponse?> CreateRecordAsync(Order order, string authorizationToken);
    Task<ChildRecordInfo?> FindChildRecordByDescriptionAsync(string description, string? itemNumber, string authorizationToken);
    Task<bool> AddItemToBomAsync(AddBomItemRequest request, string authorizationToken);
}

