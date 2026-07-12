# Postman Collection — Support Platform API

## Quick Start

1. **Import** the collection file:
   - Open Postman → **Import** → select `postman/SupportPlatform-API.postman_collection.json`

2. **Set the base URL** (collection variable):
   - Click the collection → **Variables** → confirm `baseUrl` = `https://localhost:7070` (or your deployment URL).

3. **Authenticate automatically**:
   - Run **Auth → Login (Admin)** first.
   - The test script auto-saves the returned JWT into the `adminToken` collection variable.
   - All subsequent protected requests automatically send `Authorization: Bearer {{adminToken}}`.

4. **Chained workflow variables**:
   - `Create User` → saves `userId`
   - `Create Category` → saves `categoryId`
   - `Create Product` → saves `productId` (uses `{{categoryId}}`)
   - `Place Order` → saves `orderId` (uses `{{productId}}`)
   - `Create Notification` → saves `notificationId` (uses `{{userId}}`)
   - Subsequent Get/Update/Delete requests reference these variables automatically.

## Default Admin Credentials

| Field | Value |
|-------|-------|
| Email | `admin@supportplatform.com` |
| Password | `Admin@123456` |

## Collection Folders

| Folder | Endpoints |
|--------|-----------|
| Health Checks | `/health`, `/health/database`, `/health/cache`, `/health/server` |
| Auth | Register, Login, Refresh Token, Logout |
| Users | CRUD + Suspend (Admin-gated) |
| Categories | Full CRUD (Admin-gated writes) |
| Products | Full CRUD + search/filter/sort/paginate |
| Orders | List, Get, Place, Update Status |
| Notifications | List (user-scoped), Get, Create (Admin), Mark Processed |
| Reports | Order / Product / User analytics (Admin) |
| Admin | Dashboard stats, API usage analytics, recent activity logs |

## Notes

- The collection-level auth is set to `Bearer {{adminToken}}` — every request inherits it.
- Auth endpoints (Register / Login / Refresh) override auth to `noauth`.
- Rate limit: 100 requests / 60s per user (or IP for anonymous). Exceeding returns `429`.
- Status codes: `200` success, `201` created, `204` no content, `400` validation, `401` unauthenticated, `403` forbidden (wrong role), `404` not found, `429` rate limited, `500` server error.
