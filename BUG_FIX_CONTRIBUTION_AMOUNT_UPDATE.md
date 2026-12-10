# Bug Fix: Incorrect Total Amount Calculation When Updating Existing Contributions

## Issue Summary
When marking existing contributions as paid in the CampaignDetail UI, the total amount was incorrectly calculated. For example:
- **1st payment** (£15): Total showed **15 pence** instead of **1500 pence**
- **2nd payment** (£15): Total showed **1515 pence** instead of **3000 pence**
- **3rd payment** (£15): Total showed **1530 pence** instead of **4500 pence**

## Root Cause Analysis

### The Problem
The `UpdateContributionStatus` endpoint had different logic for:
1. **Creating new contributions**: ✅ Correctly set all fields including Amount
2. **Updating existing contributions**: ❌ Only updated PaymentStatus, **ignored Amount**

### The Code Path

**When updating an existing contribution** (MemberController.cs, line 358):
```csharp
// OLD CODE - WRONG ❌
else if (dto.PaymentStatus == PaymentStatus.Paid && contribution.PaymentStatus != PaymentStatus.Paid)
{
    logger.LogInformation("Marking contribution {ContributionId} as paid", dto.ContributionId);
    await membershipService.MarkContributionAsPaidAsync(dto.ContributionId);
}
```

**MarkContributionAsPaidAsync** (MembershipRepository.cs, line 55):
```csharp
// OLD CODE - WRONG ❌
public async Task MarkContributionAsPaidAsync(Guid contributionId)
{
    Contribution? contribution = await dbContext.Contributions.FindAsync(contributionId);
    if (contribution != null)
    {
        contribution.PaymentStatus = PaymentStatus.Paid;  // ❌ Only updates status
        await dbContext.SaveChangesAsync();
    }
}
```

### Why This Caused the Bug

When contributions were created initially (e.g., from seed data or as "synthetic unpaid"), they often had:
- **Amount = 15** (campaign amount in pounds, not pence)

When the user clicked "Pay £15.00", the frontend sent:
- **Amount = 1500** (correct amount in pence)

But the backend only updated the **PaymentStatus** and ignored the **Amount**, leaving it at 15 instead of 1500.

## The Fix

### 1. Created New Repository Method
**File**: `TogoleseAssociationSystem.Infrastructure\Repositories\MembershipRepository.cs`

```csharp
public async Task UpdateMembershipAsync(Contribution membership)
{
    if (membership is null)
    {
        return;
    }
    
    dbContext.Contributions.Update(membership);
    await SaveChangesAsync();
}
```

### 2. Added Service Layer Method
**File**: `TogoleseAssociationSystem.Application\Services\MembershipService.cs`

```csharp
public async Task UpdateMembershipAsync(Contribution membership)
{
    await membershipRepository.UpdateMembershipAsync(membership);
}
```

### 3. Updated Controller to Use New Method
**File**: `TogolesAssociationSystem.API\Controllers\MemberController.cs`

```csharp
// NEW CODE - CORRECT ✅
else if (dto.PaymentStatus == PaymentStatus.Paid && contribution.PaymentStatus != PaymentStatus.Paid)
{
    // Update existing contribution to Paid status with the correct amount
    logger.LogInformation("Marking contribution {ContributionId} as paid with amount {Amount}", 
        dto.ContributionId, dto.Amount);
    
    contribution.PaymentStatus = PaymentStatus.Paid;
    contribution.Amount = dto.Amount ?? contribution.Amount;  // ✅ Update amount
    contribution.DateOfContribution = dto.DateOfContribution;  // ✅ Update date
    if (!string.IsNullOrEmpty(dto.Currency))
    {
        contribution.Currency = dto.Currency;  // ✅ Update currency
    }
    
    await membershipService.UpdateMembershipAsync(contribution);
}
```

## Files Modified

### Interfaces
1. `TogoleseAssociationSystem.Domain\Interfaces\IMembershipService.cs`
   - Added: `Task UpdateMembershipAsync(Contribution membership);`

2. `TogoleseAssociationSystem.Domain\Interfaces\IMembershipRepository.cs`
   - Added: `Task UpdateMembershipAsync(Contribution membership);`

### Implementation
3. `TogoleseAssociationSystem.Application\Services\MembershipService.cs`
   - Implemented: `UpdateMembershipAsync`

4. `TogoleseAssociationSystem.Infrastructure\Repositories\MembershipRepository.cs`
   - Implemented: `UpdateMembershipAsync`

5. `TogolesAssociationSystem.API\Controllers\MemberController.cs`
   - Updated: `UpdateContributionStatus` to update all fields

### Tests
6. `TogoleseSolidarity.API.Integration.Tests\MemberControllerTests.cs`
   - Added: `UpdateExistingContribution_ShouldUpdateAmountCorrectly` test

## Test Coverage

### New Test: UpdateExistingContribution_ShouldUpdateAmountCorrectly

**Scenario**: Tests the exact bug scenario
1. Create an existing contribution with **Amount = 15** (wrong - campaign amount in pounds)
2. Update it to Paid with **Amount = 1500** (correct - in pence)
3. Verify the amount is updated to **1500** (not left at 15)
4. Verify the API returns correct total **1500 pence** (£15.00)

**Result**: ✅ Test passes

## Expected Behavior After Fix

### Before Fix ❌
```
Campaign: 3 members × £15 each
1st payment: Total = 15 pence (£0.15) ❌
2nd payment: Total = 1515 pence (£15.15) ❌
3rd payment: Total = 1530 pence (£15.30) ❌
```

### After Fix ✅
```
Campaign: 3 members × £15 each
1st payment: Total = 1500 pence (£15.00) ✅
2nd payment: Total = 3000 pence (£30.00) ✅
3rd payment: Total = 4500 pence (£45.00) ✅
```

## Verification Steps

1. Run the integration test:
   ```bash
   dotnet test --filter "FullyQualifiedName~UpdateExistingContribution_ShouldUpdateAmountCorrectly"
   ```

2. Test in the UI:
   - Navigate to a campaign detail page
   - Mark members as paid one by one
   - Verify the total increases correctly by £15.00 each time

## Related Issues

This fix also addresses:
- Incorrect total amounts on CampaignDetail page
- Discrepancies between database amounts and displayed amounts
- Reports showing wrong totals when contributions are updated

## Impact

- ✅ **Fixes**: Total amount calculation when updating existing contributions
- ✅ **Maintains**: Existing functionality for creating new contributions
- ✅ **Improves**: Data consistency between Amount, PaymentStatus, and DateOfContribution
- ✅ **Adds**: Proper update method for contributions (was missing)
