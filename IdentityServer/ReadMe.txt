#Các lưu ý khi dùng OpenIDdict và IdentityServer.
1. OpenIddict quản lý scope của client trong bảng OpenIddictApplications, khi client request token OpenIddict sẽ kiểm tra scope của client trong bảng này. 
Chỉ cấp các scope mà client có trong bảng này. Các scope mà client yêu cầu nhưng không có trong bảng này sẽ bị bỏ qua.
2. Chỉ dùng các bảng dưới đây của IdentityServer, không dùng các bảng khác:
   - AspNetUsers
   - AspNetRoles
   - AspNetUserRoles
   - AspNetUserClaims - optional
   - AspNetRoleClaims - optional

		