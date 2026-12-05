import { TEST_ORDERS } from './for-test.js';

export async function showOrders(userId, API_URL) {
    const showBtn = document.getElementById("show-order-list-btn");
    const ordersTableElement = document.getElementById("orders-table");
    const ordersBodyElement = document.getElementById("orders-body");

    // TODO: TEST DATA - See for-test.js lines 48-109
    // Replace with API call after backend implementation
    const orders = TEST_ORDERS;

    if (showBtn.textContent === '> Orders') {
        showBtn.textContent = 'v Orders';
    } else {
        showBtn.textContent = '> Orders';
    }

    handleOrdersTable(ordersTableElement, ordersBodyElement, orders);

    /* Original API call (uncomment after backend implementation):
    try {
        const response = await fetch(`${API_URL}/api/users/${userId}/orders`);
        const data = await response.json();

        if (response.ok) {
            const orders = data.orders;

            if (showBtn.textContent === '> Orders') {
                showBtn.textContent = 'v Orders';
            } else {
                showBtn.textContent = '> Orders';
            }

            handleOrdersTable(ordersTableElement, ordersBodyElement, orders);
        } else {
            console.error('Error:', data.error);
            alert(`Failed to load orders: ${data.error}`);
        }
    } catch (error) {
        console.error('Error:', error);
        alert('Network error while loading orders');
    }
    */
}

export function handleOrdersTable(ordersTableElement, ordersBodyElement, orders) {
    if (ordersTableElement.style.display === 'none') {
        ordersTableElement.style.display = 'table';
        ordersBodyElement.innerHTML = orders.map(order => {
            const canCancel = order.status === 'Confirmed' || order.status === 'Created';
            return `
        <tr>
            <td>
                <div class="address-cell">
                    <span class="address-text">${order.address}</span>
                    <button onclick="changeAddress(${order.orderId}, '${order.address}')" class="change-address-btn">✎</button>
                </div>
            </td>
            <td>${order.totalCost} ₺</td>
            <td>${new Date(order.createdAt).toLocaleString()}</td>
            <td class="status-cell">
                <a class="status-color-${order.status}">●</a> ${order.status}
                ${canCancel ? `<button onclick="cancelOrder(${order.orderId})" class="cancel-order-btn-inline">Cancel</button>` : ''}
            </td>
            <td style="width: 50%; text-align: left">
            <div class="order-items-container">
                <button onclick="showOrderItems(this)" class="order-items-btn">> Items</button>
                <hr>
                <table class="order-items" style="display: none;">
                    <thead>
                        <tr>
                            <th>Item Name</th>
                            <th>Item Amount</th>
                            <th>Item Price</th>
                        </tr>
                    </thead>
                    <tbody>
                        ${order.items.map(item => `
                            <tr>
                                <td>${item.productName}</td>
                                <td>${item.amount}</td>
                                <td>${item.unitPrice} ₺</td>
                            </tr>
                        `).join("")}
                    </tbody>
                </table>
            </div>
            </td>
        </tr>
        `;
        }).join("");
    } else {
        ordersTableElement.style.display = 'none';
    }
}

export function refreshOrdersTable(orders) {
    const ordersTableElement = document.getElementById("orders-table");
    const ordersBodyElement = document.getElementById("orders-body");
    // Only update content if table is visible
    if (ordersTableElement.style.display !== 'none') {
        ordersBodyElement.innerHTML = orders.map(order => {
            const canCancel = order.status === 'Confirmed' || order.status === 'Created';
            return `
        <tr>
            <td>
                <div class="address-cell">
                    <span class="address-text">${order.address}</span>
                    <button onclick="changeAddress(${order.orderId}, '${order.address}')" class="change-address-btn">✎</button>
                </div>
            </td>
            <td>${order.totalCost} ₺</td>
            <td>${new Date(order.createdAt).toLocaleString()}</td>
            <td class="status-cell">
                <a class="status-color-${order.status}">●</a> ${order.status}
                ${canCancel ? `<button onclick="cancelOrder(${order.orderId})" class="cancel-order-btn-inline">Cancel</button>` : ''}
            </td>
            <td style="width: 50%; text-align: left">
            <div class="order-items-container">
                <button onclick="showOrderItems(this)" class="order-items-btn">> Items</button>
                <hr>
                <table class="order-items" style="display: none;">
                    <thead>
                        <tr>
                            <th>Item Name</th>
                            <th>Item Amount</th>
                            <th>Item Price</th>
                        </tr>
                    </thead>
                    <tbody>
                        ${order.items.map(item => `
                            <tr>
                                <td>${item.productName}</td>
                                <td>${item.amount}</td>
                                <td>${item.unitPrice} ₺</td>
                            </tr>
                        `).join("")}
                    </tbody>
                </table>
            </div>
            </td>
        </tr>
        `;
        }).join("");
    }
}

window.cancelOrder = async function(orderId) {
    if (!confirm('Are you sure you want to cancel this order?')) {
        return;
    }

    // TODO: TEST DATA - Update local TEST_ORDERS to simulate cancellation
    // Replace with API call after backend implementation
    const order = TEST_ORDERS.find(o => o.orderId === orderId);
    if (order) {
        order.status = 'Cancelled';
        alert(`Order ${orderId} has been cancelled`);
        // Refresh the orders display without hiding the table
        refreshOrdersTable(TEST_ORDERS);
    }

    /* Original API call (uncomment after backend implementation):
    try {
        const response = await fetch(`${API_URL}/api/orders/${orderId}`, {
            method: 'PUT',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                status: 'Cancelled',
                address: order.address
            })
        });

        const data = await response.json();

        if (response.ok) {
            alert(`Order ${orderId} has been cancelled`);
            // Refresh the orders display by re-fetching orders
            // Note: Need to use refreshOrdersTable after fetching
        } else {
            alert(`Failed to cancel order: ${data.error}`);
        }
    } catch (error) {
        console.error('Error:', error);
        alert('Network error while cancelling order');
    }
    */
};

window.changeAddress = async function(orderId, currentAddress) {
    const newAddress = prompt('Enter new address:', currentAddress);

    if (newAddress === null) {
        // User cancelled
        return;
    }

    if (newAddress.trim() === '') {
        alert('Address cannot be empty');
        return;
    }

    // TODO: TEST DATA - Update local TEST_ORDERS to simulate address change
    // Replace with API call after backend implementation
    const order = TEST_ORDERS.find(o => o.orderId === orderId);
    if (order) {
        order.address = newAddress;
        alert(`Address updated successfully`);
        refreshOrdersTable(TEST_ORDERS);
    }

    /* Original API call (uncomment after backend implementation):
    try {
        const response = await fetch(`${API_URL}/api/orders/${orderId}`, {
            method: 'PUT',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                status: order.status,
                address: newAddress
            })
        });

        const data = await response.json();

        if (response.ok) {
            alert(`Address updated successfully`);
            refreshOrdersTable(orders);
        } else {
            alert(`Failed to update address: ${data.error}`);
        }
    } catch (error) {
        console.error('Error:', error);
        alert('Network error while updating address');
    }
    */
};