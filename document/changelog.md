---
author: Yell Huang
date: 2026-04-26
version: 1.10
---

# Changelog（內部文件變更歷程）

> 此檔記錄 `document/` 與專案內部技術決策變更。
> 對外發布的版本歷程見根目錄 [`CHANGELOG.md`](../CHANGELOG.md)。

## 2026-04-26

### fix（docs）
- `docs/secrets-setup.md` 新增 §5「本機啟動指令注意事項」(v1.00 → v1.10)
  - 記錄 `dotnet run --no-launch-profile` 不會自動載 User Secrets 的陷阱（環境預設 Production）
  - DbUp 驗收時實際踩到：連線字串解析為 placeholder `__SET_VIA_USER_SECRETS__`
  - 列出推薦的本機啟動指令 + 錯誤訊息 troubleshooting 順序
- DbUp 驗收完成：5 scripts 一次跑完、roles 三筆 seed 正確、idempotency 通過

### docs
- 初始化 `document/` 資料夾，建立 7 份基礎技術文件：
  - `architecture.md` — 系統架構 Mermaid
  - `file-structure.md` — 專案目錄樹與職責
  - `code-listing.md` — 全部檔案責任表
  - `packages.md` — NuGet 與 npm 依賴清單
  - `api-endpoints.md` — endpoint 規格（P1 才完整）
  - `diagrams.md` — E2E 流程圖（建立 / 重導 / OAuth / Click flush）
  - `coding-standards.md` — 程式碼硬規則（async / Dapper / DI / Cache / 安全）
- CLAUDE.md 精簡化：移除技術細節，改引用 `document/` ref

### feature (P0 scaffold — commit 13fdf06)
- Solution 骨架：4 src + 3 test
- DI 三層註冊完整
- IEndpoint 自動掃描
- AES-GCM 加密設定 provider 完整實作
- DbUp + 5 SQL migration（含三角色 seed）
- HybridShortLinkCache 單一實作骨架
- RedisCreateShortLinkRateLimiter 單一實作骨架
- OAuth2 + JWT Bearer wiring
- CF Workers gateway 骨架
- Azure Container Apps bicep 骨架
- Husky pre-commit / pre-push
- GitHub Actions CI + CodeQL + Dependabot
- 41 tests pass
