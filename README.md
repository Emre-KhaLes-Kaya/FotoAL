# FotoAL — Fotoğrafçı Stüdyoları SaaS ve Pazaryeri Platformu

FotoAL, Türkiye'deki fotoğrafçı stüdyolarını müşterilerle buluşturan; randevu, dijital fotoğraf teslimatı (**Fotoğraf Kasam**), baskı siparişi ve mağaza yönetimini tek platformda birleştiren modern bir web uygulamasıdır.

## Teknoloji Yığını

### Backend
- **C# / .NET 10** — ASP.NET Core Web API
- **Entity Framework Core 10** — SQL Server (geliştirme/test için opsiyonel InMemory desteği)
- **JWT Bearer Authentication** — Rol ve mağaza bazlı yetkilendirme (`Customer`, `PhotographerOwner`, `PhotographerStaff`, `PlatformAdmin`)
- **Swagger / OpenAPI** — API dokümantasyonu
- **Private Local Storage Adapter** — `IStorageService` arayüzü ile S3 uyumlu depolamaya geçişe hazır özel dosya depolama ve kısa ömürlü imzalı URL (signed URL)

### Frontend
- **React 19 + TypeScript + Vite**
- **Tailwind CSS** — Temiz, modern SaaS tasarım sistemi
- **React Router** — Çoklu arayüz (Herkese açık keşif, Müşteri Fotoğraf Kasam, Fotoğrafçı Paneli, Platform Admin Paneli)
- **Lucide React** — İkon seti

## Kurulum ve Çalıştırma

### 1. Veritabanı (SQL Server)
Docker ile SQL Server başlatmak için:
```bash
docker compose up -d
```
`backend/FotoAL.Api/appsettings.Development.json` içindeki `ConnectionStrings:DefaultConnection` değerini kendi SQL Server bağlantınıza göre güncelleyin.

> **Not:** SQL Server henüz kurulu değilse `appsettings.Development.json` içinde `"UseInMemoryDatabase": true` ayarını kullanarak uygulamayı hemen çalıştırabilirsiniz.

EF Core Migration uygulamak için:
```bash
cd backend/FotoAL.Api
dotnet ef database update
```

### 2. Backend API'yi Çalıştırma
```bash
cd backend/FotoAL.Api
dotnet run
```
API varsayılan olarak `http://localhost:5050` adresinde çalışır. Swagger arayüzü: `http://localhost:5050/swagger`

### 3. Frontend'i Çalıştırma
```bash
cd frontend
npm install
npm run dev
```
Frontend varsayılan olarak `http://localhost:5173` adresinde çalışır.

### 4. Testleri Çalıştırma
```bash
cd backend
dotnet test
```

## Canlı Ortam (Production) Kurulumu

1. Sunucuda `.env` dosyası oluşturun:
```env
SA_PASSWORD=GucluBirSqlSifresi!123
JWT_KEY=EnAz32KarakterlikCokGucluBirJwtGizliAnahtari
```
2. Production stack'i ayağa kaldırın:
```bash
docker compose -f docker-compose.prod.yml up -d --build
```
3. Sağlık kontrolü: `http://<sunucu-ip>/health`
4. HTTPS için sunucu önünde Caddy, Traefik veya Certbot (Let's Encrypt) ile SSL sonlandırma ekleyin.
