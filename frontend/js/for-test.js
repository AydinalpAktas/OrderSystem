// HARDCODED TEST DATA - Replace with API calls after backend implementation
// Lines in other files that use this data are marked with: // TODO: TEST DATA - See for-test.js line X

// Test User - Lines 5-11
export const TEST_USER = {
    userId: 1,
    email: "a@a",
    password: "123",
    userName: "Test User",
    role: "Customer"
};

// Test Products - Lines 14-45
export const TEST_PRODUCTS = [
    {
        productId: 1,
        productName: "Laptop",
        currentPrice: 1500,
        stock: 10
    },
    {
        productId: 2,
        productName: "Mouse",
        currentPrice: 50,
        stock: 50
    },
    {
        productId: 3,
        productName: "Keyboard",
        currentPrice: 100,
        stock: 30
    },
    {
        productId: 4,
        productName: "Monitor",
        currentPrice: 300,
        stock: 15
    },
    {
        productId: 5,
        productName: "Headphones",
        currentPrice: 80,
        stock: 25
    }
];

// Test Orders - Lines 48-109
export let TEST_ORDERS = [
    {
        orderId: 1,
        address: "123 Main St, Istanbul",
        status: "Completed",
        totalCost: 1600,
        failureReason: null,
        createdAt: "2026-12-01T10:00:00Z",
        items: [
            {
                productId: 1,
                productName: "Laptop",
                unitPrice: 1500,
                amount: 1
            },
            {
                productId: 2,
                productName: "Mouse",
                unitPrice: 50,
                amount: 2
            }
        ]
    },
    {
        orderId: 2,
        address: "456 Oak Ave, Ankara",
        status: "Confirmed",
        totalCost: 300,
        failureReason: null,
        createdAt: "2026-12-02T14:30:00Z",
        items: [
            {
                productId: 4,
                productName: "Monitor",
                unitPrice: 300,
                amount: 1
            }
        ]
    },
    {
        orderId: 3,
        address: "789 Pine Rd, Izmir",
        status: "Created",
        totalCost: 180,
        failureReason: null,
        createdAt: "2026-12-03T09:15:00Z",
        items: [
            {
                productId: 3,
                productName: "Keyboard",
                unitPrice: 100,
                amount: 1
            },
            {
                productId: 5,
                productName: "Headphones",
                unitPrice: 80,
                amount: 1
            }
        ]
    }
];

// Order counter for creating new orders - Lines 111-115
let nextOrderId = 4;
export function getNextOrderId() {
    return nextOrderId++;
}
