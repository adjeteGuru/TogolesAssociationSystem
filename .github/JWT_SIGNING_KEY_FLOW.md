# 🔐 JWT Signing Key Flow in Your Application

## Complete Flow: From Azure to Signed Token

```
┌─────────────────────────────────────────────────────────────────┐
│ CONFIGURATION SOURCE (Azure App Service)                       │
├─────────────────────────────────────────────────────────────────┤
│ Application Setting:                                            │
│   Name:  signingkey-secret                                      │
│   Value: dGVzdEtleUJhc2U2NEVuY29kZWQ=  (Base64)                │
│   Set by: one-time-azure-setup.ps1                             │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│ PROGRAM.CS - Application Startup                               │
├─────────────────────────────────────────────────────────────────┤
│ builder.Configuration["signingkey-secret"]                      │
│   → Loaded from Azure App Service Configuration                │
│                                                                 │
│ Used for: JWT VALIDATION (incoming tokens)                     │
│   - JwtBearerDefaults configuration                            │
│   - TokenValidationParameters.IssuerSigningKey                 │
└─────────────────────────────────────────────────────────────────┘
                              ↓
┌─────────────────────────────────────────────────────────────────┐
│ TOKENREPOSITORY.CS - Token Creation                            │
├─────────────────────────────────────────────────────────────────┤
│ configuration["signingkey-secret"]                              │
│   → SAME source as Program.cs ✅                               │
│                                                                 │
│ Used for: JWT CREATION (outgoing tokens)                       │
│   - Access tokens (CreateToken method)                         │
│   - Refresh tokens (GenerateSecureToken method)                │
└─────────────────────────────────────────────────────────────────┘
```

## 🔄 Token Lifecycle

### 1. User Logs In

```
POST /api/authentication/login
  ↓
AuthenticationController.LoginAsync()
  ↓
Calls: tokenRepository.CreateToken(...)
  ↓
TokenRepository.GetJwtSecret()
  ↓
configuration["signingkey-secret"]
  ↓ (from Azure App Service Config)
Base64 String: "dGVzdEtleUJhc2U2NEVuY29kZWQ="
  ↓
Convert.FromBase64String()
  ↓
Byte Array: [116, 101, 115, 116, 75, 101, ...]
  ↓
new SymmetricSecurityKey(bytes)
  ↓
SigningCredentials(key, HmacSha256)
  ↓
new JwtSecurityToken(claims, signingCredentials)
  ↓
✅ Signed Access Token returned to client
```

### 2. User Makes Authenticated Request

```
GET /api/members
Authorization: Bearer {access-token}
  ↓
API Middleware receives request
  ↓
JwtBearerHandler validates token
  ↓
Uses: TokenValidationParameters.IssuerSigningKey
  ↓
SAME signing key from configuration["signingkey-secret"]
  ↓
Validates signature matches
  ↓
✅ Request authorized if signature valid
```

### 3. User Refreshes Token

```
POST /api/authentication/refresh
  ↓
AuthenticationController.RefreshAsync()
  ↓
Calls: tokenRepository.StoreRefreshToken(email)
  ↓
TokenRepository.GenerateSecureToken(member)
  ↓
GetJwtSecret() → SAME key
  ↓
✅ New signed refresh token created
```

## 📋 Secret Usage Summary

| Method | File | Purpose | Secret Used |
|--------|------|---------|-------------|
| **JWT Bearer Setup** | Program.cs | Validate incoming tokens | `signingkey-secret` ✅ |
| **CreateToken()** | TokenRepository.cs | Create access tokens | `signingkey-secret` ✅ |
| **GenerateSecureToken()** | TokenRepository.cs | Create refresh tokens | `signingkey-secret` ✅ |

**All use the SAME secret** → This is critical for security! ✅

## 🔐 Security Flow

```
┌──────────────────────────────────┐
│ 1. Token Creation                │
│    (TokenRepository)              │
│                                  │
│    secret → sign(claims)         │
│      ↓                           │
│    Signed JWT                    │
└──────────────────────────────────┘
              ↓ (sent to client)
┌──────────────────────────────────┐
│ 2. Client stores token           │
│    (Blazor WASM app)             │
└──────────────────────────────────┘
              ↓ (sends with requests)
┌──────────────────────────────────┐
│ 3. Token Validation              │
│    (Program.cs middleware)       │
│                                  │
│    SAME secret → verify(token)   │
│      ↓                           │
│    ✅ Valid / ❌ Invalid         │
└──────────────────────────────────┘
```

## ✅ Why This Matters

### Symmetric Key Algorithm (What You're Using)

```
SIGNING (TokenRepository):
  Token + Secret → Signature
  
VALIDATION (Program.cs):
  Token + Secret → Verify Signature
  
✅ SAME SECRET must be used for both!
```

If the secrets were different:
```
❌ TokenRepository signs with Key A
❌ Program.cs validates with Key B
❌ Result: All tokens rejected!
```

## 🎯 Configuration Retrieval Details

### In TokenRepository.cs

```csharp
private string GetJwtSecret()
{
    // IConfiguration injected via constructor
    string? secret = configuration["signingkey-secret"];
    
    // Configuration priority (handled by ASP.NET Core):
    // 1. Azure App Service Configuration (env vars)
    // 2. Azure Key Vault (if configured in Program.cs)
    // 3. appsettings.Development.json
    // 4. appsettings.json
    
    if (string.IsNullOrWhiteSpace(secret))
    {
        throw new InvalidOperationException("Secret not found!");
    }
    
    return secret;
}
```

### Configuration Resolution

```
IConfiguration (Injected)
  ├─ Looks up: "signingkey-secret"
  ├─ Checks sources in priority order
  └─ Returns: First matching value
  
Azure App Service Config: "abc123xyz" ← Found! Returns this ✅
Key Vault: (not checked, already found)
appsettings.json: (not checked, already found)
```

## 🔄 Update Cycle

### When You Rotate the Secret

1. **Generate new key:**
   ```powershell
   $bytes = New-Object byte[] 32
   [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
   $newKey = [Convert]::ToBase64String($bytes)
   ```

2. **Update in Azure:**
   ```powershell
   az webapp config appsettings set \
     --name togolesesolidarityapi \
     --resource-group togosolidarity-rg \
     --settings signingkey-secret="$newKey"
   ```

3. **Restart app:**
   ```powershell
   az webapp restart \
     --name togolesesolidarityapi \
     --resource-group togosolidarity-rg
   ```

4. **Result:**
   - ✅ Program.cs loads new key from configuration
   - ✅ TokenRepository loads new key from configuration
   - ✅ Old tokens become invalid (signed with old key)
   - ✅ New tokens created with new key
   - ✅ Users must re-login

## 📊 Code Locations

| Code | Line | Purpose |
|------|------|---------|
| `GetJwtSecret()` | Line 20-31 | Retrieve secret from configuration |
| `CreateToken()` | Line 56 | Create access token (calls GetJwtSecret) |
| `GenerateSecureToken()` | Line 93 | Create refresh token (calls GetJwtSecret) |

## ✅ Best Practices Followed

1. **✅ Single Source of Truth**
   - Both creation and validation use same configuration key
   - No hardcoding of secrets

2. **✅ Dependency Injection**
   - IConfiguration injected via constructor
   - Testable and maintainable

3. **✅ Clear Error Messages**
   - Explains where to configure the secret
   - Guides troubleshooting

4. **✅ Secure Storage**
   - Secret stored in Azure App Service Configuration
   - Not committed to source control
   - Not hardcoded

## 🎓 Summary

Your `TokenRepository` consumes `signingkey-secret` by:

1. **Getting it** from IConfiguration (via GetJwtSecret())
2. **Converting it** from Base64 to bytes
3. **Creating** a SymmetricSecurityKey
4. **Using it** to sign JWT tokens (both access and refresh)

**Same secret** is used in:
- ✅ Program.cs (validation)
- ✅ TokenRepository.cs (creation)

This ensures tokens created by your API can be validated by your API! 🎉

---

**Your implementation is secure and follows best practices!** ✅
