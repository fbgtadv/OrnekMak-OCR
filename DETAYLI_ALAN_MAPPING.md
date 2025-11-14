# Detaylı Alan Mapping - Hangi Değişkene Hangi Bilgi?

## Örnek PDF: PO MS2563 Coupling shaft list.PDF

---

## OCR'dan Çıkarılan Order Modeli

```csharp
Order {
    OrderNumber = "MS2563"
    OrderDate = "9/29/25"
    Supplier = "Ornek ICDIS VE TIC. LTD. STI Org San Bol Haci Sani Konukoglu Bul No Gaziantep"
    Customer = "MSSServices Inc. P. O. Box 6236 Dalton, GA"
    DeliveryDate = "10/29/25"
    TotalAmount = "535.50"
    Products = [ ... ]
}
```

---

## Alan Mapping Detayları

### 1️⃣ Purchase Order No
- **Order Model Değişkeni**: `Order.OrderNumber`
- **OCR'dan Gelen Değer**: `"MS2563"`
- **Manage API Alan Adı**: Purchase Order No
- **Sistem Adı (Key)**: `fld004409`
- **Alan Türü**: Metin
- **Gönderilen Değer**: `"MS2563"`
- **İşlem**: Direkt yazılır, herhangi bir dönüşüm yok

**Kod Örneği**:
```csharp
fields.Add(new PropertyCardFieldsParameters
{
    Key = "fld004409",
    Value = order.OrderNumber  // "MS2563"
});
```

---

### 2️⃣ Tarih (Order Date)
- **Order Model Değişkeni**: `Order.OrderDate`
- **OCR'dan Gelen Değer**: `"9/29/25"`
- **Manage API Alan Adı**: Tarih
- **Sistem Adı (Key)**: `fld004372`
- **Alan Türü**: Tarih
- **Gönderilen Değer**: `"9/29/25"`
- **İşlem**: Direkt yazılır (API'nin beklediği formata uygun olmalı)

**Kod Örneği**:
```csharp
fields.Add(new PropertyCardFieldsParameters
{
    Key = "fld004372",
    Value = order.OrderDate  // "9/29/25"
});
```

---

### 3️⃣ Teslim (Delivery Date)
- **Order Model Değişkeni**: `Order.DeliveryDate`
- **OCR'dan Gelen Değer**: `"10/29/25"`
- **Manage API Alan Adı**: Teslim
- **Sistem Adı (Key)**: `fld004375`
- **Alan Türü**: Metin
- **Gönderilen Değer**: `"10/29/25"`
- **İşlem**: Direkt yazılır

**Kod Örneği**:
```csharp
fields.Add(new PropertyCardFieldsParameters
{
    Key = "fld004375",
    Value = order.DeliveryDate  // "10/29/25"
});
```

---

### 4️⃣ Transfer Yöntemi (Supplier)
- **Order Model Değişkeni**: `Order.Supplier`
- **OCR'dan Gelen Değer**: `"Ornek ICDIS VE TIC. LTD. STI Org San Bol Haci Sani Konukoglu Bul No Gaziantep"`
- **Manage API Alan Adı**: Transfer Yöntemi
- **Sistem Adı (Key)**: `fld004373`
- **Alan Türü**: Metin
- **Gönderilen Değer**: `"Ornek ICDIS VE TIC. LTD. STI Org San Bol Haci Sani Konukoglu Bul No Gaziantep"`
- **İşlem**: Direkt yazılır (Tedarikçi bilgisi Transfer Yöntemi alanına yazılıyor)

**Kod Örneği**:
```csharp
fields.Add(new PropertyCardFieldsParameters
{
    Key = "fld004373",
    Value = order.Supplier  // "Ornek ICDIS VE TIC. LTD. STI..."
});
```

---

### 5️⃣ Hesap Numarası (Total Amount)
- **Order Model Değişkeni**: `Order.TotalAmount`
- **OCR'dan Gelen Değer**: `"535.50"` veya `"$1,390.00"` gibi formatlarda olabilir
- **Manage API Alan Adı**: Hesap Numarası
- **Sistem Adı (Key)**: `fld004374`
- **Alan Türü**: Sayısal
- **Gönderilen Değer**: `"535.50"` (virgül ve $ işareti temizlenmiş)
- **İşlem**: 
  - Virgül (`,`) kaldırılır
  - Dolar işareti (`$`) kaldırılır
  - Trim yapılır
  - Örnek: `"$1,390.00"` → `"1390.00"`

**Kod Örneği**:
```csharp
var amount = order.TotalAmount.Replace(",", "").Replace("$", "").Trim();
fields.Add(new PropertyCardFieldsParameters
{
    Key = "fld004374",
    Value = amount  // "535.50" veya "1390.00"
});
```

---

### 6️⃣ Müşteri (Customer) ⚠️
- **Order Model Değişkeni**: `Order.Customer`
- **OCR'dan Gelen Değer**: `"MSSServices Inc. P. O. Box 6236 Dalton, GA"`
- **Manage API Alan Adı**: Müşteri
- **Sistem Adı (Key)**: `fld004371`
- **Alan Türü**: Nesne Tipi (ObjectType) - **AMA ŞİMDİLİK TEXT OLARAK DENİYORUZ**
- **Gönderilen Değer**: `"MSSServices Inc. P. O. Box 6236 Dalton, GA"` (şimdilik text)
- **İşlem**: Direkt yazılır (test için - normalde ObjectType için `"object_id,record_guid"` formatı gerekli)

**Kod Örneği**:
```csharp
fields.Add(new PropertyCardFieldsParameters
{
    Key = "fld004371",
    Value = order.Customer  // "MSSServices Inc. P. O. Box 6236 Dalton, GA" (şimdilik text)
});
```

**Not**: Bu alan normalde ObjectType olduğu için `"123,guid-abc123"` formatında olmalı, ama şimdilik text olarak deniyoruz.

---

## Tam Request Örneği

```json
{
  "object_id": 110,
  "field_group_id": 224,
  "fields": [
    {
      "key": "fld004409",
      "value": "MS2563"
    },
    {
      "key": "fld004372",
      "value": "9/29/25"
    },
    {
      "key": "fld004375",
      "value": "10/29/25"
    },
    {
      "key": "fld004373",
      "value": "Ornek ICDIS VE TIC. LTD. STI Org San Bol Haci Sani Konukoglu Bul No Gaziantep"
    },
    {
      "key": "fld004374",
      "value": "535.50"
    },
    {
      "key": "fld004371",
      "value": "MSSServices Inc. P. O. Box 6236 Dalton, GA"
    }
  ]
}
```

---

## Özet Tablo

| # | Order Model Değişkeni | OCR Değeri | Manage API Alanı | Key | Tür | Gönderilen Değer |
|---|----------------------|------------|------------------|-----|-----|------------------|
| 1 | `Order.OrderNumber` | `"MS2563"` | Purchase Order No | `fld004409` | Metin | `"MS2563"` |
| 2 | `Order.OrderDate` | `"9/29/25"` | Tarih | `fld004372` | Tarih | `"9/29/25"` |
| 3 | `Order.DeliveryDate` | `"10/29/25"` | Teslim | `fld004375` | Metin | `"10/29/25"` |
| 4 | `Order.Supplier` | `"Ornek ICDIS..."` | Transfer Yöntemi | `fld004373` | Metin | `"Ornek ICDIS..."` |
| 5 | `Order.TotalAmount` | `"535.50"` | Hesap Numarası | `fld004374` | Sayısal | `"535.50"` (temizlenmiş) |
| 6 | `Order.Customer` | `"MSSServices..."` | Müşteri | `fld004371` | ObjectType* | `"MSSServices..."` (text) |

*Şimdilik text olarak gönderiliyor (test için)

---

## Kod İçinde Kullanım

```csharp
// ManageApiService.cs - MapOrderToFields metodu

private List<PropertyCardFieldsParameters> MapOrderToFields(Order order)
{
    var fields = new List<PropertyCardFieldsParameters>();

    // 1. Purchase Order No
    if (!string.IsNullOrWhiteSpace(order.OrderNumber))
    {
        fields.Add(new PropertyCardFieldsParameters
        {
            Key = "fld004409",
            Value = order.OrderNumber  // "MS2563"
        });
    }

    // 2. Tarih
    if (!string.IsNullOrWhiteSpace(order.OrderDate))
    {
        fields.Add(new PropertyCardFieldsParameters
        {
            Key = "fld004372",
            Value = order.OrderDate  // "9/29/25"
        });
    }

    // 3. Teslim
    if (!string.IsNullOrWhiteSpace(order.DeliveryDate))
    {
        fields.Add(new PropertyCardFieldsParameters
        {
            Key = "fld004375",
            Value = order.DeliveryDate  // "10/29/25"
        });
    }

    // 4. Transfer Yöntemi (Supplier)
    if (!string.IsNullOrWhiteSpace(order.Supplier))
    {
        fields.Add(new PropertyCardFieldsParameters
        {
            Key = "fld004373",
            Value = order.Supplier  // "Ornek ICDIS..."
        });
    }

    // 5. Hesap Numarası (TotalAmount)
    if (!string.IsNullOrWhiteSpace(order.TotalAmount))
    {
        var amount = order.TotalAmount.Replace(",", "").Replace("$", "").Trim();
        fields.Add(new PropertyCardFieldsParameters
        {
            Key = "fld004374",
            Value = amount  // "535.50"
        });
    }

    // 6. Müşteri (Customer) - Şimdilik text olarak
    if (!string.IsNullOrWhiteSpace(order.Customer))
    {
        fields.Add(new PropertyCardFieldsParameters
        {
            Key = "fld004371",
            Value = order.Customer  // "MSSServices Inc. P. O. Box 6236 Dalton, GA"
        });
    }

    return fields;
}
```

