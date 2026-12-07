// Main entry point - imports all modules
import './auth.js';
import './products.js';
import './order-form.js';
import './orders.js';
import './order-items.js';
import './admin.js';

import { getCurrentUserId, getCurrentUserRole } from './auth.js';
import { showOrders } from './orders.js';
import { showAdminButton } from './admin.js';

const API_URL = "https://ordersystem-f47k.onrender.com";

// Orders functionality
document.getElementById("show-order-list-btn").addEventListener("click", () => {
    const userId = getCurrentUserId();
    if (userId) {
        showOrders(userId, API_URL);
    } else {
        alert('Please login first!');
    }
});

// Initialize admin button visibility based on role
const initAdminButton = () => {
    const role = getCurrentUserRole();
    if (role) {
        showAdminButton(role);
    }
};

// Watch for changes to user info to update admin button
const observer = new MutationObserver(() => {
    initAdminButton();
});

// Start observing the user-info element
const userInfoElement = document.getElementById('user-info');
if (userInfoElement) {
    observer.observe(userInfoElement, { attributes: true, childList: true });
}

