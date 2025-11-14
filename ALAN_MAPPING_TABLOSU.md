# PDF'den Manage API'ye Alan Mapping Tablosu

## Örnek PDF: PO MS2563 Coupling shaft list.PDF

### OCR'dan Çıkarılan Bilgiler

```json
{
  "OrderNumber": "MS2563",
  "OrderDate": "9/29/25",
  "Supplier": "Ornek ICDIS VE TIC. LTD. STI Org San Bol Haci Sani Konukoglu Bul No Gaziantep",
  "Customer": "MSSServices Inc. P. O. Box 6236 Dalton, GA",
  "DeliveryDate": "10/29/25",
  "TotalAmount": "535.50",
  "Products": [
    {
      "ItemNumber": "6072-09-01-033",
      "Description": "Coupling shsft",
      "Quantity": "3.00",
      "UnitPrice": "166.00",
      "TotalPrice": "498.00"
    },
    {
      "ItemNumber": "6072-08-01-253",
      "Description": "b OLT",
      "Quantity": "25.00",
      "UnitPrice": "0.80",
      "TotalPrice": "20.00"
    },
    {
      "ItemNumber": "6072-09-01-252",
      "Description": "Washers",
      "Quantity": "25.00",
      "UnitPrice": "0.70",
      "TotalPrice": "17.50"
    }
  ]
}
```

---

## Alan Mapping Tablosu

| # | OCR'dan Gelen Bilgi | Manage API Alanı | Sistem Adı | Tür | Değer Örneği | Notlar |
|---|---------------------|------------------|------------|-----|--------------|--------|
| 1 | **OrderNumber** | Purchase Order No | `fld004409` | Metin | `"MS2563"` | ✅ Direkt yazılabilir |
| 2 | **OrderDate** | Tarih | `fld004372` | Tarih | `"9/29/25"` | ✅ Tarih formatı (API'nin beklediği formata dönüştürülebilir) |
| 3 | **DeliveryDate** | Teslim | `fld004375` | Metin | `"10/29/25"` | ✅ Direkt yazılabilir |
| 4 | **Supplier** | Transfer Yöntemi | `fld004373` | Metin | `"Ornek ICDIS VE TIC. LTD. STI..."` | ✅ Direkt yazılabilir |
| 5 | **TotalAmount** | Hesap Numarası | `fld004374` | Sayısal | `"535.50"` | ✅ Virgül ve $ işareti temizlenerek yazılır |
| 6 | **Customer** | Müşteri | `fld004371` | **Nesne Tipi** | `"object_id,record_guid"` | ⚠️ **ObjectType field - Özel format gerekli** |

---

## Detaylı Açıklamalar

### ✅ Basit Alanlar (Direkt Yazılabilir)

#### 1. Purchase Order No (fld004409)
- **Kaynak**: `Order.OrderNumber`
- **Değer**: `"MS2563"`
- **Format**: Metin - Direkt yazılabilir
- **Örnek Request**:
```json
{
  "key": "fld004409",
  "value": "MS2563"
}
```

#### 2. Tarih (fld004372)
- **Kaynak**: `Order.OrderDate`
- **Değer**: `"9/29/25"`
- **Format**: Tarih - API'nin beklediği formata dönüştürülebilir (örn: "2025-09-29" veya "9/29/25")
- **Örnek Request**:
```json
{
  "key": "fld004372",
  "value": "9/29/25"
}
```

#### 3. Teslim (fld004375)
- **Kaynak**: `Order.DeliveryDate`
- **Değer**: `"10/29/25"`
- **Format**: Metin - Direkt yazılabilir
- **Örnek Request**:
```json
{
  "key": "fld004375",
  "value": "10/29/25"
}
```

#### 4. Transfer Yöntemi (fld004373)
- **Kaynak**: `Order.Supplier`
- **Değer**: `"Ornek ICDIS VE TIC. LTD. STI Org San Bol Haci Sani Konukoglu Bul No Gaziantep"`
- **Format**: Metin - Direkt yazılabilir
- **Örnek Request**:
```json
{
  "key": "fld004373",
  "value": "Ornek ICDIS VE TIC. LTD. STI Org San Bol Haci Sani Konukoglu Bul No Gaziantep"
}
```

#### 5. Hesap Numarası (fld004374)
- **Kaynak**: `Order.TotalAmount`
- **Değer**: `"535.50"` (virgül ve $ işareti temizlenmiş)
- **Format**: Sayısal - Virgül ve $ işareti temizlenerek yazılır
- **İşlem**: `"$1,390.00"` → `"1390.00"`
- **Örnek Request**:
```json
{
  "key": "fld004374",
  "value": "535.50"
}
```

---

### ⚠️ Özel Alan: Müşteri (fld004371) - ObjectType Field

#### Problem
- **Alan Türü**: Nesne Tipi (ObjectType)
- **Kaynak**: `Order.Customer`
- **OCR Değeri**: `"MSSServices Inc. P. O. Box 6236 Dalton, GA"`
- **Gerekli Format**: `"object_id,record_guid"` (örnek: `"123,guid-abc123"`)

#### Çözüm Gereksinimleri

**Seçenek 1: Müşteri Adından Object ID ve GUID Bulma**
1. Manage API'den müşteri listesini çek (`/api/Objects/ObjectFieldGroups` veya benzeri endpoint)
2. Müşteri adına göre arama yap
3. `object_id` ve `record_guid` değerlerini al
4. Format: `"{object_id},{record_guid}"`

**Seçenek 2: Müşteri Adını ID'ye Çeviren Lookup Tablosu**
- Önceden tanımlı bir mapping tablosu kullan
- Örnek:
  - `"MSSServices Inc. P. O. Box 6236 Dalton, GA"` → `"123,guid-abc123"`
  - `"Diğer Müşteri"` → `"456,guid-def456"`

**Seçenek 3: Müşteri Adı Eşleşmezse Yeni Müşteri Oluştur**
1. Müşteri adına göre arama yap
2. Bulunamazsa yeni müşteri kaydı oluştur
3. Oluşturulan kaydın `object_id` ve `record_guid` değerlerini al
4. Format: `"{object_id},{record_guid}"`

#### Örnek Request (ObjectType için)
```json
{
  "key": "fld004371",
  "value": "123,guid-abc123"
}
```

**Not**: Şu anda kodda müşteri adı direkt gönderiliyor, bu ObjectType field için çalışmayacaktır. Müşteri adından `object_id` ve `record_guid` bulma mekanizması eklenmelidir.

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
      "value": "123,guid-abc123"
    }
  ]
}
```

---

## Ürünler (Items) - Henüz İşlenmiyor

Ürünler için ayrı bir endpoint kullanılacak. Şu anda sadece ana kayıt (Purchase Order) oluşturuluyor.

**Ürün Bilgileri** (gelecekte işlenecek):
- ItemNumber (Parça Numarası)
- Description (Tanım)
- Quantity (Miktar)
- UnitPrice (Birim Fiyat)
- TotalPrice (Toplam Fiyat)

---

## Özet

| Durum | Alan Sayısı | Açıklama |
|-------|-------------|----------|
| ✅ **Hazır** | 5 | Direkt yazılabilir alanlar |
| ⚠️ **Düzeltme Gerekli** | 1 | Müşteri (ObjectType) - object_id,record_guid formatına dönüştürülmeli |
| ⏳ **Gelecek** | - | Ürünler için ayrı endpoint |

