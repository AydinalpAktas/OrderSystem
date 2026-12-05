# Test Data References

This document lists all files that use hardcoded test data from `for-test.js`.
After implementing the backend, uncomment the original API calls and remove the test data usage.

## Test Data File
**js/for-test.js** - Contains all hardcoded test data:
- Lines 5-11: TEST_USER (email: a@a, password: 123)
- Lines 14-45: TEST_PRODUCTS (5 products)
- Lines 48-109: TEST_ORDERS (3 orders, exported as `let` to allow modifications)
- Lines 111-115: getNextOrderId() function

## Files Using Test Data

### 1. js/auth.js
- **Line 4**: Import TEST_USER from for-test.js
- **Line 5**: TODO comment referencing for-test.js lines 5-11
- **Lines 59-86**: login() function uses TEST_USER (TODO comment on line 59)
- **Lines 98-119**: register() function uses TEST_USER (TODO comment on line 98)

### 2. js/products.js
- **Line 2**: Import TEST_PRODUCTS from for-test.js
- **Line 5**: TODO comment referencing for-test.js lines 14-45
- **Lines 10-29**: showProducts() function uses TEST_PRODUCTS (TODO comment on line 10)

### 3. js/orders.js
- **Line 2**: Import TEST_ORDERS from for-test.js
- **Lines 16-17**: showOrders() function uses TEST_ORDERS (TODO comment on line 16)
- **Lines 148-151**: cancelOrder() function uses TEST_ORDERS (TODO comment on line 148)
- **Lines 169-172**: changeAddress() function uses TEST_ORDERS (TODO comment on line 169)

### 4. js/order-form.js
- **Line 4**: Import getNextOrderId and TEST_ORDERS from for-test.js
- **Line 7**: TODO comment referencing for-test.js lines 111-115
- **Lines 58-59**: createOrder() function uses getNextOrderId (TODO comment on line 57)
- **Lines 62-72**: createOrder() function modifies TEST_ORDERS by adding new order (TODO comment on line 57)

## How to Remove Test Data After Backend Implementation

For each file:
1. Remove the import statement from for-test.js
2. Remove the TODO comment
3. Uncomment the original API call code block
4. Remove the test data implementation code

Example in auth.js login function:
```javascript
// REMOVE:
if (email === TEST_USER.email && password === TEST_USER.password) {
    currentUserId = TEST_USER.userId;
    currentUserRole = TEST_USER.role;
    showApp();
}

// UNCOMMENT:
try {
    const response = await fetch(`${API_URL}/api/auth/login`, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json'
        },
        body: JSON.stringify({ email, password })
    });
    // ... rest of the code
}
```
