<template>
  <div class="poe-site-wrapper">
    <div class="poe-top-utility">
      <div class="utility-links" style="display: flex; width: 100%; justify-content: space-between; align-items: center;">
        <div v-if="!store.loggedInUser">
          <a href="#" @click.prevent="openLogin">INICIAR SESIÓN</a>
          <a href="#" @click.prevent="openRegister">CREAR CUENTA</a>
        </div>
        <div v-else style="display: flex; justify-content: space-between; width: 100%; align-items: center;">
          <span style="color: var(--poe-gold); font-weight: bold; font-family: 'Cinzel', serif;">
            BIENVENIDO, EXILIADO <span class="poe-crafted-mod">{{ store.loggedInUser.name.toUpperCase() }}</span>
          </span>
          <a href="#" @click.prevent="logout">CERRAR SESIÓN</a>
        </div>
      </div>
    </div>

    <header class="poe-site-header">
      <div class="poe-logo-container">
        <div class="poe-logo-circle">
          <div class="logo-title">PATH OF CRYPTO</div>
          <div class="logo-subtitle">WRAECLAST</div>
        </div>
      </div>

      <nav class="poe-nav-bar">
        <div class="poe-nav-inner">
          <router-link to="/" class="poe-nav-button">DASHBOARD</router-link>
          <router-link to="/clients" class="poe-nav-button">GREMIO CLIENTES</router-link>
          <router-link to="/transactions" class="poe-nav-button">TRANSACCIONES</router-link>
          <router-link to="/arbitrage" class="poe-nav-button">TABLERO COMERCIO</router-link>
        </div>
      </nav>
    </header>

    <main class="poe-main-container">
      <router-view></router-view>
    </main>
    
    <footer style="margin-top: 4rem; padding: 2rem; border-top: 1px solid var(--poe-panel-border-muted); text-align: center; font-size: 0.8rem; color: var(--poe-text-muted);">
      <p style="font-family: 'Cinzel', serif; color: var(--poe-gold-dark);">© Grinding Gear Games & Diego's Programming III Portfolio. All Rights Reserved.</p>
    </footer>

    <div v-if="showLoginModal" class="poe-modal-overlay" @click.self="closeLogin">
      <div class="poe-modal" style="max-width: 400px;">
        <div class="poe-modal-header">
          <h2>Iniciar Sesión en el Gremio</h2>
          <button class="poe-modal-close" @click="closeLogin">&times;</button>
        </div>
        <div style="padding: 1.5rem;">
          <form @submit.prevent="handleLogin">
            <div v-if="loginError" class="poe-alert poe-alert-danger" style="margin-bottom: 1rem; padding: 8px 12px;">
              <span>{{ loginError }}</span>
            </div>

            <div class="poe-form-group">
              <label class="poe-label" for="loginEmail">Correo Electrónico</label>
              <input type="email" id="loginEmail" class="poe-input" v-model="loginForm.email" required placeholder="correo@ejemplo.com" />
            </div>

            <div class="poe-form-group">
              <label class="poe-label" for="loginName">Nombre de Miembro</label>
              <input type="text" id="loginName" class="poe-input" v-model="loginForm.name" required placeholder="Ej. Pedro Gonzales" />
            </div>

            <div class="poe-divider">
              <div class="poe-divider-center"></div>
            </div>

            <div style="display: flex; justify-content: flex-end; gap: 12px;">
              <button type="button" class="poe-btn" @click="closeLogin">Cancelar</button>
              <button type="submit" class="poe-btn poe-btn-primary" :disabled="loadingAuth">
                {{ loadingAuth ? 'Verificando...' : 'Iniciar Sesión' }}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <div v-if="showRegisterModal" class="poe-modal-overlay" @click.self="closeRegister">
      <div class="poe-modal" style="max-width: 420px;">
        <div class="poe-modal-header">
          <h2>Registrar Nuevo Miembro</h2>
          <button class="poe-modal-close" @click="closeRegister">&times;</button>
        </div>
        <div style="padding: 1.5rem;">
          <form @submit.prevent="handleRegister">
            <div v-if="registerError" class="poe-alert poe-alert-danger" style="margin-bottom: 1rem; padding: 8px 12px;">
              <span>{{ registerError }}</span>
            </div>

            <div class="poe-form-group">
              <label class="poe-label" for="regName">Nombre y Apellido</label>
              <input type="text" id="regName" class="poe-input" v-model="registerForm.name" required placeholder="Ej. Pedro Gonzales" />
            </div>

            <div class="poe-form-group">
              <label class="poe-label" for="regEmail">Correo Electrónico</label>
              <input type="email" id="regEmail" class="poe-input" v-model="registerForm.email" required placeholder="correo@ejemplo.com" />
            </div>

            <div class="poe-form-group">
              <label class="poe-label" for="regPhone">Número de Teléfono</label>
              <input type="text" id="regPhone" class="poe-input" v-model="registerForm.phone" required placeholder="Ej. +54 9 11 1234-5678" />
            </div>

            <div class="poe-divider">
              <div class="poe-divider-center"></div>
            </div>

            <div style="display: flex; justify-content: flex-end; gap: 12px;">
              <button type="button" class="poe-btn" @click="closeRegister">Cancelar</button>
              <button type="submit" class="poe-btn poe-btn-primary" :disabled="loadingAuth">
                {{ loadingAuth ? 'Firmando pacto...' : 'Registrarse' }}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, reactive } from 'vue';
import axios from 'axios';
import { store } from './store';

const API_BASE = 'http://localhost:5242/api';

export default {
  name: 'App',
  setup() {
    const showLoginModal = ref(false);
    const showRegisterModal = ref(false);
    const loadingAuth = ref(false);

    const loginError = ref('');
    const registerError = ref('');

    const loginForm = reactive({
      email: '',
      name: ''
    });

    const registerForm = reactive({
      name: '',
      email: '',
      phone: ''
    });

    const openLogin = () => {
      loginForm.email = '';
      loginForm.name = '';
      loginError.value = '';
      showLoginModal.value = true;
    };

    const closeLogin = () => {
      showLoginModal.value = false;
    };

    const openRegister = () => {
      registerForm.name = '';
      registerForm.email = '';
      registerForm.phone = '';
      registerError.value = '';
      showRegisterModal.value = true;
    };

    const closeRegister = () => {
      showRegisterModal.value = false;
    };

    const handleLogin = async () => {
      loginError.value = '';
      loadingAuth.value = true;
      try {
        const res = await axios.post(`${API_BASE}/clients/login`, {
          email: loginForm.email.trim(),
          name: loginForm.name.trim()
        });
        store.setLoggedInUser(res.data);
        showLoginModal.value = false;
        window.location.reload();
      } catch (err) {
        console.error(err);
        if (err.response && err.response.data && err.response.data.message) {
          loginError.value = err.response.data.message;
        } else {
          loginError.value = 'Error de conexión con el gremio. Intente de nuevo.';
        }
      } finally {
        loadingAuth.value = false;
      }
    };

    const handleRegister = async () => {
      registerError.value = '';
      loadingAuth.value = true;
      try {
        const res = await axios.post(`${API_BASE}/clients/register`, {
          name: registerForm.name.trim(),
          email: registerForm.email.trim(),
          phone: registerForm.phone.trim()
        });
        store.setLoggedInUser(res.data);
        showRegisterModal.value = false;
        window.location.reload();
      } catch (err) {
        console.error(err);
        if (err.response && err.response.data && err.response.data.message) {
          registerError.value = err.response.data.message;
        } else {
          registerError.value = 'No se pudo completar el registro. Intente de nuevo.';
        }
      } finally {
        loadingAuth.value = false;
      }
    };

    const logout = () => {
      store.setLoggedInUser(null);
      window.location.reload();
    };

    return {
      store,
      showLoginModal,
      showRegisterModal,
      loadingAuth,
      loginError,
      registerError,
      loginForm,
      registerForm,
      openLogin,
      closeLogin,
      openRegister,
      closeRegister,
      handleLogin,
      handleRegister,
      logout
    };
  }
};
</script>

<style>
.poe-site-wrapper {
  display: flex;
  flex-direction: column;
  min-height: 100vh;
}
</style>
