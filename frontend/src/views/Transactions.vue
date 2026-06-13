<template>
  <div>
    <header class="poe-header">
      <div>
        <h1>Libro de Transacciones</h1>
        <p>Registrá transacciones de compra/venta y administrá el registro histórico.</p>
      </div>
      <button class="poe-btn poe-btn-primary" :disabled="!store.loggedInUser" @click="openCreateModal">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><line x1="12" y1="5" x2="12" y2="19"></line><line x1="5" y1="12" x2="19" y2="12"></line></svg>
        Registrar Transacción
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

    <div class="poe-panel" style="margin-bottom: 1.5rem;">
      <div class="poe-panel-header" style="text-align: left;">
        <h3>Filtros de Búsqueda</h3>
      </div>
      <div class="poe-panel-body" style="padding: 1rem 1.5rem;">
        <div style="display: flex; align-items: center; justify-content: space-between; gap: 15px; flex-wrap: wrap;">
          <div style="display: flex; align-items: center; gap: 10px;">
            <label class="poe-label" style="margin-bottom: 0;" for="clientFilter">Filtrar por Cliente:</label>
            <select id="clientFilter" class="poe-select" style="width: 250px; padding: 6px 12px;" v-model="selectedClientFilter" @change="fetchTransactions" :disabled="store.loggedInUser !== null">
              <option :value="null" v-if="!store.loggedInUser">-- Todos los Clientes --</option>
              <option v-for="client in clients" :key="client.id" :value="client.id">{{ client.name }}</option>
            </select>
          </div>
          <div style="color: var(--poe-text-muted); font-size: 0.9rem;">
            Registros encontrados: <span class="poe-crafted-mod">{{ transactions.length }}</span>
          </div>
        </div>
      </div>
    </div>

    <div class="poe-panel">
      <div class="poe-panel-header">
        <h3>Libro Mayor de Transacciones</h3>
      </div>
      <div class="poe-panel-body">
        <div v-if="loading" style="text-align: center; padding: 2rem; color: var(--poe-gold);">
          <p class="poe-crafted-mod" style="font-size: 1.2rem;">Abriendo el libro contable de Wraeclast...</p>
        </div>

        <div v-else-if="transactions.length === 0" style="text-align: center; padding: 3rem; color: var(--poe-text-muted);">
          <p style="font-size: 1.1rem; margin-bottom: 1rem;">No hay transacciones registradas para este filtro.</p>
          <button class="poe-btn" @click="openCreateModal">Registrar Transacción</button>
        </div>

        <div v-else class="poe-table-container">
          <table class="poe-table">
            <thead>
              <tr>
                <th style="width: 70px;">ID</th>
                <th>Cliente</th>
                <th>Operación</th>
                <th>Cripto</th>
                <th>Cantidad</th>
                <th>Monto Total (ARS)</th>
                <th>Fecha y Hora</th>
                <th style="text-align: right; width: 220px;">Acciones</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="t in transactions" :key="t.id">
                <td class="poe-crafted-mod">#{{ t.id }}</td>
                <td style="font-weight: 500; color: #fff;">{{ t.client_name }}</td>
                <td>
                  <span class="rarity-badge" :class="t.action === 'purchase' ? 'rarity-magic' : 'rarity-unique'">
                    {{ t.action === 'purchase' ? 'Compra' : 'Venta' }}
                  </span>
                </td>
                <td>
                  <span :class="getCryptoRarityClass(t.crypto_code)">
                    {{ t.crypto_code.toUpperCase() }}
                  </span>
                </td>
                <td style="font-family: monospace; font-size: 0.95rem;">{{ formatCrypto(t.crypto_amount) }}</td>
                <td style="font-family: monospace; font-weight: 600; color: var(--poe-gold-bright);">
                  $ {{ formatMoney(t.money) }}
                </td>
                <td style="font-size: 0.85rem; color: var(--poe-text-muted);">{{ formatDate(t.datetime) }}</td>
                <td style="text-align: right;">
                  <div style="display: inline-flex; gap: 8px;">
                    <button class="poe-btn" style="padding: 4px 10px; font-size: 0.75rem;" @click="viewTransaction(t.id)">
                      Ver
                    </button>
                    <button 
                      class="poe-btn" 
                      style="padding: 4px 10px; font-size: 0.75rem;" 
                      :disabled="!store.loggedInUser"
                      @click="openEditModal(t)"
                    >
                      Editar
                    </button>
                    <button 
                      class="poe-btn poe-btn-danger" 
                      style="padding: 4px 10px; font-size: 0.75rem;" 
                      :disabled="!store.loggedInUser"
                      @click="confirmDelete(t)"
                    >
                      Borrar
                    </button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>

    <div v-if="showCreateModal" class="poe-modal-overlay" @click.self="closeCreateModal">
      <div class="poe-modal">
        <div class="poe-modal-header">
          <h2>Registrar Transacción de Cripto</h2>
          <button class="poe-modal-close" @click="closeCreateModal">&times;</button>
        </div>

        <div style="padding: 1.5rem;">
          <form @submit.prevent="saveNewTransaction">
            <div class="poe-form-group">
              <label class="poe-label">Tipo de Pacto</label>
              <div class="poe-gem-toggle" :class="{ 'sell-active': createForm.action === 'sale' }">
                <div 
                  class="poe-gem-option" 
                  :class="{ active: createForm.action === 'purchase' }" 
                  @click="createForm.action = 'purchase'; updatePricePreview();"
                >
                  💎 COMPRAR (GEM EN RANURA)
                </div>
                <div 
                  class="poe-gem-option" 
                  :class="{ active: createForm.action === 'sale' }" 
                  @click="createForm.action = 'sale'; updatePricePreview();"
                >
                  ⭕ VENDER (RANURA VACÍA)
                </div>
                <div class="poe-gem-slider"></div>
              </div>
            </div>

            <div class="poe-form-group">
              <label class="poe-label" for="txClient">Cliente</label>
              <select id="txClient" class="poe-select" v-model="createForm.client_id" :disabled="store.loggedInUser !== null" required>
                <option value="" disabled>-- Seleccionar Cliente --</option>
                <option v-for="c in clients" :key="c.id" :value="c.id">{{ c.name }}</option>
              </select>
              <span v-if="store.loggedInUser" style="font-size: 0.8rem; color: var(--poe-text-muted); display: block; margin-top: 4px; font-style: italic;">
                * Operando como el miembro logueado.
              </span>
            </div>

            <div class="poe-grid-2" style="margin-bottom: 0;">
              <div class="poe-form-group">
                <label class="poe-label" for="txCrypto">Criptomoneda</label>
                <select id="txCrypto" class="poe-select" v-model="createForm.crypto_code" @change="updatePricePreview" required>
                  <option value="usdc">USDC (Estable)</option>
                  <option value="btc">BTC (Bitcoin)</option>
                  <option value="eth">ETH (Ethereum)</option>
                </select>
              </div>

              <div class="poe-form-group">
                <label class="poe-label" for="txAmount">Cantidad</label>
                <input 
                  type="number" 
                  id="txAmount" 
                  step="0.00000001" 
                  min="0.00000001" 
                  class="poe-input" 
                  v-model.number="createForm.crypto_amount" 
                  @input="updatePricePreview" 
                  required
                />
              </div>
            </div>

            <div class="poe-form-group">
              <label class="poe-label" for="txDate">Fecha y Hora</label>
              <input type="datetime-local" id="txDate" class="poe-input" v-model="createForm.datetime" required />
            </div>

            <div class="poe-panel" style="background: #080605; border-color: var(--poe-panel-border-muted); margin-bottom: 1.5rem;">
              <div class="poe-panel-header" style="background: #110d0a;">
                <h3>Previsualización de Costes</h3>
              </div>
              <div class="poe-panel-body" style="padding: 12px 16px;">
                <div style="display: flex; justify-content: space-between; font-size: 0.9rem;">
                  <span style="color: var(--poe-text-muted);">Cotización Estimada:</span>
                  <span class="poe-crafted-mod" style="font-weight: bold;">
                    {{ loadingPrice ? 'Consultando cripto-oráculo...' : `$ ${formatMoney(unitPricePreview)} ARS` }}
                  </span>
                </div>
                <div style="display: flex; justify-content: space-between; font-size: 0.95rem; margin-top: 6px; border-top: 1px solid rgba(126,105,73,0.1); padding-top: 6px;">
                  <span style="color: var(--poe-gold);">Valor de Intercambio:</span>
                  <span class="poe-crafted-mod" style="font-size: 1.1rem; font-weight: 700; color: #fff;">
                    $ {{ formatMoney(totalPricePreview) }} ARS
                  </span>
                </div>
              </div>
            </div>

            <div class="poe-divider">
              <div class="poe-divider-center"></div>
            </div>

            <div style="display: flex; justify-content: flex-end; gap: 12px;">
              <button type="button" class="poe-btn" @click="closeCreateModal">Cancelar</button>
              <button type="submit" class="poe-btn poe-btn-primary" :disabled="savingTx">
                {{ savingTx ? 'Grabando runas...' : 'Confirmar Operación' }}
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <div v-if="showEditModal" class="poe-modal-overlay" @click.self="closeEditModal">
      <div class="poe-modal">
        <div class="poe-modal-header">
          <h2>Modificación Cruda de Transacción</h2>
          <button class="poe-modal-close" @click="closeEditModal">&times;</button>
        </div>

        <div style="padding: 1.5rem;">
          <form @submit.prevent="saveEditTransaction">
            <p style="color: var(--poe-text-muted); font-size: 0.85rem; margin-bottom: 1rem; font-style: italic;">
              * Nota: Estás editando directamente los valores históricos. No se realizarán recálculos de precio ni chequeos de balance.
            </p>

            <div class="poe-form-group">
              <label class="poe-label">Cliente</label>
              <select class="poe-select" v-model="editForm.client_id" :disabled="store.loggedInUser !== null" required>
                <option v-for="c in clients" :key="c.id" :value="c.id">{{ c.name }}</option>
              </select>
            </div>

            <div class="poe-grid-2" style="margin-bottom: 0;">
              <div class="poe-form-group">
                <label class="poe-label">Cripto</label>
                <select class="poe-select" v-model="editForm.crypto_code" required>
                  <option value="usdc">USDC</option>
                  <option value="btc">BTC</option>
                  <option value="eth">ETH</option>
                </select>
              </div>
              
              <div class="poe-form-group">
                <label class="poe-label">Operación</label>
                <select class="poe-select" v-model="editForm.action" required>
                  <option value="purchase">Compra (purchase)</option>
                  <option value="sale">Venta (sale)</option>
                </select>
              </div>
            </div>

            <div class="poe-grid-2" style="margin-bottom: 0;">
              <div class="poe-form-group">
                <label class="poe-label">Cantidad Cripto</label>
                <input type="number" step="0.00000001" min="0.00000001" class="poe-input" v-model.number="editForm.crypto_amount" required/>
              </div>

              <div class="poe-form-group">
                <label class="poe-label">Monto total pagado (ARS)</label>
                <input type="number" step="0.01" min="0" class="poe-input" v-model.number="editForm.money" required/>
              </div>
            </div>

            <div class="poe-form-group">
              <label class="poe-label">Fecha y Hora</label>
              <input type="datetime-local" class="poe-input" v-model="editForm.datetime" required/>
            </div>

            <div class="poe-divider">
              <div class="poe-divider-center"></div>
            </div>

            <div style="display: flex; justify-content: flex-end; gap: 12px;">
              <button type="button" class="poe-btn" @click="closeEditModal">Cancelar</button>
              <button type="submit" class="poe-btn poe-btn-primary" :disabled="savingTx">
                Guardar Modificaciones
              </button>
            </div>
          </form>
        </div>
      </div>
    </div>

    <div v-if="showViewModal" class="poe-modal-overlay" @click.self="showViewModal = false">
      <div class="poe-modal" style="max-width: 420px; border-color: var(--poe-panel-border);">
        <div class="poe-modal-header">
          <h2>Pergamino de Transacción</h2>
          <button class="poe-modal-close" @click="showViewModal = false">&times;</button>
        </div>
        
        <div style="padding: 1.5rem;">
          <div class="poe-item-tooltip" style="border: none; background: transparent; padding: 0;">
            <div class="poe-item-title" :class="viewItem.action === 'purchase' ? 'rarity-magic' : 'rarity-unique'">
              Contrato de {{ viewItem.action === 'purchase' ? 'Compra' : 'Venta' }} #{{ viewItem.id }}
            </div>
            <div style="color: var(--poe-text-muted); font-size: 0.8rem; text-transform: uppercase;">
              Rareza: {{ viewItem.action === 'purchase' ? 'Mágica' : 'Única' }}
            </div>
            
            <div class="poe-tooltip-divider"></div>
            
            <div class="poe-tooltip-property" style="text-align: left; margin-bottom: 6px;">
              Cliente: <span style="font-weight: bold;">{{ viewItem.client_name }}</span>
            </div>
            <div class="poe-tooltip-property" style="text-align: left; margin-bottom: 6px;">
              Criptomoneda: <span :class="getCryptoRarityClass(viewItem.crypto_code)">{{ (viewItem.crypto_code || '').toUpperCase() }}</span>
            </div>
            <div class="poe-tooltip-property" style="text-align: left; margin-bottom: 6px;">
              Cantidad: <span>{{ formatCrypto(viewItem.crypto_amount || 0) }} unidades</span>
            </div>
            <div class="poe-tooltip-property" style="text-align: left; margin-bottom: 6px;">
              Monto Estimado: <span style="color: var(--poe-gold-bright); font-weight: bold;">$ {{ formatMoney(viewItem.money || 0) }} ARS</span>
            </div>
            <div class="poe-tooltip-property" style="text-align: left; margin-bottom: 6px;">
              Fecha de Sellado: <span>{{ formatDate(viewItem.datetime || '') }}</span>
            </div>

            <div class="poe-tooltip-divider"></div>
            
            <div class="poe-tooltip-flavor">
              "Aquel que domina la equivalencia de los activos, domina el destino de su propio Imperio."
            </div>
          </div>
        </div>
      </div>
    </div>

    <div v-if="showDeleteModal" class="poe-modal-overlay" @click.self="closeDeleteModal">
      <div class="poe-modal" style="max-width: 400px; border-color: var(--poe-corrupted-red);">
        <div class="poe-modal-header" style="background: linear-gradient(90deg, #300a0a 0%, #641313 50%, #300a0a 100%);">
          <h2 style="color: #ff5c5c;">¿Quemar Registro?</h2>
          <button class="poe-modal-close" @click="closeDeleteModal">&times;</button>
        </div>
        
        <div style="padding: 1.5rem;">
          <p style="margin-bottom: 1.5rem; line-height: 1.6;">
            ¿Estás seguro de que quieres eliminar la transacción de <strong :class="getCryptoRarityClass(txToDelete?.crypto_code || '')">{{ (txToDelete?.crypto_code || '').toUpperCase() }}</strong> por valor de <span style="color: var(--poe-gold-bright);">${{ formatMoney(txToDelete?.money || 0) }} ARS</span>?<br/>
            <span style="color: #ff7878; font-size: 0.85rem; display: block; margin-top: 8px;">
              * Esta transacción será eliminada permanentemente del registro.
            </span>
          </p>

          <div style="display: flex; justify-content: flex-end; gap: 12px;">
            <button class="poe-btn" @click="closeDeleteModal">Cancelar</button>
            <button class="poe-btn poe-btn-danger" :disabled="deletingTx" @click="deleteTransaction">
              Confirmar Destrucción
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, reactive, onMounted } from 'vue';
import axios from 'axios';
import { store } from '../store';

const API_BASE = 'http://localhost:5242/api';

export default {
  name: 'Transactions',
  setup() {
    const clients = ref([]);
    const transactions = ref([]);
    const loading = ref(false);
    const savingTx = ref(false);
    const deletingTx = ref(false);
    
    const showCreateModal = ref(false);
    const showEditModal = ref(false);
    const showDeleteModal = ref(false);
    const showViewModal = ref(false);

    const selectedClientFilter = ref(null);
    const txToDelete = ref(null);
    const viewItem = ref({});

    const successMsg = ref('');
    const errorMsg = ref('');

    const errors = reactive({
      name: '',
      amount: ''
    });

    const createForm = reactive({
      client_id: '',
      crypto_code: 'usdc',
      action: 'purchase',
      crypto_amount: 1,
      datetime: ''
    });

    const editForm = reactive({
      id: 0,
      client_id: 0,
      crypto_code: 'usdc',
      action: 'purchase',
      crypto_amount: 0,
      money: 0,
      datetime: ''
    });

    const unitPricePreview = ref(0);
    const totalPricePreview = ref(0);
    const loadingPrice = ref(false);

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
      try {
        const res = await axios.get(`${API_BASE}/clients`);
        clients.value = res.data;
        if (store.loggedInUser) {
          selectedClientFilter.value = store.loggedInUser.id;
        }
      } catch (err) {
        console.error(err);
      }
    };

    const fetchTransactions = async () => {
      loading.value = true;
      try {
        let url = `${API_BASE}/transactions`;
        if (store.loggedInUser) {
          url += `?clientId=${store.loggedInUser.id}`;
        } else if (selectedClientFilter.value !== null) {
          url += `?clientId=${selectedClientFilter.value}`;
        }
        const res = await axios.get(url);
        transactions.value = res.data;
      } catch (err) {
        console.error(err);
        triggerAlert('error', 'Error al cargar los registros de transacciones.');
      } finally {
        loading.value = false;
      }
    };

    const updatePricePreview = async () => {
      const crypto = createForm.crypto_code.toLowerCase();
      const amount = Number(createForm.crypto_amount);
      if (!crypto || amount <= 0) {
        unitPricePreview.value = 0;
        totalPricePreview.value = 0;
        return;
      }

      loadingPrice.value = true;
      try {
        const res = await axios.get(`${API_BASE}/arbitrage/${crypto}`);
        const exchangeList = res.data.all_options || [];
        const satoshiTango = exchangeList.find((e) => e.exchange === 'satoshitango') 
                             || exchangeList[0];
        
        if (satoshiTango) {
          unitPricePreview.value = createForm.action === 'purchase' 
            ? (satoshiTango.totalAsk || satoshiTango.ask)
            : (satoshiTango.totalBid || satoshiTango.bid);
          totalPricePreview.value = amount * unitPricePreview.value;
        } else {
          unitPricePreview.value = 0;
          totalPricePreview.value = 0;
        }
      } catch (err) {
        console.error('Error fetching price preview:', err);
        unitPricePreview.value = 0;
        totalPricePreview.value = 0;
      } finally {
        loadingPrice.value = false;
      }
    };

    const openCreateModal = () => {
      const now = new Date();
      now.setMinutes(now.getMinutes() - now.getTimezoneOffset());
      
      if (store.loggedInUser) {
        createForm.client_id = store.loggedInUser.id.toString();
      } else {
        createForm.client_id = clients.value.length > 0 ? clients.value[0].id.toString() : '';
      }
      createForm.crypto_code = 'usdc';
      createForm.action = 'purchase';
      createForm.crypto_amount = 1;
      createForm.datetime = now.toISOString().slice(0, 16);
      
      errors.name = '';
      showCreateModal.value = true;
      updatePricePreview();
    };

    const closeCreateModal = () => {
      showCreateModal.value = false;
    };

    const saveNewTransaction = async () => {
      if (!createForm.client_id) {
        triggerAlert('error', 'Por favor seleccione un cliente.');
        return;
      }
      if (createForm.crypto_amount <= 0) {
        triggerAlert('error', 'La cantidad de criptomonedas debe ser mayor a 0.');
        return;
      }

      savingTx.value = true;
      try {
        const payload = {
          cryptoCode: createForm.crypto_code,
          action: createForm.action,
          clientId: Number(createForm.client_id),
          cryptoAmount: createForm.crypto_amount,
          dateTime: new Date(createForm.datetime).toISOString()
        };

        await axios.post(`${API_BASE}/transactions`, payload);
        triggerAlert('success', 'Transacción grabada correctamente.');
        showCreateModal.value = false;
        fetchTransactions();
      } catch (err) {
        console.error(err);
        if (err.response && err.response.data && err.response.data.message) {
          triggerAlert('error', err.response.data.message);
        } else {
          triggerAlert('error', 'Error al procesar la transacción.');
        }
      } finally {
        savingTx.value = false;
      }
    };

    const viewTransaction = async (id) => {
      try {
        const res = await axios.get(`${API_BASE}/transactions/${id}`);
        viewItem.value = {
          id: res.data._id || '',
          crypto_code: res.data.crypto_code || '',
          crypto_amount: res.data.crypto_amount || '0',
          client_name: res.data.client_name || '',
          money: res.data.money || '0',
          action: res.data.action || '',
          datetime: res.data.datetime || ''
        };
        showViewModal.value = true;
      } catch (err) {
        console.error(err);
        triggerAlert('error', 'Error al obtener los detalles del contrato.');
      }
    };

    const openEditModal = (t) => {
      editForm.id = Number(t.id);
      editForm.client_id = t.client_id;
      editForm.crypto_code = t.crypto_code;
      editForm.action = t.action;
      editForm.crypto_amount = Number(t.crypto_amount);
      editForm.money = Number(t.money);
      
      const date = new Date(t.datetime);
      date.setMinutes(date.getMinutes() - date.getTimezoneOffset());
      editForm.datetime = date.toISOString().slice(0, 16);

      showEditModal.value = true;
    };

    const closeEditModal = () => {
      showEditModal.value = false;
    };

    const saveEditTransaction = async () => {
      savingTx.value = true;
      try {
        const payload = {
          cryptoCode: editForm.crypto_code,
          action: editForm.action,
          clientId: editForm.client_id,
          cryptoAmount: editForm.crypto_amount,
          money: editForm.money,
          dateTime: new Date(editForm.datetime).toISOString()
        };

        await axios.patch(`${API_BASE}/transactions/${editForm.id}`, payload);
        triggerAlert('success', 'Registro editado en crudo exitosamente.');
        showEditModal.value = false;
        fetchTransactions();
      } catch (err) {
        console.error(err);
        triggerAlert('error', 'No se pudo guardar la modificación cruda.');
      } finally {
        savingTx.value = false;
      }
    };

    const confirmDelete = (t) => {
      txToDelete.value = t;
      showDeleteModal.value = true;
    };

    const closeDeleteModal = () => {
      showDeleteModal.value = false;
      txToDelete.value = null;
    };

    const deleteTransaction = async () => {
      if (!txToDelete.value) return;
      deletingTx.value = true;
      try {
        await axios.delete(`${API_BASE}/transactions/${txToDelete.value.id}`);
        triggerAlert('success', 'La transacción ha sido eliminada del libro contable.');
        showDeleteModal.value = false;
        fetchTransactions();
      } catch (err) {
        console.error(err);
        triggerAlert('error', 'Error al borrar la transacción.');
      } finally {
        deletingTx.value = false;
      }
    };

    const getCryptoRarityClass = (code) => {
      if (!code) return '';
      switch (code.toLowerCase()) {
        case 'btc': return 'rarity-unique';
        case 'eth': return 'rarity-rare';
        case 'usdc': return 'rarity-magic';
        default: return 'rarity-normal';
      }
    };

    const formatMoney = (val) => {
      const num = Number(val);
      if (isNaN(num)) return '0.00';
      return num.toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    };

    const formatCrypto = (val) => {
      const num = Number(val);
      if (isNaN(num)) return '0';
      return num.toLocaleString('es-AR', { maximumFractionDigits: 8 });
    };

    const formatDate = (val) => {
      if (!val) return '';
      const date = new Date(val);
      return date.toLocaleString('es-AR', {
        year: 'numeric', month: '2-digit', day: '2-digit',
        hour: '2-digit', minute: '2-digit', second: '2-digit'
      });
    };

    onMounted(() => {
      fetchClients();
      fetchTransactions();
    });

    return {
      store,
      clients,
      transactions,
      loading,
      savingTx,
      deletingTx,
      showCreateModal,
      showEditModal,
      showDeleteModal,
      showViewModal,
      selectedClientFilter,
      txToDelete,
      viewItem,
      createForm,
      editForm,
      unitPricePreview,
      totalPricePreview,
      loadingPrice,
      successMsg,
      errorMsg,
      openCreateModal,
      closeCreateModal,
      saveNewTransaction,
      viewTransaction,
      openEditModal,
      closeEditModal,
      saveEditTransaction,
      confirmDelete,
      closeDeleteModal,
      deleteTransaction,
      updatePricePreview,
      getCryptoRarityClass,
      formatMoney,
      formatCrypto,
      formatDate,
      fetchTransactions
    };
  }
};
</script>
