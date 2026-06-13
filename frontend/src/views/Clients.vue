<template>
  <div>
    <header class="poe-header">
      <div>
        <h1>Gremio de Clientes</h1>
        <p>Registrá y administrá los asesores asignados a tu cartera.</p>
      </div>
      <button class="poe-btn poe-btn-primary" :disabled="!store.loggedInUser" @click="openCreateModal">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><line x1="12" y1="5" x2="12" y2="19"></line><line x1="5" y1="12" x2="19" y2="12"></line></svg>
        Inscribir Nuevo Miembro
      </button>
    </header>

    <div v-if="successMsg" class="poe-alert poe-alert-success">
      <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="20 6 9 17 4 12"></polyline></svg>
      <span>{{ successMsg }}</span>
    </div>
    <div v-if="errorMsg" class="poe-alert poe-alert-danger">
      <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"></circle><line x1="12" y1="8" x2="12" y2="12"></line><line x1="12" y1="16" x2="12.01" y2="16"></line></svg>
      <span>{{ errorMsg }}</span>
    </div>

    <div class="poe-panel">
      <div class="poe-panel-header">
        <h3>Miembros del Gremio</h3>
      </div>
      <div class="poe-panel-body">
        <div v-if="loading" style="text-align: center; padding: 2rem; color: var(--poe-gold);">
          <p class="poe-crafted-mod" style="font-size: 1.2rem;">Canalizando el archivo del gremio...</p>
        </div>
        
        <div v-else-if="clients.length === 0" style="text-align: center; padding: 3rem; color: var(--poe-text-muted);">
          <p style="font-size: 1.1rem; margin-bottom: 1rem;">No hay clientes registrados en este gremio todavía.</p>
          <button class="poe-btn" @click="openCreateModal">Registrar el primero</button>
        </div>

        <div v-else class="poe-table-container">
          <table class="poe-table">
            <thead>
              <tr>
                <th style="width: 80px;">ID</th>
                <th>Nombre y Apellido</th>
                <th>Correo Electrónico</th>
                <th>Teléfono</th>
                <th style="text-align: right; width: 220px;">Acciones de Gremio</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="client in clients" :key="client.id">
                <td class="poe-crafted-mod">#{{ client.id }}</td>
                <td style="font-weight: 600; color: #fff;">{{ client.name }}</td>
                <td>{{ client.email }}</td>
                <td>{{ client.phone || 'No registrado' }}</td>
                <td style="text-align: right;">
                  <div style="display: inline-flex; gap: 8px;">
                    <button 
                      class="poe-btn" 
                      style="padding: 6px 12px; font-size: 0.75rem;" 
                      :disabled="!store.loggedInUser || store.loggedInUser.id !== client.id"
                      @click="openEditModal(client)"
                    >
                      Editar
                    </button>
                    <button 
                      class="poe-btn poe-btn-danger" 
                      style="padding: 6px 12px; font-size: 0.75rem;" 
                      :disabled="!store.loggedInUser || store.loggedInUser.id !== client.id"
                      @click="confirmDelete(client)"
                    >
                      Eliminar
                    </button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>

    <div v-if="showModal" class="poe-modal-overlay" @click.self="closeModal">
      <div class="poe-modal">
        <div class="poe-modal-header">
          <h2>{{ isEditMode ? 'Reescribir Pacto de Cliente' : 'Nuevo Contrato de Gremio' }}</h2>
          <button class="poe-modal-close" @click="closeModal">&times;</button>
        </div>
        
        <div style="padding: 1.5rem;">
          <form @submit.prevent="saveClient">
            <div class="poe-form-group">
              <label class="poe-label" for="clientName">Nombre Completo</label>
              <input 
                type="text" 
                id="clientName" 
                class="poe-input" 
                :class="{ 'is-invalid': errors.name, 'is-valid': form.name && !errors.name }" 
                v-model="form.name" 
                placeholder="Ej. Pedro Gonzales"
                @input="validateName"
              />
              <span v-if="errors.name" class="poe-error-msg">{{ errors.name }}</span>
            </div>

            <div class="poe-form-group">
              <label class="poe-label" for="clientEmail">Correo Electrónico</label>
              <input 
                type="text" 
                id="clientEmail" 
                class="poe-input" 
                :class="{ 'is-invalid': errors.email, 'is-valid': form.email && !errors.email }" 
                v-model="form.email" 
                placeholder="Ej. pedro@gonzales.com"
                @input="validateEmail"
              />
              <span v-if="errors.email" class="poe-error-msg">{{ errors.email }}</span>
            </div>

            <div class="poe-form-group">
              <label class="poe-label" for="clientPhone">Número de Teléfono</label>
              <input 
                type="text" 
                id="clientPhone" 
                class="poe-input" 
                :class="{ 'is-invalid': errors.phone, 'is-valid': form.phone && !errors.phone }" 
                v-model="form.phone" 
                placeholder="Ej. +54 9 11 1234-5678"
                @input="validatePhone"
              />
              <span v-if="errors.phone" class="poe-error-msg">{{ errors.phone }}</span>
            </div>

            <div class="poe-divider">
              <div class="poe-divider-center"></div>
            </div>

            <div style="display: flex; justify-content: flex-end; gap: 12px; margin-top: 1rem;">
              <button type="button" class="poe-btn" @click="closeModal">Cancelar</button>
              <button type="submit" class="poe-btn poe-btn-primary" :disabled="hasErrors || saving">
                {{ saving ? 'Sellando...' : (isEditMode ? 'Actualizar Contrato' : 'Firmar Contrato') }}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <div v-if="showDeleteModal" class="poe-modal-overlay" @click.self="closeDeleteModal">
      <div class="poe-modal" style="border-color: var(--poe-corrupted-red);">
        <div class="poe-modal-header" style="background: linear-gradient(90deg, #300a0a 0%, #641313 50%, #300a0a 100%);">
          <h2 style="color: #ff5c5c;">¿Desterrar Cliente de la Liga?</h2>
          <button class="poe-modal-close" @click="closeDeleteModal">&times;</button>
        </div>
        
        <div style="padding: 1.5rem;">
          <p style="margin-bottom: 1.5rem; line-height: 1.6;">
            ¿Estás seguro de que quieres eliminar a <strong style="color: #fff;">{{ clientToDelete?.name }}</strong>?<br/>
            <span style="color: #ff7878; font-size: 0.85rem; display: block; margin-top: 8px;">
              ⚠️ ADVERTENCIA: Esta acción eliminará permanentemente al cliente y todas sus transacciones históricas de manera irreversible.
            </span>
          </p>

          <div style="display: flex; justify-content: flex-end; gap: 12px;">
            <button class="poe-btn" @click="closeDeleteModal">Cancelar</button>
            <button class="poe-btn poe-btn-danger" :disabled="deleting" @click="deleteClient">
              {{ deleting ? 'Destruyendo...' : 'Confirmar Destierro' }}
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, reactive, computed, onMounted } from 'vue';
import axios from 'axios';
import { store } from '../store';

const API_BASE = 'http://localhost:5242/api';

export default {
  name: 'Clients',
  setup() {
    const clients = ref([]);
    const loading = ref(false);
    const saving = ref(false);
    const deleting = ref(false);
    const showModal = ref(false);
    const showDeleteModal = ref(false);
    const isEditMode = ref(false);
    const clientToDelete = ref(null);

    const successMsg = ref('');
    const errorMsg = ref('');

    const form = reactive({
      id: 0,
      name: '',
      email: '',
      phone: ''
    });

    const errors = reactive({
      name: '',
      email: '',
      phone: ''
    });

    const validateName = () => {
      if (!form.name.trim()) {
        errors.name = 'El nombre es obligatorio y no puede estar vacío.';
      } else {
        errors.name = '';
      }
    };

    const validateEmail = () => {
      const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
      if (!form.email.trim()) {
        errors.email = 'El correo electrónico es obligatorio.';
      } else if (!emailRegex.test(form.email)) {
        errors.email = 'El formato del correo electrónico es inválido.';
      } else {
        errors.email = '';
      }
    };

    const validatePhone = () => {
      if (!form.phone.trim()) {
        errors.phone = 'El número de teléfono es obligatorio.';
      } else {
        errors.phone = '';
      }
    };

    const hasErrors = computed(() => {
      return !!(errors.name || errors.email || errors.phone || !form.name || !form.email || !form.phone);
    });

    const triggerAlert = (type, text) => {
      if (type === 'success') {
        successMsg.value = text;
        setTimeout(() => successMsg.value = '', 4000);
      } else {
        errorMsg.value = text;
        setTimeout(() => errorMsg.value = '', 5000);
      }
    };

    const fetchClients = async () => {
      loading.value = true;
      errorMsg.value = '';
      try {
        const res = await axios.get(`${API_BASE}/clients`);
        clients.value = res.data;
      } catch (err) {
        console.error(err);
        triggerAlert('error', 'Error de conexión con el Archivo de Clientes.');
      } finally {
        loading.value = false;
      }
    };

    const openCreateModal = () => {
      isEditMode.value = false;
      form.id = 0;
      form.name = '';
      form.email = '';
      form.phone = '';
      errors.name = '';
      errors.email = '';
      errors.phone = '';
      showModal.value = true;
    };

    const openEditModal = (client) => {
      isEditMode.value = true;
      form.id = client.id;
      form.name = client.name;
      form.email = client.email;
      form.phone = client.phone || '';
      errors.name = '';
      errors.email = '';
      errors.phone = '';
      showModal.value = true;
    };

    const closeModal = () => {
      showModal.value = false;
    };

    const saveClient = async () => {
      validateName();
      validateEmail();
      validatePhone();
      if (hasErrors.value) return;

      saving.value = true;
      try {
        if (isEditMode.value) {
          await axios.put(`${API_BASE}/clients/${form.id}`, form);
          triggerAlert('success', 'Contrato del cliente actualizado con éxito.');
        } else {
          await axios.post(`${API_BASE}/clients`, {
            name: form.name,
            email: form.email,
            phone: form.phone
          });
          triggerAlert('success', 'Nuevo cliente inscrito en el gremio.');
        }
        showModal.value = false;
        fetchClients();
      } catch (err) {
        console.error(err);
        if (err.response && err.response.data && err.response.data.email) {
          errors.email = err.response.data.email[0];
        } else if (err.response && err.response.data && err.response.data.message) {
          triggerAlert('error', err.response.data.message);
        } else {
          triggerAlert('error', 'No se pudo guardar el cliente. Verifique la conexión.');
        }
      } finally {
        saving.value = false;
      }
    };

    const confirmDelete = (client) => {
      clientToDelete.value = client;
      showDeleteModal.value = true;
    };

    const closeDeleteModal = () => {
      showDeleteModal.value = false;
      clientToDelete.value = null;
    };

    const deleteClient = async () => {
      if (!clientToDelete.value) return;
      deleting.value = true;
      try {
        await axios.delete(`${API_BASE}/clients/${clientToDelete.value.id}`);
        triggerAlert('success', `Cliente desterrado con éxito.`);
        showDeleteModal.value = false;
        fetchClients();
      } catch (err) {
        console.error(err);
        triggerAlert('error', 'Error al eliminar el cliente del archivo.');
      } finally {
        deleting.value = false;
      }
    };

    onMounted(fetchClients);

    return {
      store,
      clients,
      loading,
      saving,
      deleting,
      showModal,
      showDeleteModal,
      isEditMode,
      clientToDelete,
      form,
      errors,
      successMsg,
      errorMsg,
      validateName,
      validateEmail,
      validatePhone,
      hasErrors,
      openCreateModal,
      openEditModal,
      closeModal,
      saveClient,
      confirmDelete,
      closeDeleteModal,
      deleteClient
    };
  }
};
</script>
