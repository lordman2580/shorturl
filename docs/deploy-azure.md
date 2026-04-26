---
author: Yell Huang
date: 2026-04-26
version: 1.00
---

# Deploy to Azure Container Apps

> P0 只提供骨架；完整 `bicep` + GitHub Actions 在 P3 才補完。

## 架構

```
[CF Workers (gateway)]
   ↓ HTTPS
[Azure Container Apps] (consumption tier)
   └─ ShortUrl.Api container
      ├─ Postgres → Neon free tier (postgres protocol)
      └─ Redis    → Upstash free tier (redis protocol)
```

## 為何不用 Azure DB

Azure Database for PostgreSQL Flexible Server / Cache for Redis 沒有完全免費方案。為了維持 demo 成本 0，建議：

- Postgres → [Neon](https://neon.tech/) free tier（10 GB / 100 hr compute / 月）
- Redis → [Upstash](https://upstash.com/) free tier（10K commands / day）

兩者皆走標準協定，.NET 程式碼無需改動，只需替換 `Database:ConnectionString` 與 `Redis:ConnectionString`。

## 部署步驟（P3 完整）

1. Build & push image
   ```bash
   docker build -f src/ShortUrl.Api/Dockerfile -t shorturl-api:latest .
   docker tag shorturl-api:latest <registry>/shorturl-api:latest
   docker push <registry>/shorturl-api:latest
   ```
2. Apply bicep
   ```bash
   az deployment group create \
     --resource-group shorturl-rg \
     --template-file deploy/azure/container-app.bicep \
     --parameters image=<registry>/shorturl-api:latest
   ```
3. 注入 secrets（Container Apps secret + env reference）
4. 設 ingress 限制（只接 CF 來源 IP）

## 對應 GitHub Actions

`.github/workflows/deploy-azure.yml`（P3 才建）：on tag `v*` → build + push + bicep apply。
