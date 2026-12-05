// Main entry point - imports all modules
import './auth.js';
import './products.js';
import './order-form.js';
import './orders.js';
import './order-items.js';

import { getCurrentUserId } from './auth.js';
import { showOrders } from './orders.js';

const API_URL = "http://localhost:3000";

// Orders functionality
document.getElementById("show-order-list-btn").addEventListener("click", () => {
    const userId = getCurrentUserId();
    if (userId) {
        showOrders(userId, API_URL);
    } else {
        alert('Please login first!');
    }
});

