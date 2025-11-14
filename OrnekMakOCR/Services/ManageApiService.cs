using System.Net.Http.Json;
using System.Text.Json;
using OrnekMakOCR.Models;

namespace OrnekMakOCR.Services;

public class ManageApiService : IManageApiService
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private const long ObjectId = 113;
    private const long FieldGroupId = 233;

    public ManageApiService(string baseUrl = "http://localhost:8888")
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
            var authUrl = $"/api/Authentication/Authenticate?username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&licenseId={Uri.EscapeDataString(licenseId)}";
            
            var response = await _httpClient.GetAsync(authUrl);

            if (response.IsSuccessStatusCode)
            {
                var authResponse = await response.Content.ReadFromJsonAsync<AuthenticationResponse>();
                if (authResponse != null && !string.IsNullOrWhiteSpace(authResponse.AccessToken))
                {
                    Console.WriteLine("✓ Authentication başarılı");
                    return authResponse.AccessToken;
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

    public async Task<bool> CreateRecordAsync(Order order, string authorizationToken)
    {
        try
        {
            var request = new CreateRecordRequest
            {
                ObjectId = ObjectId,
                FieldGroupId = FieldGroupId,
                Fields = MapOrderToFields(order)
            };

            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("Authorization", authorizationToken);

            var response = await _httpClient.PostAsJsonAsync("/api/PropertyCard/CreateRecord", request);

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine($"✓ Kayıt başarıyla oluşturuldu: {order.OrderNumber}");
                var responseContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"API Yanıtı: {responseContent}");
                return true;
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"✗ Kayıt oluşturma hatası: {response.StatusCode}");
                Console.WriteLine($"Hata Detayı: {errorContent}");
                return false;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ API çağrısı hatası: {ex.Message}");
            Console.WriteLine($"Detay: {ex.StackTrace}");
            return false;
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

        // Teslim -> fld004422 (Metin)
        if (!string.IsNullOrWhiteSpace(order.DeliveryDate))
        {
            fields.Add(new PropertyCardFieldsParameters
            {
                Key = "fld004422",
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

        // Hesap Numarası -> fld004421 (Sayısal) - Toplam tutarı buraya koyuyoruz
        if (!string.IsNullOrWhiteSpace(order.TotalAmount))
        {
            // Virgülü kaldır ve sayısal formata çevir
            var amount = order.TotalAmount.Replace(",", "").Replace("$", "").Trim();
            fields.Add(new PropertyCardFieldsParameters
            {
                Key = "fld004421",
                Value = amount
            });
        }

        return fields;
    }
}

