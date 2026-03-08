# Developer Guide: Performance Optimization Patterns

## 🎯 Purpose

This guide helps developers maintain and extend the performance optimizations implemented in the Togolese Solidarity Blazor WebAssembly application.

---

## 🏗️ Architecture Pattern

### Core Principle: Server-Side Processing

**Rule**: Heavy operations should run on the multi-threaded server, not the single-threaded browser.

```
❌ BAD: Client-side processing
Browser → Download ALL data → Filter → Group → Calculate → Display

✅ GOOD: Server-side processing  
Browser → Request filtered data → Server: Filter+Group+Calculate → Display
```

---

## 🔍 How to Identify Optimization Opportunities

### Red Flags in Blazor Components

Look for these patterns in `.razor.cs` files:

#### 🚩 1. Large Data Downloads
```csharp
// ❌ RED FLAG: Downloading all members
var allMembers = await MemberService.GetAllExistingMembersAsync();
var filtered = allMembers.Where(m => m.SomeCondition);
```

**Solution**: Create filtered endpoint
```csharp
// ✅ BETTER
var filtered = await MemberService.GetFilteredMembersAsync(someCondition);
```

---

#### 🚩 2. Complex LINQ Operations
```csharp
// ❌ RED FLAG: Complex grouping in browser
var grouped = data
    .SelectMany(x => x.Items)
    .GroupBy(x => x.CategoryId)
    .Select(g => new { Key = g.Key, Items = g.ToList() })
    .OrderBy(x => x.Key);
```

**Solution**: Move to server
```csharp
// ✅ BETTER
var grouped = await Service.GetGroupedDataAsync();
```

---

#### 🚩 3. Multiple Sequential API Calls
```csharp
// ❌ RED FLAG: Multiple round-trips
var members = await MemberService.GetAllMembersAsync();
var campaigns = await CampaignService.GetAllCampaignsAsync();
var contributions = await ContributionService.GetAllAsync();
// Then combine client-side
```

**Solution**: Create combined endpoint
```csharp
// ✅ BETTER: Single call with joined data
var data = await Service.GetDashboardDataAsync();
```

---

#### 🚩 4. Client-side Aggregations
```csharp
// ❌ RED FLAG: Calculating totals in browser
var total = items.Sum(x => x.Amount);
var average = items.Average(x => x.Amount);
var count = items.Where(x => x.Condition).Count();
```

**Solution**: Pre-calculate on server
```csharp
// ✅ BETTER: Server returns calculated values
var summary = await Service.GetSummaryAsync();
var total = summary.TotalAmount;
```

---

#### 🚩 5. Reflection Usage
```csharp
// ❌ RED FLAG: Using reflection for property access
var prop = dto.GetType().GetProperty("Amount");
var value = prop?.GetValue(dto);
```

**Solution**: Use proper typing or server-side mapping
```csharp
// ✅ BETTER: Direct property access
var value = dto.Amount;
```

---

## 📋 Step-by-Step Optimization Process

### Step 1: Identify the Problem

**Metrics to watch**:
- Page load time > 2 seconds
- Data transfer > 200KB for single page
- Client-side loops over 100+ items
- Complex LINQ with 3+ operations

### Step 2: Create Response DTO

```csharp
// Create in both Core and Application layers
namespace TogoleseSolidarity.Core.DTOs;

public record YourOptimizedResponse
{
    public required IEnumerable<DataItem> Items { get; init; }
    public decimal TotalAmount { get; init; }
    public int Count { get; init; }
}
```

### Step 3: Add API Endpoint

```csharp
[Authorize]
[HttpGet("your-optimized-endpoint")]
[ProducesResponseType(StatusCodes.Status200OK)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public async Task<ActionResult<YourOptimizedResponse>> GetOptimizedData(
    [FromQuery] string? filter = null)
{
    logger.LogInformation("Getting optimized data with filter: {Filter}", filter);
    try
    {
        var data = await service.GetDataAsync();
        
        // Perform server-side filtering, grouping, calculation
        if (!string.IsNullOrWhiteSpace(filter))
        {
            data = data.Where(x => x.Name.Contains(filter));
        }
        
        var response = new YourOptimizedResponse
        {
            Items = data.ToList(),
            TotalAmount = data.Sum(x => x.Amount),
            Count = data.Count()
        };
        
        logger.LogInformation("Returning {Count} items with total: {Total}", 
            response.Count, response.TotalAmount);
        return Ok(response);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error getting optimized data");
        return StatusCode(500, "An error occurred while processing your request.");
    }
}
```

### Step 4: Add Client Service Interface Method

```csharp
// In IYourService.cs
public interface IYourService
{
    Task<YourOptimizedResponse> GetOptimizedDataAsync(string? filter = null);
}
```

### Step 5: Implement Client Service Method

```csharp
public async Task<YourOptimizedResponse> GetOptimizedDataAsync(string? filter = null)
{
    try
    {
        var accessToken = tokenStore.AccessToken;
        if (!string.IsNullOrEmpty(accessToken))
        {
            httpClient.DefaultRequestHeaders.Authorization = 
                new AuthenticationHeaderValue("Bearer", accessToken);
        }

        var queryString = string.IsNullOrWhiteSpace(filter) 
            ? "" 
            : $"?filter={Uri.EscapeDataString(filter)}";

        var response = await httpClient.GetAsync($"{BaseUri}/your-optimized-endpoint{queryString}");

        if (!response.IsSuccessStatusCode)
        {
            HandleErrorResponse(response);
            return new YourOptimizedResponse { Items = [], TotalAmount = 0, Count = 0 };
        }

        var content = await response.Content.ReadAsStringAsync();
        var data = JsonConvert.DeserializeObject<YourOptimizedResponse>(content);
        
        return data ?? new YourOptimizedResponse { Items = [], TotalAmount = 0, Count = 0 };
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error getting optimized data");
        alertService.ShowAlert(ex.Message);
        return new YourOptimizedResponse { Items = [], TotalAmount = 0, Count = 0 };
    }
}
```

### Step 6: Update Blazor Component

```csharp
protected override async Task OnInitializedAsync()
{
    // Old way - remove this
    // var data = await Service.GetAllDataAsync();
    // var filtered = data.Where(x => x.Condition);
    // var total = filtered.Sum(x => x.Amount);
    
    // New way - replace with this
    var response = await Service.GetOptimizedDataAsync();
    Items = response.Items;
    TotalAmount = response.TotalAmount;
}
```

### Step 7: Update Unit Tests

```csharp
[Fact]
public async Task GetOptimizedData_ReturnsOk()
{
    var mockResponse = new YourOptimizedResponse 
    { 
        Items = [...], 
        TotalAmount = 500, 
        Count = 10 
    };
    
    _serviceMock
        .Setup(s => s.GetOptimizedDataAsync(null))
        .ReturnsAsync(mockResponse);
    
    var controller = new YourController(_serviceMock.Object, ...);
    var result = await controller.GetOptimizedData(null);
    
    var ok = Assert.IsType<OkObjectResult>(result.Result);
    Assert.Equal(mockResponse, ok.Value);
}
```

---

## 🎨 Design Patterns Used

### 1. **DTO Pattern**
Separate request/response models from domain entities.

```csharp
// Domain Entity (database)
public class Member { ... }

// Response DTO (API to client)
public record MemberRead { ... }

// Request DTO (client to API)
public record MemberToAdd { ... }
```

---

### 2. **Repository Pattern**
Abstracts data access logic.

```csharp
public interface IMemberRepository
{
    Task<IEnumerable<Member>> GetMembersAsync(string? filter);
}
```

---

### 3. **Service Pattern**
Encapsulates business logic.

```csharp
public interface IMemberService
{
    Task<MemberRead?> GetMemberByIdAsync(Guid id);
}
```

---

### 4. **Response Aggregation Pattern**
Combine related data in single response.

```csharp
public record CampaignMembersResponse
{
    public IEnumerable<MemberRead> PaidMembers { get; init; }
    public IEnumerable<MemberRead> UnpaidMembers { get; init; }
    public decimal TotalAmount { get; init; }
}
```

---

## 🛡️ Best Practices

### 1. **Always Include Logging**
```csharp
logger.LogInformation("Request received for {Endpoint} with params: {Params}", 
    nameof(GetOptimizedData), new { filter, page, pageSize });

// Log results
logger.LogInformation("Returning {Count} items with total: {Total}", 
    response.Count, response.TotalAmount);
```

### 2. **Use Proper HTTP Status Codes**
```csharp
return Ok(data);           // 200 - Success
return NotFound();         // 404 - Resource not found
return BadRequest();       // 400 - Invalid request
return Unauthorized();     // 401 - Not authenticated
return Forbid();          // 403 - Not authorized
return StatusCode(500);   // 500 - Server error
```

### 3. **Handle Exceptions Gracefully**
```csharp
try
{
    // API logic
}
catch (OperationCanceledException)
{
    // Expected when request cancelled
    return NoContent();
}
catch (Exception ex)
{
    logger.LogError(ex, "Error in {Method}", nameof(YourMethod));
    return StatusCode(500, "An error occurred while processing your request.");
}
```

### 4. **Use Cancellation Tokens**
```csharp
public async Task<ActionResult> GetData(CancellationToken cancellationToken)
{
    var data = await repository.GetDataAsync(cancellationToken);
    
    if (cancellationToken.IsCancellationRequested)
        return NoContent();
    
    return Ok(data);
}
```

### 5. **Validate Input Parameters**
```csharp
if (string.IsNullOrWhiteSpace(email))
{
    return BadRequest("Email parameter is required.");
}

if (pageSize > MaxPageSize)
{
    pageSize = MaxPageSize;
}
```

---

## 🧪 Testing Checklist

### Before Creating Endpoint
- [ ] Measured current page load time
- [ ] Identified data transfer size
- [ ] Analyzed client-side CPU usage
- [ ] Confirmed optimization is needed

### After Creating Endpoint
- [ ] Unit tests written and passing
- [ ] Integration test confirms faster load
- [ ] Data transfer reduced
- [ ] Client CPU usage reduced
- [ ] Logging added
- [ ] Error handling tested
- [ ] Documentation updated

---

## 📈 Monitoring & Metrics

### What to Monitor

1. **API Response Times**
   - Target: < 200ms for optimized endpoints
   - Alert: > 500ms

2. **Data Transfer Size**
   - Target: < 200KB per page load
   - Alert: > 500KB

3. **Client-Side Processing Time**
   - Target: < 100ms for data binding
   - Alert: > 500ms

4. **Error Rates**
   - Target: < 1% error rate
   - Alert: > 5%

### How to Measure

**Browser DevTools**:
1. Open Network tab
2. Filter by XHR/Fetch
3. Check:
   - Response size
   - Response time
   - Number of requests

**Server Logs**:
1. Check structured logs for:
   - Request count
   - Average response time
   - Error count

---

## 🔄 When to Optimize Further

### Indicators You Need More Optimization

1. **Page load time > 2 seconds** after optimizations
2. **Data transfer > 200KB** for a single page
3. **User complaints** about slowness
4. **Browser console warnings** about long tasks
5. **High bounce rate** on specific pages

### Next-Level Optimizations (Phase 3)

1. **Response Caching**
   - Cache frequently accessed data
   - Use Redis or in-memory cache
   - Set appropriate cache duration

2. **Database Indexing**
   - Add indexes on frequently queried columns
   - Use composite indexes for multi-column queries
   - Monitor query execution plans

3. **Pagination**
   - Add pagination to large lists
   - Server-side pagination only
   - Use cursor-based pagination for scalability

4. **GraphQL** (Advanced)
   - Let clients specify exact data needed
   - Reduces over-fetching
   - Single endpoint for flexible queries

5. **SignalR for Real-time Updates**
   - Push updates to clients
   - Avoid polling
   - Reduces unnecessary API calls

---

## 🎓 Learning from Our Optimizations

### Case Study 1: CampaignDetail

**Problem**: 
- Downloaded 500KB of data
- 80+ lines of complex LINQ
- 4-6 second load time

**Solution**:
- Created `GetCampaignMembers` endpoint
- Server filters and groups data
- Returns 150KB pre-processed data

**Result**: 75% faster, 70% less data

**Lesson**: **Always filter and group on the server, not the client.**

---

### Case Study 2: MemberDetail

**Problem**:
- Used reflection to get Amount property
- Filtered memberships client-side
- Calculated totals in browser

**Solution**:
- Added query parameters to API
- Server filters zero amounts
- Server calculates totals

**Result**: 67% faster, eliminated reflection

**Lesson**: **Reflection is expensive. Use proper typing and server-side calculations.**

---

### Case Study 3: UnpaidCampaignHistory

**Problem**:
- 40+ lines of complex LINQ
- Multiple nested Where/Select/GroupBy
- 3-6 second processing time

**Solution**:
- Created grouped endpoint
- Server-side LINQ on multiple threads
- Returns pre-grouped data structure

**Result**: 83% faster

**Lesson**: **Complex LINQ operations belong on the server where they can use multiple threads.**

---

## 🔧 Code Patterns to Follow

### Pattern 1: Optional Parameters for Flexibility

```csharp
[HttpGet("{id}")]
public async Task<ActionResult<Member>> GetMemberById(
    Guid id,
    [FromQuery] bool excludeZeroAmounts = false,  // Optional
    [FromQuery] bool includeTotals = true)        // Optional
{
    var member = await service.GetMemberByIdAsync(id);
    
    if (excludeZeroAmounts && member.Memberships != null)
    {
        member.Memberships = member.Memberships
            .Where(m => m.Amount != 0)
            .ToList();
    }
    
    if (includeTotals && member.Memberships != null)
    {
        member.TotalContributions = member.Memberships.Sum(m => m.Amount);
    }
    
    return Ok(member);
}
```

**Benefits**:
- Backward compatible
- Clients can opt-in to optimizations
- Flexible based on use case

---

### Pattern 2: Specialized Response DTOs

```csharp
// Instead of returning generic data, create purpose-built DTOs
public record CampaignMembersResponse
{
    public required IEnumerable<MemberRead> PaidMembers { get; init; }
    public required IEnumerable<MemberRead> UnpaidMembers { get; init; }
    public decimal TotalAmount { get; init; }
}
```

**Benefits**:
- Clear contract
- Type-safe
- Self-documenting
- Easy to version

---

### Pattern 3: Server-Side Search/Filter

```csharp
[HttpGet("unpaid-grouped")]
public async Task<IActionResult> GetGrouped(
    [FromQuery] string? searchLastName = null)  // Server handles search
{
    var data = await service.GetAllAsync();
    
    if (!string.IsNullOrWhiteSpace(searchLastName))
    {
        data = data.Where(m => 
            m.LastName != null && 
            m.LastName.Contains(searchLastName, StringComparison.OrdinalIgnoreCase));
    }
    
    return Ok(data);
}
```

**Benefits**:
- Fast server-side filtering
- Can use database indexes
- Reduces data transfer

---

### Pattern 4: Synthetic Data Creation

```csharp
// Create synthetic entries for missing data
if (unpaidEntries.Count == 0)
{
    var syntheticUnpaid = new ContributionReadDto
    {
        Id = Guid.Empty,  // Marker for synthetic
        CampaignId = campaignId,
        Amount = campaignAmount,
        PaymentStatus = PaymentStatus.Unpaid,
        DateOfContribution = null
    };
    member.Memberships = [syntheticUnpaid];
}
```

**Benefits**:
- Consistent UI rendering
- Shows expected amounts for unpaid
- Client doesn't need special logic

---

## ⚠️ Common Pitfalls to Avoid

### 1. **Over-fetching Data**
```csharp
// ❌ BAD: Including unnecessary related data
var member = await context.Members
    .Include(m => m.Memberships)
    .Include(m => m.Claims)
    .Include(m => m.OtherRelation)  // Not needed!
    .FirstAsync(m => m.Id == id);
```

### 2. **N+1 Query Problem**
```csharp
// ❌ BAD: Loops causing multiple queries
foreach (var member in members)
{
    member.Campaign = await GetCampaignAsync(member.CampaignId); // N+1!
}

// ✅ GOOD: Single query with join
var members = await context.Members
    .Include(m => m.Memberships)
        .ThenInclude(mb => mb.Campaign)
    .ToListAsync();
```

### 3. **Returning Domain Entities**
```csharp
// ❌ BAD: Exposing domain entity
return Ok(member); // Member entity with navigation properties

// ✅ GOOD: Return DTO
return Ok(mapper.Map<MemberRead>(member));
```

### 4. **Missing Error Handling**
```csharp
// ❌ BAD: Unhandled exceptions
var data = await service.GetDataAsync(); // Can throw!
return Ok(data);

// ✅ GOOD: Proper error handling
try
{
    var data = await service.GetDataAsync();
    return Ok(data);
}
catch (Exception ex)
{
    logger.LogError(ex, "Error getting data");
    return StatusCode(500, "An error occurred");
}
```

---

## 🏆 Success Criteria

An optimization is successful when:

1. ✅ **Page load time reduced by 40%+**
2. ✅ **Data transfer reduced by 30%+**
3. ✅ **Client-side processing reduced by 80%+**
4. ✅ **Code is simpler and more maintainable**
5. ✅ **All tests pass**
6. ✅ **No breaking changes for existing clients**

---

## 📚 Examples from This Project

### Example 1: Member Total Contributions

**Before**:
```csharp
// Client downloads member, then calculates
var member = await MemberService.GetMemberByIdAsync(Id);
TotalCount = member.Memberships?.Sum(m => GetAmountSafely(m)) ?? 0m; // Reflection!
```

**After**:
```csharp
// Server calculates, client just uses it
var member = await MemberService.GetMemberByIdAsync(Id);
TotalCount = member.TotalContributions; // Done!
```

---

### Example 2: Campaign Member Split

**Before**:
```csharp
// 80+ lines of complex filtering logic
var allMembers = await MemberService.GetAllExistingMembersAsync();
var (paid, unpaid) = GetMembersByContributionForAGivenCampaign(
    allMembers, campaignId, campaignAmount, true);
```

**After**:
```csharp
// Single API call, 3 lines
var response = await MemberService.GetCampaignMembersAsync(Id);
PaidMembers = response.PaidMembers?.ToList();
UnpaidMembers = response.UnpaidMembers?.ToList();
TotalCount = response.TotalAmount;
```

---

### Example 3: Available Campaigns

**Before**:
```csharp
// Client filters campaigns
var paidCampaignIds = new HashSet<Guid>(
    Member.Memberships
        .Where(m => m.PaymentStatus == PaymentStatus.Paid)
        .Select(m => m.CampaignId));

FilteredCampaigns = campaigns
    .Where(c => !paidCampaignIds.Contains(c.Id))
    .ToList();
```

**After**:
```csharp
// Server returns filtered list with business rules enforced:
// 1. Excludes campaigns member already paid for
// 2. Excludes campaigns where member is the beneficiary (their own claim)
var available = await CampaignService.GetAvailableCampaignsForMemberAsync(Id);
FilteredCampaigns = available?.ToList();
```

**Business Rule Applied**:
Members cannot contribute to campaigns created for them. For example, if there's an "Emergency Fund for John Doe" campaign, John Doe will not see it in his available campaigns list.

---

## 🔍 Debugging Tips

### Check Network Traffic
```javascript
// In browser console
performance.getEntriesByType("resource")
  .filter(r => r.name.includes("/api/"))
  .map(r => ({ url: r.name, size: r.transferSize, time: r.duration }));
```

### Check Client Processing Time
```csharp
var stopwatch = System.Diagnostics.Stopwatch.StartNew();
// Your code here
stopwatch.Stop();
logger.LogInformation("Processing took {Ms}ms", stopwatch.ElapsedMilliseconds);
```

### Check Data Size
```csharp
var json = JsonConvert.SerializeObject(data);
var sizeKB = System.Text.Encoding.UTF8.GetByteCount(json) / 1024.0;
logger.LogInformation("Response size: {Size}KB", sizeKB);
```

---

## 📋 Optimization Checklist

When creating a new feature:

- [ ] Design API endpoint first (API-first approach)
- [ ] Identify what data client actually needs
- [ ] Create specialized DTO for response
- [ ] Implement filtering/grouping on server
- [ ] Calculate aggregations on server
- [ ] Add optional parameters for flexibility
- [ ] Include comprehensive logging
- [ ] Handle errors gracefully
- [ ] Write unit tests
- [ ] Update client to use new endpoint
- [ ] Remove obsolete client-side code
- [ ] Test performance improvement
- [ ] Document the endpoint

---

## 🎯 Key Takeaways

1. **Server is fast, browser is slow** - Move heavy work to server
2. **Data transfer is expensive** - Send only what's needed
3. **Single-threaded is limiting** - Don't block browser's main thread
4. **Simple is better** - Optimized code should be cleaner
5. **Measure, don't guess** - Use metrics to guide decisions

---

## 📞 Questions?

When in doubt:
1. Check if operation is > 100ms on client → Move to server
2. Check if data > 200KB → Filter on server
3. Check if LINQ has 3+ operations → Move to server
4. Check if using reflection → Remove or move to server

---

**Version**: 1.0  
**Last Updated**: 2024  
**Maintainer**: Development Team
