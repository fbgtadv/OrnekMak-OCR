using System.Text.RegularExpressions;
using OrnekMakOCR.Models;

namespace OrnekMakOCR.Services;

public class ParserService : IParserService
{
    public Order ParseOrderFromText(string ocrText)
    {
        var order = new Order();
        
        // Metni tek satır olarak işle (PDF'ten çıkarılan metin genellikle birleşik olabilir)
        var fullText = ocrText.Replace("\n", " ").Replace("\r", " ");

        // Sipariş numarası - MS2563 formatında
        var orderNoMatch = Regex.Match(fullText, @"MS\d+", RegexOptions.IgnoreCase);
        if (orderNoMatch.Success)
        {
            order.OrderNumber = orderNoMatch.Value;
        }
        else
        {
            // Alternatif: Order No: veya PO No: formatında
            order.OrderNumber = ExtractValueFromText(fullText, @"(?:Order\s*No|PO\s*No|Purchase\s*Order\s*No)[\s:]*([A-Z0-9\-]+)");
        }
        
        // Tarih - 9/29/25DateIssued formatında (tarih DateIssued'den önce)
        var dateMatch = Regex.Match(fullText, @"(\d{1,2}[\/\-\.]\d{1,2}[\/\-\.]\d{2,4})\s*Date\s*Issued", RegexOptions.IgnoreCase);
        if (dateMatch.Success && dateMatch.Groups.Count > 1)
        {
            order.OrderDate = dateMatch.Groups[1].Value.Trim();
        }
        else
        {
            // Alternatif: DateIssued: 9/29/25 formatında
            order.OrderDate = ExtractValueFromText(fullText, @"Date\s*Issued[:\s]*(\d{1,2}[\/\-\.]\d{1,2}[\/\-\.]\d{2,4})");
        }
        
        // Teslimat tarihi - Good Thru10/29/25 formatında
        var deliveryMatch = Regex.Match(fullText, @"Good\s*Thru\s*(\d{1,2}[\/\-\.]\d{1,2}[\/\-\.]\d{2,4})", RegexOptions.IgnoreCase);
        if (deliveryMatch.Success && deliveryMatch.Groups.Count > 1)
        {
            order.DeliveryDate = deliveryMatch.Groups[1].Value.Trim();
        }
        
        // Tedarikçi - ORDERED BY: kısmından sonra, Ship To: öncesi
        // Örnek: ORDERED BY:OrnekICDIS VE TIC. LTD. STI2 OrgSan...TurkeyShip To:
        var supplierMatch = Regex.Match(fullText, @"ORDERED\s*BY[:\s]+(.+?)(?:Ship\s*To|MS\d+)", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (supplierMatch.Success && supplierMatch.Groups.Count > 1)
        {
            var supplier = supplierMatch.Groups[1].Value.Trim();
            // Sonundaki gereksiz kelimeleri temizle (ör: "Turkey" gibi)
            supplier = Regex.Replace(supplier, @"\s*(Turkey|USA|US)$", "", RegexOptions.IgnoreCase).Trim();
            // Boşlukları düzelt (büyük harfler arası)
            supplier = Regex.Replace(supplier, @"([a-z])([A-Z])", "$1 $2"); // OrgSan -> Org San
            supplier = Regex.Replace(supplier, @"(\d)([A-Z])", "$1 $2"); // 26Gaziantep -> 26 Gaziantep
            supplier = Regex.Replace(supplier, @"([A-Z])(\d)", "$1 $2"); // No26 -> No 26
            // Sonundaki sayıları temizle (ör: "STI 2" -> "STI", ama "No 26" gibi adres numaralarını koru)
            supplier = Regex.Replace(supplier, @"\b([A-Z]{2,})\s+\d+\b", "$1", RegexOptions.IgnoreCase).Trim();
            order.Supplier = supplier;
        }
        
        // Müşteri - Ship To:MS2563MSSServicesInc. formatında (sadece şirket adı)
        // Örnek: Ship To:MS2563MSSServicesInc.P.O.Box 6236Dalton,GA30722-6236USA9/29/25
        // Sadece şirket adını al: "MSSServicesInc." -> "MSS Services Inc."
        var customerMatch = Regex.Match(fullText, @"Ship\s*To[:\s]*MS\d+([A-Z][A-Za-z\s]+?)(?:\.|P\.|Box|\d|,)", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (customerMatch.Success && customerMatch.Groups.Count > 1)
        {
            var customer = customerMatch.Groups[1].Value.Trim();
            // Birleşik kelimeleri ayır (MSSServicesInc -> MSS Services Inc)
            customer = Regex.Replace(customer, @"([a-z])([A-Z])", "$1 $2"); // ServicesInc -> Services Inc
            customer = Regex.Replace(customer, @"([A-Z]{2,})([A-Z][a-z])", "$1 $2"); // MSSServices -> MSS Services
            // Sonundaki gereksiz karakterleri temizle
            customer = Regex.Replace(customer, @"\s*\.\s*$", "").Trim();
            order.Customer = customer;
        }
        else
        {
            // Alternatif: Ship To: sonrası (MS2563 olmadan)
            customerMatch = Regex.Match(fullText, @"Ship\s*To[:\s]+([A-Z][A-Za-z\s]+?)(?:\.|P\.|Box|\d|,)", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (customerMatch.Success && customerMatch.Groups.Count > 1)
            {
                var customer = customerMatch.Groups[1].Value.Trim();
                customer = Regex.Replace(customer, @"([a-z])([A-Z])", "$1 $2");
                customer = Regex.Replace(customer, @"([A-Z]{2,})([A-Z][a-z])", "$1 $2");
                customer = Regex.Replace(customer, @"\s*\.\s*$", "").Trim();
                order.Customer = customer;
            }
        }
        
        // Toplam tutar - TOTAL $535.50 formatında
        var totalMatch = Regex.Match(fullText, @"TOTAL\s*\$?([\d,\.]+)", RegexOptions.IgnoreCase);
        if (totalMatch.Success && totalMatch.Groups.Count > 1)
        {
            order.TotalAmount = totalMatch.Groups[1].Value.Trim();
        }
        
        // Ship Via - Ship ViaDHL veya Ship Via DHL formatında
        // Sadece DHL, UPS, FedEx gibi kargo şirketi adını al (ORDER, MSSServ gibi kelimelerden önce dur)
        var shipViaMatch = Regex.Match(fullText, @"Ship\s*Via\s*([A-Z]{2,4})(?:ORDER|MSS|Authorized|Signature|TOTAL)", RegexOptions.IgnoreCase);
        if (shipViaMatch.Success && shipViaMatch.Groups.Count > 1)
        {
            order.ShipVia = shipViaMatch.Groups[1].Value.Trim();
        }
        else
        {
            // Alternatif: Ship Via sonrası ilk büyük harfli kelimeyi al (max 4 harf)
            shipViaMatch = Regex.Match(fullText, @"Ship\s*Via\s*([A-Z]{2,4})", RegexOptions.IgnoreCase);
            if (shipViaMatch.Success && shipViaMatch.Groups.Count > 1)
            {
                order.ShipVia = shipViaMatch.Groups[1].Value.Trim();
            }
        }
        
        // Ürün listesi
        order.Products = ExtractProductsFromText(fullText);
        
        return order;
    }

    private string? ExtractValueFromText(string text, string pattern)
    {
        var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
        if (match.Success && match.Groups.Count > 1)
        {
            return match.Groups[1].Value.Trim();
        }
        return null;
    }

    private List<Product> ExtractProductsFromText(string fullText)
    {
        var products = new List<Product>();
        
        // Basit yaklaşım:
        // 1. İlk ondalıklı sayı (XX.XX) = Quantity
        // 2. Sonra item number
        // 3. Sonra description (ondalıklı sayıya kadar)
        // 4. Son iki ondalıklı sayı = Unit Price ve Total Price
        
        // "Quantity" kelimesinden sonra "TOTAL" kelimesine kadar olan kısmı al
        var quantityMatch = Regex.Match(fullText, @"Quantity(.*?)TOTAL", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (!quantityMatch.Success)
        {
            // Alternatif: "Item" kelimesinden sonra "TOTAL" kelimesine kadar
            quantityMatch = Regex.Match(fullText, @"(?:Item|Description)(.*?)TOTAL", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        }
        
        if (quantityMatch.Success && quantityMatch.Groups.Count > 1)
        {
            var productSection = quantityMatch.Groups[1].Value;
            
            // Item number pattern'lerini bul - farklı formatları destekle
            // Formatlar: 
            // - 6072-09-01-033 (4 parça: 6072-09-01-033)
            // - NC6072-09-008 (3 parça: NC6072-09-008)
            // - Y6072-05-03-05.1 (4 parça + ondalık: Y6072-05-03-05.1)
            // Pattern: (opsiyonel prefix)(4 rakam)-(2 rakam)-(2 rakam)-(2-3 rakam)(opsiyonel .rakam)
            // veya: (opsiyonel prefix)(4 rakam)-(2 rakam)-(2-3 rakam) (NC6072-09-008 gibi)
            var itemPattern = @"(?:[A-Z]{1,3})?\d{4}(?:-\d{2}){1,2}(?:-\d{2,3})(?:\.\d+)?";
            var itemMatches = Regex.Matches(productSection, itemPattern);
            
            // Eğer hiç item bulunamadıysa, daha genel pattern dene
            if (itemMatches.Count == 0)
            {
                itemPattern = @"\d{4}-\d{2}-\d{2}-\d{2,3}";
                itemMatches = Regex.Matches(productSection, itemPattern);
            }
            
            foreach (Match itemMatch in itemMatches)
            {
                var itemNumber = itemMatch.Value;
                var itemIndex = itemMatch.Index;
                
                // 1. Quantity'yi bul: Item number'dan önceki ilk ondalıklı sayı (XX.XX formatında)
                var beforeItem = productSection.Substring(0, itemIndex);
                var qtyPattern = @"(\d+\.\d{2})";
                var qtyMatches = Regex.Matches(beforeItem, qtyPattern);
                if (qtyMatches.Count == 0) continue;
                
                // En son ondalıklı sayıyı al (item number'a en yakın olan)
                var qtyMatch = qtyMatches[qtyMatches.Count - 1];
                var quantity = qtyMatch.Groups[1].Value.Trim();
                // Önündeki gereksiz sıfırları temizle
                quantity = Regex.Replace(quantity, @"^0+", "");
                if (string.IsNullOrEmpty(quantity) || quantity.StartsWith("."))
                {
                    quantity = "0" + quantity;
                }
                
                // 2. Item number'dan sonraki kısmı al
                var afterItem = productSection.Substring(itemIndex + itemNumber.Length).Trim();
                
                // 3. Description'ı bul: Ondalıklı sayıya kadar olan kısım
                // Tüm ondalıklı sayıları bul
                var decimalPattern = @"\d+\.\d{2}";
                var decimalMatches = Regex.Matches(afterItem, decimalPattern);
                
                if (decimalMatches.Count >= 2) // En az 2 fiyat olmalı
                {
                    // Description, ilk ondalıklı sayıdan önceki kısım
                    var firstDecimalIndex = decimalMatches[0].Index;
                    var description = afterItem.Substring(0, firstDecimalIndex).Trim();
                    // Birleşik kelimeleri ayır
                    description = Regex.Replace(description, @"([a-z])([A-Z])", "$1 $2");
                    
                    // 4. İlk iki ondalıklı sayı = Unit Price ve Total Price (bu ürünün fiyatları)
                    var unitPrice = decimalMatches[0].Value;
                    var totalPrice = decimalMatches[1].Value;
                    
                    var product = new Product
                    {
                        Quantity = quantity,
                        ItemNumber = itemNumber.Trim(),
                        Description = description,
                        UnitPrice = unitPrice.Trim(),
                        TotalPrice = totalPrice.Trim()
                    };
                    products.Add(product);
                }
            }
        }
        
        return products;
    }

}

