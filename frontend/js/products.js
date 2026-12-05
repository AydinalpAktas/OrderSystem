import { TEST_PRODUCTS } from './for-test.js';

// TODO: TEST DATA - See for-test.js lines 14-45
const API_URL = "http://localhost:3000";

let productsInOrder = [];

document.getElementById("show-product-list-btn").addEventListener("click", showProducts);

async function showProducts() {
    // TODO: TEST DATA - See for-test.js lines 14-45
    // Replace with API call after backend implementation
    renderProducts(TEST_PRODUCTS);

    /* Original API call (uncomment after backend implementation):
    try {
        const response = await fetch(`${API_URL}/api/products`);
        const data = await response.json();

        if (response.ok) {
            renderProducts(data.products);
        } else {
            console.error('Error:', data.error);
        }
    } catch (error) {
        console.error('Error:', error);
    }
    */
}

function renderProducts(products) {
    const productsTable = document.getElementById('products-table');
    const productsBody = document.getElementById('products-body');
    const showBtn = document.getElementById('show-product-list-btn');
    const productsControls = document.getElementById('products-controls');

    if (productsTable.style.display === 'none') {
        productsTable.style.display = 'table';
        productsControls.style.display = 'block';
        showBtn.textContent = 'v Products';
        productsBody.innerHTML = products.map(product => {
            const inOrder = productsInOrder.find(item => item.productId === product.productId);
            const quantity = inOrder ? inOrder.amount : 1;
            return `
            <tr data-product-id="${product.productId}" ${inOrder ? 'class="selected"' : ''}>
                <td>
                    <input type="checkbox"
                           class="product-checkbox"
                           data-product-id="${product.productId}"
                           data-product-name="${product.productName}"
                           data-product-price="${product.currentPrice}"
                           ${inOrder ? 'checked' : ''}
                           onchange="handleProductCheckbox(this)">
                </td>
                <td>${product.productName}</td>
                <td>${product.currentPrice} ₺</td>
                <td>${product.stock}</td>
                <td>
                    <input type="number"
                           class="product-quantity"
                           data-product-id="${product.productId}"
                           value="${quantity}"
                           min="1"
                           max="${product.stock}"
                           ${!inOrder ? 'disabled' : ''}
                           onchange="handleQuantityChange(this)">
                </td>
            </tr>
        `}).join("");
    } else {
        productsTable.style.display = 'none';
        productsControls.style.display = 'none';
        showBtn.textContent = '> Products';
    }
}

window.handleProductCheckbox = function(checkbox) {
    const productId = parseInt(checkbox.dataset.productId);
    const productName = checkbox.dataset.productName;
    const productPrice = parseFloat(checkbox.dataset.productPrice);
    const quantityInput = document.querySelector(`.product-quantity[data-product-id="${productId}"]`);
    const row = checkbox.closest('tr');

    if (checkbox.checked) {
        // Add product to order
        const existingItem = productsInOrder.find(item => item.productId === productId);
        if (existingItem) {
            existingItem.amount = parseInt(quantityInput.value);
        } else {
            productsInOrder.push({
                productId,
                productName,
                unitPrice: productPrice,
                amount: parseInt(quantityInput.value)
            });
        }
        quantityInput.disabled = false;
        row.classList.add('selected');
    } else {
        // Remove product from order
        const index = productsInOrder.findIndex(item => item.productId === productId);
        if (index > -1) {
            productsInOrder.splice(index, 1);
        }
        quantityInput.disabled = true;
        quantityInput.value = 1; // Reset quantity to 1 when deselected
        row.classList.remove('selected');
    }

    updateOrderItemsList();
};

window.handleQuantityChange = function(quantityInput) {
    const productId = parseInt(quantityInput.dataset.productId);
    const quantity = parseInt(quantityInput.value);

    const item = productsInOrder.find(item => item.productId === productId);
    if (item) {
        item.amount = quantity;
    }

    updateOrderItemsList();
};

function updateOrderItemsList() {
    const orderItemsList = document.getElementById('order-items-list');
    const total = productsInOrder.reduce((sum, item) => sum + (item.unitPrice * item.amount), 0);
    document.getElementById('order-cost').textContent = total;

    if (productsInOrder.length === 0) {
        orderItemsList.innerHTML = '<li style="color: #666;">No products selected</li>';
    } else {
        orderItemsList.innerHTML = productsInOrder.map(item => `
            <li>
                ${item.productName} - ${item.amount} x ${item.unitPrice} ₺ = ${item.amount * item.unitPrice} ₺
            </li>
        `).join("");
    }
}

export function getProductsInOrder() {
    return productsInOrder;
}

export function clearProductsInOrder() {
    productsInOrder = [];
    updateOrderItemsList();
    // Re-render products table to reset checkbox states if visible
    const productsTable = document.getElementById('products-table');
    if (productsTable.style.display !== 'none') {
        renderProducts(TEST_PRODUCTS);
    }
}

export function updateOrderItemsListExport() {
    updateOrderItemsList();
}
