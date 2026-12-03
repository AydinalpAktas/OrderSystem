const API_URL = "http://localhost:3000"; // TODO: Change after deployment

let currentUserId = null;
let currentOrderIds = null;

async function showOrders(button) {
    let orders;
    const userId = 1; // For testing purposes change 1 to currentUserId when ready
    try {
        const res = await fetch(`${API_URL}/users/${userId}/orders`);
        orders = await res.json();
    } catch (error) {
        console.error(error);
        const exampleOrders = [
            {
                orderId: 1,
                address: "Example Address",
                cost: 100,
                status: "Created",
                date: "Example Date",
                items: [
                    {
                        name: "Example Item",
                        amount: 1,
                        price: 100
                    }
                ]
            },
            {
                orderId: 2,
                address: "Example Address 2",
                cost: 200,
                status: "Confirmed",
                date: "Example Date 2",
                items: [
                    {
                        name: "Example Item 2",
                        amount: 2,
                        price: 200
                    }
                ]
            }
        ];
        orders = exampleOrders;
        currentOrderIds = orders.map(order => order.orderId);
        //return;
    }

    if (orders.error) {
        document.getElementById("failure-message").textContent = orders.error;
        document.getElementById("failure-message").style.display = "block";
        return;
    }

    const ordersTableElement = document.getElementById("orders-table");
    const ordersBodyElement = document.getElementById("orders-body");

    if (ordersTableElement.style.display === 'none') {
        ordersTableElement.style.display = 'table';
        ordersBodyElement.innerHTML = orders.map(order => `
        <tr>
            <td>${order.address}</td>
            <td>${order.cost} ₺</td>
            <td>${order.date}</td>
            <td class="status-cell">
                <a class="status-color-${order.status}">●</a> ${order.status}
            </td>
            <td style="width: 50%; text-align: left">
            <div class="order-items-container">
                <button onclick="showOrderItems(this)" class="order-items-btn">> Items</button>
                <hr>
                <table id="order-items" class="order-items" style="display: none;">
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
                                <td>${item.name}</td>
                                <td>${item.amount}</td>
                                <td>${item.price}</td>
                            </tr>
                        `).join("")}
                    </tbody>
                </table>
            </div>
            </td>
        </tr>
        `).join("");
        button.textContent = 'v Orders';
    }
    else {
        ordersTableElement.style.display = 'none';
        button.textContent = '> Orders';
    }
}

function showOrderItems(button) {
    const orderItems = button.nextElementSibling.nextElementSibling;
    orderItems.style.display = orderItems.style.display === 'none' ? 'table' : 'none';
    button.textContent = button.textContent === '> Items' ? 'v Items' : '> Items';
}
