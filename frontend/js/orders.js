const DEFAULT_API_URL = "https://ordersystem-f47k.onrender.com";
let currentOrders = [];

function renderOrderRow(order) {
    const canCancel = order.status === 'Confirmed' || order.status === 'Created';
    const canComplete = order.status === 'Confirmed';
    const canEditAddress = order.status !== 'Completed' && order.status !== 'Cancelled' && order.status !== 'Failed';
    return `
        <tr>
            <td>
                <div class="address-cell">
                    <span class="address-text">${order.address}</span>
                    ${canEditAddress ? `<button onclick="changeAddress(${order.orderId})" class="change-address-btn">✎</button>` : ''}
                </div>
            </td>
            <td>${order.totalCost} ₺</td>
            <td>${new Date(order.createdAt).toLocaleString()}</td>
            <td class="status-cell">
                <div class="status-cell-content">
                    <span class="status-text"><a class="status-color-${order.status}">●</a> ${order.status}</span>
                    ${(canComplete || canCancel) ? `
                        <div class="status-actions">
                            ${canComplete ? `<button onclick="completeOrder(${order.orderId})" class="complete-order-btn-inline">Complete</button>` : ''}
                            ${canCancel ? `<button onclick="cancelOrder(${order.orderId})" class="cancel-order-btn-inline">Cancel</button>` : ''}
                        </div>
                    ` : ''}
                </div>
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
}

export async function showOrders(userId, API_URL = DEFAULT_API_URL) {
    const showBtn = document.getElementById("show-order-list-btn");
    const ordersTableElement = document.getElementById("orders-table");
    const ordersBodyElement = document.getElementById("orders-body");

    try {
        const response = await fetch(`${API_URL}/api/users/${userId}/orders`);
        const data = await response.json();

        if (response.ok) {
            currentOrders = data.orders;

            if (showBtn.textContent === '> Orders') {
                showBtn.textContent = 'v Orders';
            } else {
                showBtn.textContent = '> Orders';
            }

            handleOrdersTable(ordersTableElement, ordersBodyElement, currentOrders);
        } else {
            console.error('Error:', data.error);
            alert(`Failed to load orders: ${data.error}`);
        }
    } catch (error) {
        console.error('Error:', error);
        alert('Network error while loading orders');
    }
}

export function handleOrdersTable(ordersTableElement, ordersBodyElement, orders) {
    currentOrders = orders;
    if (ordersTableElement.style.display === 'none') {
        ordersTableElement.style.display = 'table';
        ordersBodyElement.innerHTML = orders.map(renderOrderRow).join("");
    } else {
        ordersTableElement.style.display = 'none';
    }
}

export async function getOrderStatus(orderId, API_URL = DEFAULT_API_URL) {
    try {
        const response = await fetch(`${API_URL}/api/orders/${orderId}`);
        const data = await response.json();

        if (response.ok) {
            const order = currentOrders.find(o => o.orderId === orderId);
            if (order) {
                order.status = data.status;
                refreshOrdersTable(currentOrders);
            }
            return data;
        }
        console.error('Error:', data.error);
        return null;
    } catch (error) {
        console.error('Error:', error);
        return null;
    }
}


export async function pollOrderStatus(orderId, API_URL = DEFAULT_API_URL) {
    const data = await getOrderStatus(orderId, API_URL);
    if (data) {
        await reloadVisibleOrders();
    }
    return data;
}

export function refreshOrdersTable(orders) {
    currentOrders = orders;
    const ordersTableElement = document.getElementById("orders-table");
    const ordersBodyElement = document.getElementById("orders-body");
    if (ordersTableElement.style.display !== 'none') {
        ordersBodyElement.innerHTML = orders.map(renderOrderRow).join("");
    }
}

async function reloadVisibleOrders() {
    const currentUserId = document.getElementById('user-display').textContent.match(/User ID: (\d+)/)?.[1];
    if (!currentUserId) return;

    const response = await fetch(`${DEFAULT_API_URL}/api/users/${currentUserId}/orders`);
    const data = await response.json();
    if (response.ok) {
        refreshOrdersTable(data.orders);
    }
}

window.cancelOrder = async function (orderId) {
    if (!confirm('Are you sure you want to cancel this order?')) {
        return;
    }

    try {
        const response = await fetch(`${DEFAULT_API_URL}/api/orders/${orderId}`, {
            method: 'PUT',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                status: 'Cancelled'
            })
        });

        const data = await response.json();

        if (response.ok) {
            alert(`Order ${orderId} has been cancelled`);
            await reloadVisibleOrders();
        } else {
            alert(`Failed to cancel order: ${data.error}`);
        }
    } catch (error) {
        console.error('Error:', error);
        alert('Network error while cancelling order');
    }
};

window.completeOrder = async function (orderId) {
    if (!confirm('Are you sure you want to complete this order?')) {
        return;
    }

    try {
        const response = await fetch(`${DEFAULT_API_URL}/api/orders/${orderId}`, {
            method: 'PUT',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                status: 'Completed'
            })
        });

        const data = await response.json();

        if (response.ok) {
            alert(`Order ${orderId} has been completed`);
            await reloadVisibleOrders();
        } else {
            alert(`Failed to complete order: ${data.error}`);
        }
    } catch (error) {
        console.error('Error:', error);
        alert('Network error while completing order');
    }
};

window.changeAddress = async function (orderId) {
    const order = currentOrders.find(o => o.orderId === orderId);
    const currentAddress = order ? order.address : '';
    const newAddress = prompt('Enter new address:', currentAddress);

    if (newAddress === null) {
        return;
    }

    if (newAddress.trim() === '') {
        alert('Address cannot be empty');
        return;
    }

    try {
        const response = await fetch(`${DEFAULT_API_URL}/api/orders/${orderId}`, {
            method: 'PUT',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                address: newAddress
            })
        });

        const data = await response.json();

        if (response.ok) {
            alert('Address updated successfully');
            await reloadVisibleOrders();
        } else {
            alert(`Failed to update address: ${data.error}`);
        }
    } catch (error) {
        console.error('Error:', error);
        alert('Network error while updating address');
    }
};
