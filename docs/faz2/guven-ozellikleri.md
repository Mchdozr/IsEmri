# Faz 2 — Güven & Ölçek (uygulandı)

| Özellik | Konum |
|---------|--------|
| İhtilaf otomasyonu | `AdminService.AutoEscalateDisputesAsync` + `DisputeEscalationService` (15 dk) |
| Haftalık payout | `PayoutService.RunWeeklyPayoutsAsync` · Admin `/payouts` |
| Risk skoru | `RiskService` · aynı IBAN / no-show / askıya alma · Admin `/risk` |
| İşletme hesabı | `BusinessService` · `POST /api/business` · seed Moda Market |
| GPS konum | `POST /api/work-orders/{id}/location` · Usta JobDetail |
