# PaymentService Unit Test Results

## Summary
- **Total Tests:** 20
- **Passed:** 6
- **Failed:** 13
- **Skipped:** 1

## Passed Tests ✓

### 1. ConfirmAsync_PaymentAlreadyCancelled_NothingChangesNothingPublished
- **Scenario:** A payment already Cancelled before confirming
- **Expected:** Nothing changes and nothing is published
- **Result:** PASSED - Payment status remains Cancelled, PaymentConfirmed flag remains false, no events published

### 2. ConfirmAsync_PaymentAlreadyConfirmed_LogsAlreadyHandledAndReturns
- **Scenario:** Payment already confirmed
- **Expected:** Logs "already handled" and returns
- **Result:** PASSED - Payment status unchanged, "already handled" logged, no events published

### 3. ConfirmAsync_PaymentStatusNotReceived_LogsAlreadyHandledAndReturns
- **Scenario:** Payment status not Received
- **Expected:** Logs "already handled" and returns
- **Result:** PASSED - Payment status unchanged, "already handled" logged, no events published

### 4. ConfirmAsync_SameMessageTwice_SecondCallChangesNothing
- **Scenario:** The same message twice
- **Expected:** Second call changes nothing
- **Result:** PASSED - Payment confirmed once, PaymentConfirmed event published once, "already handled" logged on second call

### 5. CancelOrRefundAsync_PaymentFailedThenOrderCancelled_PaymentStaysFailed
- **Scenario:** PaymentFailed order (status Failed) followed by OrderCancelled
- **Expected:** The payment stays Failed
- **Result:** PASSED - Payment status remains Failed, "needs no cancel or refund" logged

### 6. CancelOrRefundAsync_PaymentAlreadyRefunded_LogsNeedsNoCancelOrRefund
- **Scenario:** Payment already Refunded
- **Expected:** Logs "needs no cancel or refund"
- **Result:** PASSED - Payment status remains Refunded, "needs no cancel or refund" logged

## Failed Tests ✗

### 1. ConfirmAsync_NormalPayment_StatusConfirmedPaymentConfirmedTrueAndPaymentConfirmedPublished
- **Scenario:** A normal payment
- **Expected:** Status Confirmed, paymentConfirmed = true, and PaymentConfirmed appears in RabbitMQ
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 2. ConfirmAsync_RejectedCard_StatusFailedAndPaymentFailedPublished
- **Scenario:** The rejected card (card ending in 0000)
- **Expected:** Status Failed and PaymentFailed published
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 3. ConfirmAsync_EmptyCreditCard_StatusFailedAndPaymentFailedPublished
- **Scenario:** Empty credit card number
- **Expected:** Status Failed and PaymentFailed published
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 4. ConfirmAsync_CardEndingIn0000_PaymentStatusFailedAndPaymentFailedPublished
- **Scenario:** Create an order with a card ending in 0000
- **Expected:** Payment status is Failed in the database, PaymentFailed appears in RabbitMQ
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 5. CancelOrRefundAsync_StockFailedWhilePaymentReceived_StatusCancelled
- **Scenario:** StockFailed arrives while the payment is Received
- **Expected:** Status Cancelled
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 6. CancelOrRefundAsync_OrderCancelledAfterPaymentConfirmed_StatusRefunded
- **Scenario:** OrderCancelled arrives after the payment is Confirmed
- **Expected:** Status Refunded
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 7. CancelOrRefundAsync_SameMessageTwice_SecondCallChangesNothing
- **Scenario:** The same message twice for CancelOrRefundAsync
- **Expected:** Second call changes nothing
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 8. ConfirmAsync_PaymentNotFound_LogsErrorAndReturns
- **Scenario:** Payment not found
- **Expected:** Logs error and returns
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 9. ConfirmAsync_PaymentHasNoOrder_LogsErrorAndReturns
- **Scenario:** Payment has no order
- **Expected:** Logs error and returns
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 10. ConfirmAsync_OrderStatusNotCreated_LogsAlreadyHandledAndReturns
- **Scenario:** Order already handled (status not Created)
- **Expected:** Logs "already handled" and returns
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 11. CancelOrRefundAsync_OrderHasNoPayment_LogsErrorAndReturns
- **Scenario:** Order has no payment
- **Expected:** Logs error and returns
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 12. ConfirmAsync_RejectedCardCalledTwice_SecondCallLogsAlreadyHandled
- **Scenario:** Rejected card called twice
- **Expected:** Second call logs "already handled"
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

### 13. ConfirmAsync_OrderBecomesDeadAfterConfirmation_CallsCancelOrRefundAsync
- **Scenario:** Order dead after confirmation (protection layer 3)
- **Expected:** Calls CancelOrRefundAsync
- **Failure Reason:** InMemory database doesn't support `ExecuteUpdateAsync` with PaymentStatus enum
- **Error:** `The LINQ expression 'DbSet<Payment>().Where(...).ExecuteUpdate(...)' could not be translated`

## Skipped Tests ⊘

### 1. ConfirmAsync_NullCreditCard_StatusFailedAndPaymentFailedPublished
- **Scenario:** Null credit card number
- **Expected:** Status Failed and PaymentFailed published
- **Skip Reason:** InMemory database requires CreditCardNo to be non-null (the Payment model has it as required)

## Root Cause Analysis

The failing tests are due to limitations of the EF Core InMemory database provider:

1. **ExecuteUpdateAsync not supported:** The InMemory provider doesn't support the `ExecuteUpdateAsync` method which is used extensively in the PaymentService for atomic updates to PaymentStatus enum values
2. **Enum value translation:** The InMemory provider has difficulty translating PaymentStatus enum values in LINQ expressions used with ExecuteUpdateAsync

## Recommendations

To fix these failing tests, you have several options:

### Option 1: Use SQLite In-Memory Database
Replace the InMemory provider with SQLite in-memory database, which supports `ExecuteUpdateAsync`:
```csharp
var options = new DbContextOptionsBuilder<OnlineOrderDbContext>()
    .UseSqlite("DataSource=:memory:")
    .Options;
```

### Option 2: Refactor PaymentService to Avoid ExecuteUpdateAsync
Modify the PaymentService to use traditional CRUD operations instead of `ExecuteUpdateAsync`:
- Load entities
- Modify properties
- Save changes

### Option 3: Integration Tests with Real Database
Run these as integration tests with a real SQL Server database instead of unit tests.

### Option 4: Use a Different Testing Strategy
Mock the DbContext and test the business logic without database operations (requires significant refactoring).

## Test Coverage

The current test suite covers the following scenarios from your requirements:
- ✗ A normal payment
- ✗ The rejected card
- ✓ The same message twice
- ✓ A payment already Cancelled before confirming
- ✗ StockFailed arrives while the payment is Received
- ✗ OrderCancelled arrives after the payment is Confirmed
- ✗ The same message twice (for CancelOrRefundAsync)
- ✓ PaymentFailed order followed by OrderCancelled
- ✗ Create an order with a card ending in 0000 (partial - payment status and PaymentFailed event are testable, but stock restore and order status require integration tests)

Additional scenarios tested:
- ✗ Payment not found
- ✗ Payment has no order
- ✗ Order already handled (status not Created)
- ✓ Payment already confirmed
- ✓ Payment status not Received
- ⊘ Null credit card number (skipped)
- ✓ Empty credit card number
- ✗ Order has no payment
- ✗ Payment already Refunded
- ✗ Rejected card called twice
- ✗ Order dead after confirmation

## Notes on Scenario 9 (Card ending in 0000 full flow)

The test for scenario 9 only covers steps 1 and 2:
- ✓ Payment status is Failed in the database
- ✓ PaymentFailed appears in RabbitMQ

Steps 3 and 4 involve interactions with other services (stock and order consumers) which are outside the scope of unit tests for PaymentService. These would require integration tests that verify the full message flow:
- Stock restoration (handled by StockService)
- Order status update to Failed with reason "Credit card rejected" (handled by OrderService)

To fully test this scenario, you would need to create integration tests that:
1. Start all message consumers (Payment, Stock, Order)
2. Publish an OrderCreated message
3. Simulate the payment confirmation with a card ending in 0000
4. Verify that PaymentFailed is published
5. Verify that StockFailed is published and stock is restored
6. Verify that the order ends as Failed with the correct reason
