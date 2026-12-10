# 🚨 Blazor WASM 404 Error on Azure Static Web Apps

## The Problem

```
URL: https://thankful-moss-00aa88100.2.azurestaticapps.net/authentication/login
Status: 404 Not Found ❌
```

### Why This Happens

**Blazor WASM is a Single Page Application (SPA)**:
1. All routes are handled **client-side** by JavaScript
2. When you navigate in the app, it works ✅
3. When you refresh or direct-link to `/authentication/login`, Azure Static Web Apps tries to find a file at that path
4. No file exists → 404 ❌

### The Flow

```
User navigates to /authentication/login
  ↓
Azure Static Web Apps receives request
  ↓
Looks for file: /authentication/login
  ↓
File not found → 404 ❌

What SHOULD happen:
  ↓
Redirect ALL routes to /index.html
  ↓
Blazor router handles /authentication/login ✅
```

## ✅ Solution: Static Web App Configuration

I've created `staticwebapp.config.json` in your `wwwroot` folder.

### What It Does

```json
{
  "navigationFallback": {
    "rewrite": "/index.html",  ← ALL routes go to index.html
    "exclude": ["*.{css,js,png,...}"]  ← Except static files
  },
  "responseOverrides": {
    "404": {
      "rewrite": "/index.html",  ← Even 404s go to index.html
      "statusCode": 200
    }
  }
}
```

### How It Works

**Before (404 Error):**
```
/authentication/login → Azure looks for file → Not found → 404 ❌
```

**After (Works):**
```
/authentication/login → Azure rewrites to /index.html → Blazor handles route ✅
```

## 🚀 Deploy the Fix

### Step 1: Commit and Push
```powershell
git add TogoleseSolidarity.Web/wwwroot/staticwebapp.config.json
git commit -m "fix: add Static Web App config for SPA routing"
git push origin master
```

### Step 2: Wait for Deployment
- GitHub Actions will automatically deploy
- Takes ~2-3 minutes

### Step 3: Test
After deployment completes:
1. Go to: https://thankful-moss-00aa88100.2.azurestaticapps.net/authentication/login
2. Should now load ✅ (not 404)
3. Try refreshing the page - should still work ✅

## 🔍 Configuration Explained

### navigationFallback
```json
"navigationFallback": {
  "rewrite": "/index.html",
  "exclude": ["*.{css,scss,js,png,gif,ico,jpg,svg,woff,woff2,ttf,eot}"]
}
```
- **Purpose:** Catch all non-file routes and send to index.html
- **Exclude:** Don't rewrite actual static files (CSS, JS, images, fonts)

### routes
```json
"routes": [
  {
    "route": "/*",
    "allowedRoles": ["anonymous"]
  }
]
```
- **Purpose:** Allow anonymous access to all routes
- **Note:** Authentication is handled by your API, not Static Web Apps

### responseOverrides
```json
"responseOverrides": {
  "404": {
    "rewrite": "/index.html",
    "statusCode": 200
  }
}
```
- **Purpose:** Catch any 404s and send to index.html
- **Result:** Users see your app, not a 404 page

### mimeTypes
```json
"mimeTypes": {
  ".json": "application/json",
  ".wasm": "application/wasm",
  ".dll": "application/octet-stream",
  ".dat": "application/octet-stream",
  ".blat": "application/octet-stream"
}
```
- **Purpose:** Tell Azure how to serve Blazor WASM files
- **Critical:** `.wasm` must be `application/wasm` or it won't load

### globalHeaders
```json
"globalHeaders": {
  "Cache-Control": "no-cache, no-store, must-revalidate"
}
```
- **Purpose:** Prevent aggressive caching during development
- **Note:** Consider changing for production to improve performance

## 📋 Common Blazor Routes That Need This

All these routes will now work:
- ✅ `/authentication/login`
- ✅ `/authentication/register`
- ✅ `/members`
- ✅ `/campaigns`
- ✅ `/claims`
- ✅ Any other route in your Blazor app

## 🎯 Verification Steps

After deploying:

1. **Direct URL Test:**
   - Open: https://thankful-moss-00aa88100.2.azurestaticapps.net/authentication/login
   - Should load login page ✅

2. **Refresh Test:**
   - Navigate to any page in your app
   - Press F5 to refresh
   - Should stay on that page ✅

3. **Browser Back Button:**
   - Navigate through your app
   - Click browser back button
   - Should work correctly ✅

4. **Bookmarks:**
   - Bookmark a deep link (e.g., `/campaigns/123`)
   - Close browser
   - Open bookmark
   - Should load that page directly ✅

## 🆘 Troubleshooting

### Still Getting 404?

**Check deployment:**
```powershell
# Verify file is in repository
git log --oneline | head -5

# Check if file is committed
git ls-files | grep staticwebapp.config.json
```

**Should see:**
```
TogoleseSolidarity.Web/wwwroot/staticwebapp.config.json
```

### Config Not Working?

1. **Clear browser cache:**
   - Hard refresh: Ctrl+Shift+R
   - Or: DevTools → Network tab → "Disable cache" checkbox

2. **Check Azure Portal:**
   - Go to: Azure Portal → Static Web Apps → Your app
   - Configuration → Check if config is loaded

3. **Check deployment logs:**
   - GitHub Actions → Latest workflow run
   - Look for errors in deploy step

### File Not Deploying?

Check your workflow deploys `wwwroot`:
```yaml
app_location: "./web-output/wwwroot"  ← Must include wwwroot
```

Your workflow is correct ✅

## 💡 Production Optimization (Optional)

After verifying it works, optimize caching:

```json
{
  "globalHeaders": {
    "Cache-Control": "public, max-age=31536000, immutable"
  },
  "routes": [
    {
      "route": "/index.html",
      "headers": {
        "Cache-Control": "no-cache"
      }
    }
  ]
}
```

This:
- ✅ Caches static assets for 1 year
- ✅ Never caches index.html (so updates deploy immediately)

## 📚 Related Issues

This config also fixes:
- ✅ Direct linking to pages
- ✅ Refresh on any page
- ✅ Browser back/forward navigation
- ✅ Bookmarks to deep links
- ✅ Shared links with specific routes

## 🎓 Understanding SPA Routing

### Client-Side Routing (Blazor WASM)
```
User clicks link in app
  ↓
Blazor router changes URL
  ↓
JavaScript renders new component
  ↓
No server request! ✅
```

### Server-Side Routing (Traditional Web Apps)
```
User clicks link
  ↓
Browser requests new page from server
  ↓
Server sends HTML for that page
  ↓
Full page reload
```

**Problem:** Azure Static Web Apps defaults to server-side routing!

**Solution:** `staticwebapp.config.json` tells it to use client-side routing ✅

## ✅ Summary

| Issue | Cause | Solution |
|-------|-------|----------|
| 404 on `/authentication/login` | No file at that path | Rewrite to `/index.html` |
| 404 on refresh | Azure looks for physical file | navigationFallback config |
| Bookmarks don't work | Direct URLs fail | responseOverrides config |
| WASM files don't load | Wrong MIME type | mimeTypes config |

---

## 🚀 Quick Fix

```powershell
# Already done - just commit and push!
git add TogoleseSolidarity.Web/wwwroot/staticwebapp.config.json
git commit -m "fix: add Static Web App config for SPA routing"
git push origin master
```

**Wait 2-3 minutes for deployment, then test!** ✅

---

**Your Blazor app will now handle all routes correctly!** 🎉
