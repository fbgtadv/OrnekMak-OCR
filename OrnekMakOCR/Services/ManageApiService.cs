using System.Linq;
using System.Net.Http.Json;
using System.Text.Json;
using System.Data.SqlClient;
using OrnekMakOCR.Models;

namespace OrnekMakOCR.Services;

public class ManageApiService : IManageApiService
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly string _connectionString;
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

        // SQL bağlantı dizesi: öncelik environment variable'da
        _connectionString =
            Environment.GetEnvironmentVariable("MANAGE_DB_CONNECTION_STRING")
            ?? "Server=192.168.2.213;Database=SWManage;User Id=sa;Password=Armada2025;TrustServerCertificate=True;";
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

    private async Task<CreateRecordResponse?> CreateChildRecordAsync(string description, string? itemNumber, string authorizationToken)
    {
        try
        {
            var fields = new List<PropertyCardFieldsParameters>
            {
                // Tanım (description)
                new PropertyCardFieldsParameters
                {
                    Key = "_System_objDescription",
                    Value = description.Trim()
                },
                // Parça Numarası / NBS alanı için random bir numara
                new PropertyCardFieldsParameters
                {
                    Key = "_System_objNBS",
                    Value = Guid.NewGuid().ToString("N") // rastgele benzersiz değer
                }
            };

            if (!string.IsNullOrWhiteSpace(itemNumber))
            {
                fields.Add(new PropertyCardFieldsParameters
                {
                    Key = "fld004452",
                    Value = itemNumber.Trim()
                });
            }

            var request = new CreateRecordRequest
            {
                ObjectId = ChildSearchObjectId, // 112
                FieldGroupId = 230,             // child field group id
                Fields = fields
            };

            Console.WriteLine("\nChild kayıt için CreateRecord çağrılıyor (OBJ112)...");
            var requestJson = JsonSerializer.Serialize(request, new JsonSerializerOptions { WriteIndented = true });
            Console.WriteLine(requestJson);

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", authorizationToken);

            var response = await _httpClient.PostAsJsonAsync("/api/PropertyCard/CreateRecord", request);
            var responseContent = await response.Content.ReadAsStringAsync();

            Console.WriteLine("Child CreateRecord Response:");
            Console.WriteLine(responseContent);

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"✗ Child CreateRecord hatası: {response.StatusCode}");
                return null;
            }

            var createResponse = JsonSerializer.Deserialize<CreateRecordResponse>(responseContent, _jsonOptions);
            if (createResponse?.Success != true)
            {
                Console.WriteLine("✗ Child CreateRecord başarısız. Mesaj: " + createResponse?.Message);
            }

            return createResponse;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ CreateChildRecordAsync hatası: {ex.Message}");
            Console.WriteLine($"Detay: {ex.StackTrace}");
            return null;
        }
    }

    public async Task<ChildRecordInfo?> FindChildRecordByDescriptionAsync(string description, string? itemNumber, string authorizationToken)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            Console.WriteLine("⚠ Ürün açıklaması boş olduğu için ObjectRecordsAdvancedSearch çağrılmadı.");
            return null;
        }

        try
        {
            Console.WriteLine($"\nSQL ile child kayıt aranıyor. Açıklama: '{description.Trim()}'");

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            const string sql = @"
SELECT TOP 1 
    ID AS RecordId, 
    RecordGuid
FROM [SWManage].[dbo].[OBJ112]
WHERE _System_ObjDescription = @description
  AND deleted = 0
  AND IsLatestVersion = 1";

            await using var cmd = new SqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@description", description.Trim());

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var recordId = reader.GetInt64(reader.GetOrdinal("RecordId"));
                var recordGuid = reader.IsDBNull(reader.GetOrdinal("RecordGuid"))
                    ? null
                    : reader.GetGuid(reader.GetOrdinal("RecordGuid")).ToString();

                Console.WriteLine($"✓ Child kayıt bulundu. ObjectId=112, RecordId={recordId}, RecordGuid={recordGuid}");

                return new ChildRecordInfo
                {
                    ObjectId = ChildSearchObjectId,
                    RecordId = recordId,
                    RecordGuid = recordGuid
                };
            }

            Console.WriteLine("⚠ SQL sorgusunda eşleşen child kayıt bulunamadı. Yeni child kayıt oluşturulacak.");

            // Kayıt yoksa, yeni child kayıt oluştur
            var childCreate = await CreateChildRecordAsync(description, itemNumber, authorizationToken);
            if (childCreate == null)
            {
                Console.WriteLine("✗ Yeni child kayıt oluşturulamadı.");
                return null;
            }

            if (!childCreate.RecordId.HasValue)
            {
                Console.WriteLine($"✗ Yeni child kayıt oluşturuldu ama RecordId null! Response: Success={childCreate.Success}, Message={childCreate.Message}");
                Console.WriteLine($"WorkingObjectContext: ObjectId={childCreate.WorkingObjectContext?.ObjectId}, RecordId={childCreate.WorkingObjectContext?.RecordId}");
                return null;
            }

            Console.WriteLine($"✓ Yeni child kayıt oluşturuldu. ObjectId=112, RecordId={childCreate.RecordId}, RecordGuid={childCreate.RecordGuid}");

            return new ChildRecordInfo
            {
                ObjectId = ChildSearchObjectId,
                RecordId = childCreate.RecordId.Value,
                RecordGuid = childCreate.RecordGuid
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ SQL ile child kayıt arama hatası: {ex.Message}");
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

