import { TEST_USER } from './for-test.js';

// TODO: TEST DATA - See for-test.js lines 5-11
const API_URL = "http://localhost:3000";

let currentUserId = null;
let currentUserRole = null;

const authForm = document.getElementById('auth-form');
const authSubmit = document.getElementById('auth-submit');
const authSwitchBtn = document.getElementById('auth-switch-btn');
const authSwitchText = document.getElementById('auth-switch-text');
const authTitle = document.getElementById('auth-title');
const registerFields = document.getElementById('register-fields');
const authError = document.getElementById('auth-error');
const authSection = document.getElementById('auth-section');
const appSection = document.getElementById('app-section');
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
        document.getElementById('username').removeAttribute('required');
    } else {
        authTitle.textContent = 'Register';
        authSubmit.textContent = 'Register';
        authSwitchText.textContent = 'Already have an account?';
        authSwitchBtn.textContent = 'Login';
        registerFields.style.display = 'block';
        document.getElementById('username').setAttribute('required', 'true');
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
        const username = document.getElementById('username').value;
        await register(email, username, password);
    }
});

logoutBtn.addEventListener('click', logout);

async function login(email, password) {
    // TODO: TEST DATA - See for-test.js lines 5-11
    // Replace with API call after backend implementation
    if (email === TEST_USER.email && password === TEST_USER.password) {
        currentUserId = TEST_USER.userId;
        currentUserRole = TEST_USER.role;
        showApp();
    } else {
        authError.textContent = 'Invalid email or password';
        authError.style.display = 'block';
    }

    /* Original API call (uncomment after backend implementation):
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
    */
}

async function register(email, username, password) {
    // TODO: TEST DATA - See for-test.js lines 5-11
    // For testing, just simulate successful registration
    if (email === TEST_USER.email) {
        authError.textContent = 'Email already exists';
        authError.style.display = 'block';
        return;
    }

    currentUserId = TEST_USER.userId;
    currentUserRole = TEST_USER.role;
    showApp();

    /* Original API call (uncomment after backend implementation):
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
    */
}

function logout() {
    currentUserId = null;
    currentUserRole = null;
    authSection.style.display = 'flex';
    appSection.style.display = 'none';
    userInfo.style.display = 'none';
    authForm.reset();
}

function showApp() {
    authSection.style.display = 'none';
    appSection.style.display = 'block';
    userInfo.style.display = 'flex';
    userDisplay.textContent = `User ID: ${currentUserId} (${currentUserRole})`;
}

export function getCurrentUserId() {
    return currentUserId;
}

export function getCurrentUserRole() {
    return currentUserRole;
}
