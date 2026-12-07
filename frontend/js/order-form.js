import { getCurrentUserId } from './auth.js';
import { getProductsInOrder, clearProductsInOrder, updateOrderItemsListExport } from './products.js';
import { showOrders, pollOrderStatus } from './orders.js';

const API_URL = "https://ordersystem-f47k.onrender.com";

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
            // Refresh orders display, then wait for the order to reach a final status
            showOrders(userId, API_URL);
            pollOrderStatus(data.orderId, API_URL);
        } else {
            alert(`Failed to create order: ${data.error}`);
        }
    } catch (error) {
        console.error('Error:', error);
        alert('Network error while creating order');
    }
}
