# IsEmri — Arıza & İş Emri Marketplace

**Tagline:** Usta bulma ilanı değil — takip edilen iş emri.

Kadıköy (İstanbul) pilotu · Escrow · KYC · İş emri yaşam döngüsü · Blazor UI (MAUI workload yoksa web; VS’de çalışır).

## Solution

| Proje | Port | Açıklama |
|-------|------|----------|
| `IsEmri.Api` | 5080 | REST + SignalR + Swagger |
| `IsEmri.Admin` | 5081 | KPI, KYC, ihtilaf, komisyon |
| `IsEmri.Customer.App` | 5082 | Müşteri mobil-web |
| `IsEmri.Craftsman.App` | 5083 | Usta mobil-web |

## Visual Studio Enterprise

1. `IsEmri.sln` aç
2. Multiple startup: Api + Admin + Customer + Craftsman (veya önce Api)
3. F5

Sandbox OTP: `123456`

| Rol | Telefon |
|-----|---------|
| Müşteri (seed) | 05552222222 |
| Admin | 05551111111 |
| Usta (seed, KYC onaylı) | 05550000000 … 05550000039 |

## Faz 0 dokümanlar

`docs/faz0/` — marka, hukuki taslak, 20 usta görüşme logu, wireframe.

## Not

- Yerel DB: SQLite (`isemri.db`). Prod için PostgreSQL + PostGIS’e geçiş planlandı.
- Ödeme: sandbox escrow (iyzico/PayTR entegrasyon noktası hazır).
- MAUI Hybrid: Shared.UI RCL mevcut; `dotnet workload install maui` sonrası sarmalanabilir.
