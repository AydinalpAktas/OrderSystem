import { getCurrentUserId } from './auth.js';
import { getProductsInOrder, clearProductsInOrder, updateOrderItemsListExport } from './products.js';
import { showOrders, refreshOrdersTable } from './orders.js';
import { getNextOrderId, TEST_ORDERS } from './for-test.js';

// TODO: TEST DATA - See for-test.js lines 111-115
const API_URL = "http://localhost:3000";

const modal = document.getElementById('order-modal');
const createOrderBtn = document.getElementById('create-order-btn');
const closeBtn = document.querySelector('.close-modal');
const cancelBtn = document.getElementById('cancel-order-btn');

createOrderBtn.addEventListener("click", openOrderForm);
closeBtn.addEventListener("click", closeOrderForm);
cancelBtn.addEventListener("click", closeOrderForm);
document.getElementById("create-order-form").addEventListener("submit", createOrder);

// Close modal when clicking outside
window.addEventListener("click", (e) => {
    if (e.target === modal) {
        closeOrderForm();
    }
});

function openOrderForm() {
    const productsInOrder = getProductsInOrder();
    if (productsInOrder.length === 0) {
        alert('Please add products to your order first!');
        return;
    }
    modal.style.display = 'flex';
}

function closeOrderForm() {
    modal.style.display = 'none';
}

async function createOrder(e) {
    e.preventDefault();

    const userId = getCurrentUserId();
    const address = document.getElementById('order-address').value;
    const creditCardNo = document.getElementById('order-credit-card').value;
    const productsInOrder = getProductsInOrder();

    const orderData = {
        userId: userId,
        address: address,
        creditCardNo: creditCardNo,
        items: productsInOrder.map(item => ({
            productId: item.productId,
            amount: item.amount
        }))
    };

    // TODO: TEST DATA - See for-test.js lines 111-115
    // Replace with API call after backend implementation
    const newOrderId = getNextOrderId();
    const totalCost = productsInOrder.reduce((sum, item) => sum + (item.unitPrice * item.amount), 0);

    // Add new order to TEST_ORDERS
    const newOrder = {
        orderId: newOrderId,
        address: address,
        status: "Created",
        totalCost: totalCost,
        failureReason: null,
        createdAt: new Date().toISOString(),
        items: productsInOrder.map(item => ({
            productId: item.productId,
            productName: item.productName,
            unitPrice: item.unitPrice,
            amount: item.amount
        }))
    };
    TEST_ORDERS.unshift(newOrder);

    alert(`Order created successfully! Order ID: ${newOrderId}`);
    clearProductsInOrder();
    closeOrderForm();
    document.getElementById('create-order-form').reset();
    // Refresh orders table without toggling visibility
    refreshOrdersTable(TEST_ORDERS);

    /* Original API call (uncomment after backend implementation):
    try {
        const response = await fetch(`${API_URL}/api/orders`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify(orderData)
        });

        const data = await response.json();

        if (response.ok) {
            alert(`Order created successfully! Order ID: ${data.orderId}`);
            clearProductsInOrder();
            closeOrderForm();
            document.getElementById('create-order-form').reset();
            // Refresh orders table without toggling visibility
            refreshOrdersTable(orders);
        } else {
            alert(`Failed to create order: ${data.error}`);
        }
    } catch (error) {
        console.error('Error:', error);
        alert('Network error while creating order');
    }
    */
}
