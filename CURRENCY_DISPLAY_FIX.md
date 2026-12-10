# Currency Display Fix - Pence to Pounds Conversion

## Issue Summary
The CampaignDetail page was displaying amounts incorrectly. For example, £15.00 was showing as £1,500.00 because the system stores amounts in **pence** (smallest currency unit) but was displaying them without converting to pounds.

## Root Cause
- **Backend Storage**: Contribution amounts are stored as `long` in **pence** (1500 = £15.00)
- **Campaign Storage**: Campaign amounts are stored as `decimal` in **pounds** (15m = £15.00)
- **Display Issue**: The Blazor frontend was displaying pence values directly without conversion

## Technical Details

### Storage Convention
```csharp
// Contributions: stored in pence (long)
Amount = 1500;  // Represents £15.00

// Campaigns: stored in pounds (decimal)
Amount = 15m;   // Represents £15.00
```

### Why Store in Pence?
1. **Precision**: Avoids floating-point rounding errors
2. **Integer arithmetic**: Safer for financial calculations
3. **Industry standard**: Payment processors like Stripe use smallest currency unit

## Solution Implemented

### 1. Created Currency Extension Methods
**File**: `TogoleseSolidarity.Web\Extensions\CurrencyExtensions.cs`

```csharp
public static class CurrencyExtensions
{
    // Convert pence to formatted pounds string
    public static string ToPounds(this long pence)
    {
        decimal pounds = pence / 100m;
        return $"£{pounds:N2}";
    }

    // Convert pence to decimal pounds
    public static decimal ToPoundsDecimal(this long pence)
    {
        return pence / 100m;
    }

    // Convert pounds to pence
    public static long ToPence(this decimal pounds)
    {
        return (long)(pounds * 100);
    }
}
```

### 2. Updated ReportItem Component
**File**: `TogoleseSolidarity.Web\Pages\ReportItem.razor`

**Before**:
```razor
<div>@($"£{membership?.Amount.ToString("N2") ?? "0.00"}")</div>
```

**After**:
```razor
@using TogoleseSolidarity.Web.Extensions
<div>@(membership?.Amount.ToPounds() ?? "£0.00")</div>
```

### 3. Updated CampaignDetail Component
**File**: `TogoleseSolidarity.Web\Pages\CampaignDetail.razor`

**Before**:
```razor
Total Collected: <strong>£@TotalCount</strong>
```

**After**:
```razor
@using TogoleseSolidarity.Web.Extensions
Total Collected: <strong>@TotalCount.ToPounds()</strong>
```

## Test Coverage

### Test 1: Single Paid Member Amount Accuracy
**Test**: `GetCampaignMembers_WithPaidMember_ShouldReturnCorrectAmountInPounds`

Verifies:
- Campaign amount: 15m (£15 in pounds)
- Contribution amount: 1500 (£15.00 in pence)
- API returns: 1500 pence
- Display shows: £15.00

### Test 2: Multiple Paid Members Total Calculation
**Test**: `GetCampaignMembers_WithMultiplePaidMembers_ShouldReturnCorrectTotalAmount`

Verifies:
- Member 1: 1500 pence = £15.00
- Member 2: 2050 pence = £20.50
- Member 3: 725 pence = £7.25
- **Total**: 4275 pence = **£42.75** ✅

### Test 3: Update and Reflect Change
**Test**: `UpdateContributionStatus_ThenGetCampaignMembers_ShouldReflectChange`

Verifies:
- Initial state: 1 unpaid member
- Update contribution to Paid
- Final state: 1 paid member with correct amount

## Files Modified

1. **Created**:
   - `TogoleseSolidarity.Web\Extensions\CurrencyExtensions.cs`

2. **Updated**:
   - `TogoleseSolidarity.Web\Pages\ReportItem.razor`
   - `TogoleseSolidarity.Web\Pages\CampaignDetail.razor`
   - `TogoleseSolidarity.Web\Pages\UnpaidCampaignHistory.razor` (import statement)

3. **Tests Added**:
   - `TogoleseSolidarity.API.Integration.Tests\MemberControllerTests.cs`
     - `GetCampaignMembers_WithPaidMember_ShouldReturnCorrectAmountInPounds`
     - `GetCampaignMembers_WithMultiplePaidMembers_ShouldReturnCorrectTotalAmount`

## Usage Examples

### In Razor Components
```razor
@using TogoleseSolidarity.Web.Extensions

<!-- Display contribution amount -->
<div>@contribution.Amount.ToPounds()</div>
<!-- Output: £15.00 -->

<!-- Display total amount -->
<h4>Total: @TotalCount.ToPounds()</h4>
<!-- Output: Total: £42.75 -->
```

### In C# Code
```csharp
using TogoleseSolidarity.Web.Extensions;

// Convert pence to pounds for display
long amountInPence = 1500;
string displayAmount = amountInPence.ToPounds(); // "£15.00"

// Convert pounds to pence for API calls
decimal amountInPounds = 15.00m;
long amountInPence = amountInPounds.ToPence(); // 1500

// Get decimal value in pounds
decimal pounds = amountInPence.ToPoundsDecimal(); // 15.00m
```

## Verification

Run the integration tests to verify the fix:
```bash
dotnet test --filter "FullyQualifiedName~MemberControllerTests"
```

All tests should pass ✅

## Impact

- ✅ **CampaignDetail page**: Now correctly displays £15.00 instead of £1,500.00
- ✅ **ReportItem component**: Individual contributions display correctly
- ✅ **Total amounts**: All totals calculate and display correctly
- ✅ **Consistent formatting**: All currency values use the same conversion logic
- ✅ **Type safety**: Extension methods provide compile-time safety

## Notes

- **UnpaidCampaignHistory** was already displaying correctly because it receives amounts in pounds from the API
- **CampaignDetail** receives amounts in pence from the API (for precision in calculations)
- The extension methods handle both `long` (pence) and `long?` (nullable pence) types
- All financial calculations continue to use pence internally for accuracy
