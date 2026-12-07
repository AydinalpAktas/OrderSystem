export function showOrderItems(button) {
    const orderItemsContainer = button.closest('.order-items-container');
    const orderItemsTable = orderItemsContainer.querySelector('.order-items');
    orderItemsTable.style.display = orderItemsTable.style.display === 'none' ? 'table' : 'none';
    button.textContent = button.textContent === '> Items' ? 'v Items' : '> Items';
}

window.showOrderItems = showOrderItems;