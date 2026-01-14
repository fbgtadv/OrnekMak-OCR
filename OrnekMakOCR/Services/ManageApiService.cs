using System.Linq;
using System.Net.Http.Json;
using System.Text.Json;
using OrnekMakOCR.Models;

namespace OrnekMakOCR.Services;

public class ManageApiService : IManageApiService
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private const long ParentObjectId = 113;
    private const long FieldGroupId = 233;
    private const long ChildSearchObjectId = 112;
    private const long DefaultBomConfigId = 3;
    private const string DefaultBomViewName = "Basic";

    public ManageApiService(string baseUrl = "http://192.168.2.213:8888")
    {
        _baseUrl = baseUrl;
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(baseUrl)
        };
    }

    public async Task<string?> AuthenticateAsync(string username, string password, string licenseId)
    {
        try
        {
            // POST metodu ile authentication - query string parametreleri
            var authUrl = $"/api/Authentication/Authenticate?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&licenseId={Uri.EscapeDataString(licenseId)}";
            
            // POST request with empty body (query parameters in URL)
            var response = await _httpClient.PostAsync(authUrl, null);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"Authentication response: {responseContent}");
                
                // JSON'u parse et
                var authResponse = System.Text.Json.JsonSerializer.Deserialize<AuthenticationResponse>(
                    responseContent, 
                    new System.Text.Json.JsonSerializerOptions 
                    { 
                        PropertyNameCaseInsensitive = true 
                    });
                
                if (authResponse != null && !string.IsNullOrWhiteSpace(authResponse.AccessToken))
                {
                    Console.WriteLine("✓ Authentication başarılı");
                    return authResponse.AccessToken;
                }
                else
                {
                    Console.WriteLine("⚠ Authentication response parse edilemedi veya access_token boş");
                    Console.WriteLine($"Response içeriği: {responseContent}");
                }
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"✗ Authentication hatası: {response.StatusCode}");
                Console.WriteLine($"Hata Detayı: {errorContent}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Authentication hatası: {ex.Message}");
            Console.WriteLine($"Detay: {ex.StackTrace}");
        }

        return null;
    }

    public async Task<CreateRecordResponse?> CreateRecordAsync(Order order, string authorizationToken)
    {
        try
        {
            var fields = MapOrderToFields(order);
            var request = new CreateRecordRequest
            {
                ObjectId = ParentObjectId,
                FieldGroupId = FieldGroupId,
                Fields = fields
            };

            // Request detaylarını logla
            Console.WriteLine("\n=== API Request Detayları ===");
            Console.WriteLine($"Endpoint: POST {_baseUrl}/api/PropertyCard/CreateRecord");
            Console.WriteLine($"ObjectId: {ParentObjectId}");
            Console.WriteLine($"FieldGroupId: {FieldGroupId}");
            Console.WriteLine($"Authorization Token: {authorizationToken.Substring(0, Math.Min(50, authorizationToken.Length))}...");
            Console.WriteLine("\nGönderilen Fields:");
            foreach (var field in fields)
            {
                Console.WriteLine($"  - {field.Key}: {field.Value}");
            }
            
            // Request JSON'unu göster
            var requestJson = System.Text.Json.JsonSerializer.Serialize(request, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            Console.WriteLine($"\nRequest JSON:\n{requestJson}");
            Console.WriteLine("==============================\n");

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", authorizationToken);

            var response = await _httpClient.PostAsJsonAsync("/api/PropertyCard/CreateRecord", request);

            Console.WriteLine($"\n=== API Response ===");
            Console.WriteLine($"Status Code: {response.StatusCode}");
            
            var responseContent = await response.Content.ReadAsStringAsync();
            
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine($"✓ Kayıt oluşturma isteği başarılı yanıtladı: {order.OrderNumber}");
                Console.WriteLine($"Response Body:\n{responseContent}");
                Console.WriteLine("========================\n");

                var createResponse = JsonSerializer.Deserialize<CreateRecordResponse>(responseContent, _jsonOptions);
                if (createResponse == null)
                {
                    Console.WriteLine("⚠ CreateRecord response parse edilemedi.");
                }

                return createResponse;
            }
            else
            {
                Console.WriteLine($"✗ Kayıt oluşturma hatası: {response.StatusCode}");
                Console.WriteLine($"Response Headers:");
                foreach (var header in response.Headers)
                {
                    Console.WriteLine($"  {header.Key}: {string.Join(", ", header.Value)}");
                }
                Console.WriteLine($"\nError Response Body:\n{responseContent}");
                Console.WriteLine("========================\n");
                return null;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ API çağrısı hatası: {ex.Message}");
            Console.WriteLine($"Detay: {ex.StackTrace}");
            return null;
        }
    }

    private List<PropertyCardFieldsParameters> MapOrderToFields(Order order)
    {
        var fields = new List<PropertyCardFieldsParameters>();

        // Purchase Order No -> fld004423 (Metin)
        if (!string.IsNullOrWhiteSpace(order.OrderNumber))
        {
            fields.Add(new PropertyCardFieldsParameters
            {
                Key = "fld004423",
                Value = order.OrderNumber
            });
        }

        // Müşteri -> fld004448 (Metin) - Artık text alanı
        if (!string.IsNullOrWhiteSpace(order.Customer))
        {
            fields.Add(new PropertyCardFieldsParameters
            {
                Key = "fld004448",
                Value = order.Customer
            });
        }

        // Tarih -> fld004419 (Tarih)
        if (!string.IsNullOrWhiteSpace(order.OrderDate))
        {
            fields.Add(new PropertyCardFieldsParameters
            {
                Key = "fld004419",
                Value = order.OrderDate
            });
        }

        // Teslim -> fld004451 (Metin)
        if (!string.IsNullOrWhiteSpace(order.DeliveryDate))
        {
            fields.Add(new PropertyCardFieldsParameters
            {
                Key = "fld004451",
                Value = order.DeliveryDate
            });
        }

        // Transfer Yöntemi -> fld004420 (Metin) - Ship Via bilgisi (örn: DHL)
        if (!string.IsNullOrWhiteSpace(order.ShipVia))
        {
            fields.Add(new PropertyCardFieldsParameters
            {
                Key = "fld004420",
                Value = order.ShipVia
            });
        }

        // Hesap Numarası / Toplam Tutar -> fld004450 (Sayısal)
        if (!string.IsNullOrWhiteSpace(order.TotalAmount))
        {
            // Virgülü kaldır ve sayısal formata çevir
            var amount = order.TotalAmount.Replace(",", "").Replace("$", "").Trim();
            fields.Add(new PropertyCardFieldsParameters
            {
                Key = "fld004450",
                Value = amount
            });
        }

        return fields;
    }

    public async Task<ChildRecordInfo?> FindChildRecordByDescriptionAsync(string description, string authorizationToken)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            Console.WriteLine("⚠ Ürün açıklaması boş olduğu için ObjectRecordsAdvancedSearch çağrılmadı.");
            return null;
        }

        try
        {
            var fieldsFilter = new[]
            {
                new Dictionary<string, string>
                {
                    { "_System_objDescription", description.Trim() }
                }
            };

            var fieldsJson = Uri.EscapeDataString(JsonSerializer.Serialize(fieldsFilter));
            var url = $"/api/Objects/ObjectRecordsAdvancedSearch?object_id={ChildSearchObjectId}&show_all=true&include_subfolders=true&page_number=1&page_size=1&fields={fieldsJson}";

            Console.WriteLine($"\nObjectRecordsAdvancedSearch çağrılıyor: {url}");

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", authorizationToken);

            var response = await _httpClient.GetAsync(url);
            var responseContent = await response.Content.ReadAsStringAsync();

            Console.WriteLine("ObjectRecordsAdvancedSearch Response:");
            Console.WriteLine(responseContent);

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"✗ ObjectRecordsAdvancedSearch hatası: {response.StatusCode}");
                return null;
            }

            var searchResponse = JsonSerializer.Deserialize<ObjectRecordsSearchResponse>(responseContent, _jsonOptions);
            var record = searchResponse?.Records?.FirstOrDefault();

            if (record == null)
            {
                Console.WriteLine("⚠ Aranan açıklama için kayıt bulunamadı.");
                return null;
            }

            return new ChildRecordInfo
            {
                ObjectId = record.ObjectId,
                RecordId = record.RecordId,
                RecordGuid = record.RecordGuid,
                RecordName = record.RecordName
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ ObjectRecordsAdvancedSearch çağrısı hatası: {ex.Message}");
            Console.WriteLine($"Detay: {ex.StackTrace}");
            return null;
        }
    }

    public async Task<bool> AddItemToBomAsync(AddBomItemRequest request, string authorizationToken)
    {
        try
        {
            if (request.ConfigId == 0)
            {
                request.ConfigId = DefaultBomConfigId;
            }

            if (string.IsNullOrWhiteSpace(request.ViewName))
            {
                request.ViewName = DefaultBomViewName;
            }

            Console.WriteLine("\nBOM AddItemsInBom çağrılıyor:");
            Console.WriteLine(JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true }));

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", authorizationToken);

            var response = await _httpClient.PostAsJsonAsync("/api/BOM/AddItemsInBom", request);
            var responseContent = await response.Content.ReadAsStringAsync();

            Console.WriteLine("AddItemsInBom Response:");
            Console.WriteLine(responseContent);

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("✓ Ürün BOM'a eklendi.");
                return true;
            }

            Console.WriteLine($"✗ AddItemsInBom hatası: {response.StatusCode}");
            return false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ AddItemsInBom çağrısı hatası: {ex.Message}");
            Console.WriteLine($"Detay: {ex.StackTrace}");
            return false;
        }
    }
}

