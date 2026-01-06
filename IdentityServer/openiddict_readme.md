# 🛡️ OpenIddict Identity Server (.NET 8)

Hệ thống này triển khai **Identity Server** sử dụng **OpenIddict**, phục vụ cấp phát và xác thực **Access Token / Refresh Token / Identity Token** cho các client (SPA, API, Mobile App, Service...).

---

## 🪩 1. Giới thiệu

**OpenIddict** là framework hỗ trợ xây dựng **OpenID Connect** và **OAuth 2.0** server trong ứng dụng **ASP.NET Core**.

Nó thay thế cho **IdentityServer4** (ngừng hỗ trợ bản miễn phí) nhưng vẫn **tích hợp sâu với ASP.NET Core Identity** và **Entity Framework**.

### Các Grant Type hỗ trợ:
| Grant Type | Dùng cho | Mô tả |
|-------------|-----------|-------|
| **Password** | SPA / Mobile | User đăng nhập bằng username/password |
| **RefreshToken** | SPA / Mobile | Lấy lại Access Token khi hết hạn |
| **ClientCredentials** | Service-to-Service | Ứng dụng nội bộ xác thực bằng `client_id` + `client_secret` |
| **AuthorizationCode (PKCE)** | SPA an toàn cao | Dùng redirect flow (OAuth chuẩn) |
| **Implicit / Hybrid** | (Ít dùng) | Các app cũ không hỗ trợ redirect |

---

## ⚙️ 2. Cấu trúc database

OpenIddict sử dụng các bảng mặc định (có thể tự tạo bằng migration):

| Bảng | Vai trò |
|------|----------|
| **AspNetUsers** | Lưu user |
| **AspNetRoles** | Lưu role |
| **AspNetUserRoles** | Quan hệ user – role |
| **AspNetUserClaims** | Claim gán cho user |
| **AspNetRoleClaims** | Claim gán cho role |
| **OpenIddictApplications** | Đăng ký các client (SPA/API...) |
| **OpenIddictScopes** | Các scope có thể cấp cho token |
| **OpenIddictAuthorizations** | Lưu lịch sử cấp quyền |
| **OpenIddictTokens** | Lưu token phát hành |

---

## 🧱 3. Cấu hình Startup

```csharp
builder.Services.AddOpenIddict()
    .AddCore(options =>
    {
        options.UseEntityFrameworkCore()
            .UseDbContext<ApplicationDbContext>();
    })
    .AddServer(options =>
    {
        options.SetTokenEndpointUris("/connect/token");

        options.AllowPasswordFlow();
        options.AllowRefreshTokenFlow();
        options.AllowClientCredentialsFlow();

        options.AcceptAnonymousClients(); // Nếu có client không cần secret

        options.UseAspNetCore()
            .EnableTokenEndpointPassthrough()
            .DisableTransportSecurityRequirement();
    })
    .AddValidation(options =>
    {
        options.UseLocalServer();
        options.UseAspNetCore();
    });
```

---

## 🧟 4. Đăng ký Client (Application)

Dữ liệu mẫu trong bảng `OpenIddictApplications`:

| Cột | Ví dụ | Ý nghĩa |
|------|--------|---------|
| **ClientId** | `spa-client` | Tên định danh client |
| **ClientSecret** | (có hoặc null) | Khóa bí mật, dùng cho service-to-service |
| **DisplayName** | `My SPA` | Tên hiển thị |
| **RedirectUris** | `https://localhost:4200/signin-callback` | Dùng khi AuthorizationCode |
| **PostLogoutRedirectUris** | `https://localhost:4200/` | Redirect sau logout |
| **Permissions** | `grant_types:password`, `scopes:api1.read` | Xác định grant type và scope được phép |

> 💡 Có thể tạo client mặc định khi seeding database.

---

## 🚲 5. Xử lý `/connect/token`

```csharp
[HttpPost("connect/token")]
[Produces("application/json")]
public async Task<IActionResult> Exchange()
{
    var request = HttpContext.GetOpenIddictServerRequest();
    if (request == null)
        return BadRequest(new { error = "invalid_request" });

    if (request.IsPasswordGrantType())
        return await HandlePasswordGrantAsync(request);

    if (request.IsRefreshTokenGrantType())
        return await HandleRefreshTokenGrantAsync(request);

    if (request.IsClientCredentialsGrantType())
        return await HandleClientCredentialsGrantAsync(request);

    return BadRequest(new { error = "unsupported_grant_type" });
}
```

---

## 🔐 6. Ví dụ xử lý Password Grant

```csharp
private async Task<IActionResult> HandlePasswordGrantAsync(OpenIddictRequest request)
{
    var user = await _userManager.FindByNameAsync(request.Username);
    if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
        return Forbid(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

    var principal = await _signInManager.CreateUserPrincipalAsync(user);

    principal.SetScopes(request.GetScopes());
    principal.SetResources(await _scopeManager.ListResourcesAsync(request.GetScopes()).ToListAsync());
    principal.SetDestinations(GetDestinations);

    return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
}
```

---

## 🔑 7. ClientCredentials Grant

Dùng cho giao tiếp **API nội bộ**, không cần user:

```csharp
private async Task<IActionResult> HandleClientCredentialsGrantAsync(OpenIddictRequest request)
{
    var application = await _applicationManager.FindByClientIdAsync(request.ClientId);
    if (application == null)
        return Forbid(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);

    var identity = new ClaimsIdentity(
        TokenValidationParameters.DefaultAuthenticationType,
        Claims.Name, Claims.Role);

    identity.AddClaim(Claims.Subject, request.ClientId);
    identity.SetScopes(request.GetScopes());
    identity.SetResources(await _scopeManager.ListResourcesAsync(request.GetScopes()).ToListAsync());
    identity.SetDestinations(GetDestinations);

    var principal = new ClaimsPrincipal(identity);
    return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
}
```

---

## 👥 8. Mô hình Role – Permission – UserClaim

Chuẩn nhất nên dùng:

```
User ⇄ UserRole ⇄ Role ⇄ RoleClaim ⇄ Permission
                         ⇑
                       UserClaim
```

| Layer | Chức năng |
|-------|------------|
| **UserClaim** | Claim riêng từng user |
| **RoleClaim** | Claim áp cho cả Role |
| **Permission** | Cấu hình quyền thao tác (read/write/delete/...) |
| **Scope** | Phạm vi tài nguyên mà client có thể truy cập (mức OAuth2) |

👉 Trong token, bạn chỉ nên đưa **claim tổng hợp từ cả user + role + permission**, không nên để logic phân quyền trong client.

---

## 📜 9. PKCE (Proof Key for Code Exchange)

Bảo mật nâng cao cho SPA trong flow **Authorization Code**:

- Ngăn kẻ tấn công đánh cắp `authorization_code`.
- SPA tạo một `code_verifier` → gửi hash (`code_challenge`) khi auth.
- Khi trao đổi code lấy token, client phải gửi lại `code_verifier`.
- Server xác thực cặp này trùng khớp thì mới cấp token.

---

## 🌐 10. Redirect URI

- Là URL mà Authorization Server sẽ **redirect** user về sau khi xác thực.
- Dùng trong `AuthorizationCode` flow.
- Giúp đảm bảo token chỉ được gửi về đúng client hợp lệ (đã đăng ký).

---

## 🧠 11. Best Practice

✅ Sử dụng `AddOpenIddict().AddValidation()` cho resource API.  
✅ Giới hạn scope/token ở cấp client.  
✅ Không trả về claim nhạy cảm trong Access Token.  
✅ Token nên có thời hạn ngắn (5–15 phút) + Refresh Token.  
✅ Luôn dùng HTTPS.  
✅ Sử dụng `PKCE` cho SPA.  
✅ Dùng `RoleClaim` + `UserClaim` để gán quyền động.

---

## 🗂️ 12. Cấu trúc Token

Access Token có thể chứa:

```json
{
  "sub": "user123",
  "name": "Nguyen Van A",
  "role": ["Admin"],
  "scope": ["openid", "profile", "api1.read"],
  "exp": 1713945600
}
```

---

## 📚 13. Tham khảo

- 🔗 [OpenIddict Documentation](https://documentation.openiddict.com/)
- 🔗 [RFC 6749 - OAuth 2.0](https://datatracker.ietf.org/doc/html/rfc6749)
- 🔗 [ASP.NET Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity)

---

## 🧑‍💻 14. Ví dụ Postman

**POST** `/connect/token`

| Key | Value |
|-----|--------|
| grant_type | password |
| username | admin@system.local |
| password | 123456 |
| client_id | spa-client |
| scope | openid profile api1.read |

Response:

```json
{
  "token_type": "Bearer",
  "access_token": "eyJhbGciOiJSUzI1NiIs...",
  "expires_in": 3600,
  "refresh_token": "..."
}
```

