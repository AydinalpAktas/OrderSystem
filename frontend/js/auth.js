const API_URL = "https://ordersystem-f47k.onrender.com";

let currentUserId = null;
let currentUserRole = null;

const authForm = document.getElementById('auth-form');
const authSubmit = document.getElementById('auth-submit');
const authSwitchBtn = document.getElementById('auth-switch-btn');
const authSwitchText = document.getElementById('auth-switch-text');
const authTitle = document.getElementById('auth-title');
const registerFields = document.getElementById('register-fields');
const registerTerms = document.getElementById('register-terms');
const disclaimerAccept = document.getElementById('disclaimer-accept');
const authError = document.getElementById('auth-error');
const authSection = document.getElementById('auth-section');
const appSection = document.getElementById('app-section');
const adminSection = document.getElementById('admin-section');
const userInfo = document.getElementById('user-info');
const userDisplay = document.getElementById('user-display');
const logoutBtn = document.getElementById('logout-btn');

let isLoginMode = true;

authSwitchBtn.addEventListener('click', () => {
    isLoginMode = !isLoginMode;
    if (isLoginMode) {
        authTitle.textContent = 'Login';
        authSubmit.textContent = 'Login';
        authSwitchText.textContent = "Don't have an account?";
        authSwitchBtn.textContent = 'Register';
        registerFields.style.display = 'none';
        registerTerms.style.display = 'none';
        document.getElementById('username').removeAttribute('required');
        disclaimerAccept.removeAttribute('required');
    } else {
        authTitle.textContent = 'Register';
        authSubmit.textContent = 'Register';
        authSwitchText.textContent = 'Already have an account?';
        authSwitchBtn.textContent = 'Login';
        registerFields.style.display = 'block';
        registerTerms.style.display = 'block';
        document.getElementById('username').setAttribute('required', 'true');
        disclaimerAccept.setAttribute('required', 'true');
    }
    authError.style.display = 'none';
});

authForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    const email = document.getElementById('email').value;
    const password = document.getElementById('password').value;

    if (isLoginMode) {
        await login(email, password);
    } else {
        if (!disclaimerAccept.checked) {
            authError.textContent = 'You must acknowledge the disclaimer to register.';
            authError.style.display = 'block';
            return;
        }
        const username = document.getElementById('username').value;
        await register(email, username, password);
    }
});

logoutBtn.addEventListener('click', logout);

async function login(email, password) {
    try {
        const response = await fetch(`${API_URL}/api/auth/login`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({ email, password })
        });

        const data = await response.json();

        if (response.ok) {
            currentUserId = data.userId;
            currentUserRole = data.role;
            showApp();
        } else {
            authError.textContent = data.error || 'Login failed';
            authError.style.display = 'block';
        }
    } catch (error) {
        authError.textContent = 'Network error';
        authError.style.display = 'block';
    }
}

async function register(email, username, password) {
    try {
        const response = await fetch(`${API_URL}/api/users`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({ email, userName: username, password })
        });

        const data = await response.json();

        if (response.ok) {
            currentUserId = data.userId;
            currentUserRole = data.role;
            showApp();
        } else {
            authError.textContent = data.error || 'Registration failed';
            authError.style.display = 'block';
        }
    } catch (error) {
        authError.textContent = 'Network error';
        authError.style.display = 'block';
    }
}

function logout() {
    currentUserId = null;
    currentUserRole = null;
    authSection.style.display = 'flex';
    appSection.style.display = 'none';
    if (adminSection) {
        adminSection.style.display = 'none';
    }
    userInfo.style.display = 'none';
    authForm.reset();
}

function showApp() {
    authSection.style.display = 'none';
    if (currentUserRole === 'Admin') {
        appSection.style.display = 'none';
        if (adminSection) {
            adminSection.style.display = 'block';
        }
    } else {
        appSection.style.display = 'block';
        if (adminSection) {
            adminSection.style.display = 'none';
        }
    }
    userInfo.style.display = 'flex';
    userDisplay.textContent = `User ID: ${currentUserId} (${currentUserRole})`;
}

export function getCurrentUserId() {
    return currentUserId;
}

export function getCurrentUserRole() {
    return currentUserRole;
}
