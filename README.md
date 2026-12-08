# YMH219 Translator

YMH219 Nesne Tabanlı Programlama dersi için hazırlanmış, C# Windows Forms ile masaüstünde çalışan çok dilli çeviri uygulaması. Metni asenkron olarak MyMemory çeviri API'sine gönderir, JSON yanıtını okur ve sonucu arayüzde gösterir.

## Teknolojiler

- C# ve .NET 10 Windows Forms
- `HttpClient` ve `async` / `await`
- `System.Text.Json`
- MyMemory Translation API — API anahtarı gerektirmeyen GET uç noktası

## Özellikler

- Kaynak ve hedef dil seçimi; Türkçe, İngilizce, Almanca, Fransızca, İspanyolca, İtalyanca, Arapça, Rusça, Japonca, Portekizce, Felemenkçe ve Çince
- Arayüzü kilitlemeden asenkron çeviri
- Metin sınırını UTF-8 bayt sayısıyla anlık gösterme (MyMemory isteği başına en fazla 500 bayt)
- Son 10 çeviriyi oturum içinde listeleme ve yeniden açma
- Sonucu panoya kopyalama, dilleri değiştirme ve formu temizleme
- Ağ, zaman aşımı, servis ve JSON yanıtı hatalarını kullanıcıya açıklama

## Gizlilik

Çeviri isteği için yazdığın metin MyMemory API servisine gönderilir. Hassas veya kişisel bilgileri çevrilecek metne ekleme. Uygulama metinleri diske kaydetmez; son çeviriler yalnızca uygulama açıkken bellekte tutulur.

## Gereksinimler

- Windows 10 veya 11
- .NET 10 SDK
- Çeviri isteği için internet bağlantısı

## Kurulum ve çalıştırma

```powershell
git clone https://github.com/Halit1elnehsen/YMH219-Translator.git
cd YMH219-Translator
dotnet restore
dotnet run
```

Visual Studio ile açmak için `YMH219-Translator.csproj` dosyasını açıp çalıştırabilirsin.

## Ekran görüntüleri

### Başlangıç ekranı

![Uygulama başlangıç ekranı](Screenshots/01-baslangic.png)

### İngilizceden Türkçeye çeviri

![Çeviri sonucu ekranı](Screenshots/02-ceviri.png)

## Bilinen sınırlamalar

- MyMemory erişimi ve kota durumu internet servisine bağlıdır; ücretsiz servis kesintilerinde uygulama hata mesajı gösterir.
- API tek istekte en fazla 500 UTF-8 bayt kabul ettiğinden daha uzun metinler parçalara ayrılmaz.
- Makine çevirisi her dil çifti ve her ifade için aynı kaliteyi sağlamayabilir. Önemli metinleri ayrıca kontrol et.
- Çeviri geçmişi yalnızca açık oturum boyunca bellekte tutulur.

## Öğrenci

- **Ad soyad:** Halid Elnehsen
- **Öğrenci numarası:** 250541617

## Kısayollar

- `Ctrl + Enter`: Çevir
- `Ctrl + L`: Metin alanlarını temizle
