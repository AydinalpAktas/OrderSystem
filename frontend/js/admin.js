const API_URL = "https://ordersystem-f47k.onrender.com";

const adminSection = document.getElementById('admin-section');
const appSection = document.getElementById('app-section');

const productModal = document.getElementById('product-modal');
const productForm = document.getElementById('product-form');
const productModalTitle = document.getElementById('product-modal-title');
const closeProductModalBtn = productModal.querySelector('.close-modal');
const cancelProductBtn = document.getElementById('cancel-product-btn');

let currentEditingProductId = null;

// Automatically show and load admin dashboard for admin users
export function showAdminButton(role) {
    if (role === 'Admin') {
        appSection.style.display = 'none';
        adminSection.style.display = 'block';
        loadAdminProducts();
    }
}

// Load products for admin
async function loadAdminProducts() {
    try {
        const response = await fetch(`${API_URL}/api/products`);
        const data = await response.json();

        if (response.ok) {
            renderAdminProducts(data.products);
        } else {
            console.error('Error:', data.error);
        }
    } catch (error) {
        console.error('Error:', error);
    }
}

function renderAdminProducts(products) {
    const productsBody = document.getElementById('admin-products-body');
    productsBody.innerHTML = products.map(product => `
        <tr>
            <td>${product.productId}</td>
            <td>${product.productName}</td>
            <td>${product.currentPrice} ₺</td>
            <td>${product.stock}</td>
            <td>
                <div style="display: flex; align-items: center; justify-content: center; gap: 10px;">
                    <button onclick="editProduct(${product.productId})" class="change-address-btn">✎</button>
                    <button onclick="addStock(${product.productId})" class="cancel-order-btn-inline" style="margin-left: 0;">Add Stock</button>
                </div>
            </td>
        </tr>
    `).join("");
}

// Add new product
document.getElementById('add-product-btn').addEventListener('click', () => {
    currentEditingProductId = null;
    productModalTitle.textContent = 'Add New Product';
    productForm.reset();
    productModal.style.display = 'flex';
});

// Edit product
window.editProduct = async function (productId) {
    try {
        const response = await fetch(`${API_URL}/api/products`);
        const data = await response.json();

        if (response.ok) {
            const product = data.products.find(p => p.productId === productId);
            if (product) {
                currentEditingProductId = productId;
                productModalTitle.textContent = 'Edit Product';
                document.getElementById('product-id').value = productId;
                document.getElementById('product-name').value = product.productName;
                document.getElementById('product-price').value = product.currentPrice;
                document.getElementById('product-stock').value = product.stock;
                productModal.style.display = 'flex';
            }
        }
    } catch (error) {
        console.error('Error:', error);
    }
};

// Add stock to product
window.addStock = async function (productId) {
    const amount = prompt('Enter amount to add:', '10');

    if (amount === null || amount === '') {
        return;
    }

    try {
        const response = await fetch(`${API_URL}/api/products/${productId}/stock`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({ amount: parseInt(amount) })
        });

        if (response.ok) {
            alert('Stock added successfully');
            loadAdminProducts();
        } else {
            const data = await response.json();
            alert(`Failed to add stock: ${data.error}`);
        }
    } catch (error) {
        console.error('Error:', error);
        alert('Network error while adding stock');
    }
};

// Save product (create or update)
productForm.addEventListener('submit', async (e) => {
    e.preventDefault();

    const productName = document.getElementById('product-name').value;
    const currentPrice = parseFloat(document.getElementById('product-price').value);
    const stock = parseInt(document.getElementById('product-stock').value);

    if (currentEditingProductId) {
        // Update existing product
        try {
            const response = await fetch(`${API_URL}/api/products/${currentEditingProductId}`, {
                method: 'PUT',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    productName,
                    currentPrice,
                    stock
                })
            });

            const data = await response.json();

            if (response.ok) {
                alert('Product updated successfully');
                closeProductModal();
                loadAdminProducts();
            } else {
                alert(`Failed to update product: ${data.error}`);
            }
        } catch (error) {
            console.error('Error:', error);
            alert('Network error while updating product');
        }
    } else {
        // Create new product
        try {
            const response = await fetch(`${API_URL}/api/products`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    productName,
                    currentPrice,
                    stock
                })
            });

            const data = await response.json();

            if (response.ok) {
                alert('Product created successfully');
                closeProductModal();
                loadAdminProducts();
            } else {
                alert(`Failed to create product: ${data.error}`);
            }
        } catch (error) {
            console.error('Error:', error);
            alert('Network error while creating product');
        }
    }
});

// Close product modal
closeProductModalBtn.addEventListener('click', closeProductModal);
cancelProductBtn.addEventListener('click', closeProductModal);

function closeProductModal() {
    productModal.style.display = 'none';
    productForm.reset();
    currentEditingProductId = null;
}

// Close modal when clicking outside
window.addEventListener('click', (e) => {
    if (e.target === productModal) {
        closeProductModal();
    }
});


