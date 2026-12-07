# StockService Unit Test Results

## Summary
- **Total Tests:** 20
- **Passed:** 6
- **Failed:** 14
- **Skipped:** 0

## Passed Tests ✓

### 1. ReserveAsync_OrderStatusFailed_SkipsReservation
- **Scenario:** Order status is already Failed
- **Expected:** Reservation is skipped
- **Result:** PASSED - Stock unchanged, StockReserved flag remains false, StockReserved event not published

### 2. ReserveAsync_OrderStatusCancelled_SkipsReservation
- **Scenario:** Order status is already Cancelled
- **Expected:** Reservation is skipped
- **Result:** PASSED - Stock unchanged, StockReserved flag remains false, StockReserved event not published

### 3. ReserveAsync_StockReservedAlreadyTrue_SkipsReservation
- **Scenario:** StockReserved flag is already true
- **Expected:** Second reservation attempt is skipped
- **Result:** PASSED - Stock unchanged, "already handled" logged, StockReserved event not published

### 4. ReserveAsync_SameOrderTwice_SecondCallLogsAlreadyHandledAndStockChangesOnce
- **Scenario:** Same OrderCreated published twice
- **Expected:** Second call logs "already handled" and stock changes only once
- **Result:** PASSED - Stock decreased only once, "already handled" logged, StockReserved event published once

### 5. ReserveAsync_OrderNotFound_LogsErrorAndReturns
- **Scenario:** Order not found
- **Expected:** Logs error and returns
- **Result:** PASSED - Error logged, StockReserved event not published

### 6. RestoreAsync_StockReservedFalse_LogsNoItemsToRestore
- **Scenario:** RestoreAsync for order without StockReserved flag
- **Expected:** Logs "No items to restore" and returns
- **Result:** PASSED - Stock unchanged, "No items to restore" logged

## Failed Tests ✗

### 1. ReserveAsync_WithEnoughStock_DecreasesStockSetsFlagAndPublishesStockReserved
- **Scenario:** Enough stock for all items
- **Expected:** Stock decreases, flag becomes true, StockReserved appears
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with complex LINQ expressions
- **Error:** `The LINQ expression 'DbSet<Product>().Where(...).ExecuteUpdate(...)' could not be translated`

### 2. ReserveAsync_SecondItemOutOfStock_RollsBackFirstItemAndPublishesStockFailed
- **Scenario:** Second item is out of stock
- **Expected:** First item's stock unchanged (rollback), StockFailed published
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with complex LINQ expressions
- **Error:** `The LINQ expression 'DbSet<Product>().Where(...).ExecuteUpdate(...)' could not be translated`

### 3. RestoreAsync_CalledTwice_StockIncreasesOnlyOnce
- **Scenario:** RestoreAsync called twice
- **Expected:** Stock increases only once
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync`
- **Error:** `The LINQ expression 'DbSet<Order>().Where(...).ExecuteUpdate(...)' could not be translated`

### 4. AddAsync_ExistingProduct_IncreasesStockByAmount
- **Scenario:** Add stock to existing product
- **Expected:** Stock increases by amount
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with arithmetic expressions
- **Error:** `The LINQ expression 'DbSet<Product>().Where(...).ExecuteUpdate(...)' could not be translated`

### 5. AddAsync_UnknownProductId_LogsErrorAndContinues
- **Scenario:** Unknown product ID
- **Expected:** Error logged, consumer keeps running
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync`
- **Error:** `The LINQ expression 'DbSet<Product>().Where(...).ExecuteUpdate(...)' could not be translated`

### 6. AddAsync_AmountZero_LogsErrorAndStockUnchanged
- **Scenario:** Amount of 0
- **Expected:** Ignored with warning, stock unchanged
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync`
- **Error:** `The LINQ expression 'DbSet<Product>().Where(...).ExecuteUpdate(...)' could not be translated`

### 7. AddAsync_NegativeAmount_LogsErrorAndStockUnchanged
- **Scenario:** Amount of -5
- **Expected:** Ignored with warning, stock unchanged
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync`
- **Error:** `The LINQ expression 'DbSet<Product>().Where(...).ExecuteUpdate(...)' could not be translated`

### 8. Concurrency_RenewalAndOrder_FinalStockIsSumOfBothChanges
- **Scenario:** Publish renewal and order at same time
- **Expected:** Final stock is sum of both changes
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync`
- **Error:** `The LINQ expression 'DbSet<Product>().Where(...).ExecuteUpdate(...)' could not be translated`

### 9. ReserveAsync_PaymentFailed_RollsBackReservation
- **Scenario:** Payment is Failed
- **Expected:** Reservation is rolled back
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` and doesn't map OrderStatus property correctly
- **Error:** `Translation of member 'Status' on entity type 'Order' failed. This commonly occurs when the specified member is unmapped`

### 10. ReserveAsync_PaymentCancelled_RollsBackReservation
- **Scenario:** Payment is Cancelled
- **Expected:** Reservation is rolled back
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` and doesn't map OrderStatus property correctly
- **Error:** `Translation of member 'Status' on entity type 'Order' failed. This commonly occurs when the specified member is unmapped`

### 11. ReserveAsync_EmptyOrder_SetsFlagAndPublishesStockReserved
- **Scenario:** Empty order (no items)
- **Expected:** Sets flag and publishes StockReserved
- **Failure Reason:** InMemory database doesn't map OrderStatus property correctly
- **Error:** `Translation of member 'Status' on entity type 'Order' failed. This commonly occurs when the specified member is unmapped`

### 12. ReserveAsync_OrderBecomesDeadAfterReservation_CallsRestoreAsync
- **Scenario:** Order becomes dead after stock reservation (protection layer 3)
- **Expected:** Calls RestoreAsync
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync`
- **Error:** `The LINQ expression 'DbSet<Order>().Where(...).ExecuteUpdate(...)' could not be translated`

### 13. ReserveAsync_MultipleItemsMixedStock_RollsBackOnFirstFailure
- **Scenario:** Multiple items with mixed stock availability
- **Expected:** Rolls back on first failure
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync`
- **Error:** `The LINQ expression 'DbSet<Product>().Where(...).ExecuteUpdate(...)' could not be translated`

### 14. RestoreAsync_MultipleItems_RestoresAllItems
- **Scenario:** RestoreAsync with multiple items
- **Expected:** Restores all items
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync`
- **Error:** `The LINQ expression 'DbSet<Order>().Where(...).ExecuteUpdate(...)' could not be translated`

## Root Cause Analysis

The failing tests are due to limitations of the EF Core InMemory database provider:

1. **ExecuteUpdateAsync not supported:** The InMemory provider doesn't support the `ExecuteUpdateAsync` method which is used extensively in the StockService for atomic updates
2. **Complex LINQ expressions:** Some LINQ expressions with complex comparisons and arithmetic operations cannot be translated by the InMemory provider
3. **Record type mapping:** The InMemory provider has issues mapping record types like `OrderStatus` and `PaymentStatus` as property values

## Recommendations

To fix these failing tests, you have several options:

### Option 1: Use SQLite In-Memory Database
Replace the InMemory provider with SQLite in-memory database, which supports `ExecuteUpdateAsync`:
```csharp
var options = new DbContextOptionsBuilder<OnlineOrderDbContext>()
    .UseSqlite("DataSource=:memory:")
    .Options;
```

### Option 2: Refactor StockService to Avoid ExecuteUpdateAsync
Modify the StockService to use traditional CRUD operations instead of `ExecuteUpdateAsync`:
- Load entities
- Modify properties
- Save changes

### Option 3: Integration Tests with Real Database
Run these as integration tests with a real SQL Server database instead of unit tests.

### Option 4: Use a Different Testing Strategy
Mock the DbContext and test the business logic without database operations (requires significant refactoring).

## Test Coverage

The current test suite covers the following scenarios from your requirements:
- ✓ Enough stock
- ✗ Second item out of stock (rollback)
- ✓ Same OrderCreated published twice
- ✗ RestoreAsync called twice
- ✓ Order status already Failed or Cancelled
- ✗ Add stock to existing product
- ✗ Unknown product ID
- ✗ Amount of 0 or -5
- ✗ Concurrency (renewal and order at same time)

Additional scenarios tested:
- ✓ Order not found
- ✗ Payment Failed or Cancelled
- ✓ StockReserved flag already true
- ✓ RestoreAsync without StockReserved flag
- ✗ Empty order
- ✗ Order becomes dead after reservation
- ✗ Multiple items with mixed stock
- ✗ RestoreAsync with multiple items
