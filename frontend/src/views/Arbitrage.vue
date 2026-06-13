<template>
  <div>
    <header class="poe-header">
      <div>
        <h1>Tabla de Comercio (Arbitraje)</h1>
        <p>Analizá los precios en todos los exchanges de Argentina y descubrí dónde es más conveniente operar.</p>
      </div>
    </header>

    <div v-if="errorMsg" class="poe-alert poe-alert-danger">
      <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"></circle><line x1="12" y1="8" x2="12" y2="12"></line><line x1="12" y1="16" x2="12.01" y2="16"></line></svg>
      <span>{{ errorMsg }}</span>
    </div>

    <div class="poe-panel" style="margin-bottom: 2rem;">
      <div class="poe-panel-header" style="text-align: left;">
        <h3>Opciones de Intercambio</h3>
      </div>
      <div class="poe-panel-body">
        <form @submit.prevent="fetchArbitrage" style="display: flex; gap: 20px; align-items: flex-end; flex-wrap: wrap; width: 100%;">
          <div class="poe-form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
            <label class="poe-label" for="arbCrypto">Criptomoneda</label>
            <select id="arbCrypto" class="poe-select" v-model="selectedCrypto">
              <option value="usdc">USDC (Moneda Estable)</option>
              <option value="btc">BTC (Bitcoin)</option>
              <option value="eth">ETH (Ethereum)</option>
            </select>
          </div>

          <div class="poe-form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
            <label class="poe-label">Acción de Intercambio</label>
            <select class="poe-select" v-model="selectedAction">
              <option value="buy">Comprar (Precio más bajo primero)</option>
              <option value="sell">Vender (Precio más alto primero)</option>
            </select>
          </div>

          <button type="submit" class="poe-btn poe-btn-primary" style="height: 44px; min-width: 180px;" :disabled="loading">
            <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="11" cy="11" r="8"></circle><line x1="21" y1="21" x2="16.65" y2="16.65"></line></svg>
            {{ loading ? 'Invocando precios...' : 'Comparar Mercados' }}
          </button>
        </form>
      </div>
    </div>

    <div v-if="loading" class="poe-panel">
      <div class="poe-panel-header">
        <h3>Consulta de Precios</h3>
      </div>
      <div class="poe-panel-body" style="text-align: center; padding: 4rem; color: var(--poe-gold);">
        <p class="poe-crafted-mod" style="font-size: 1.3rem;">Sincronizando runas de precios con CriptoYa...</p>
      </div>
    </div>

    <div v-else-if="arbitrageData">
      <div class="poe-grid-2">
        <div class="poe-panel" style="border-color: var(--poe-rare); box-shadow: 0 0 15px rgba(211, 177, 57, 0.35);">
          <div class="poe-panel-header" style="background: linear-gradient(90deg, #2d2312 0%, #564221 50%, #2d2312 100%);">
            <h3 style="color: var(--poe-gold-bright);">🥇 Recomendado</h3>
          </div>
          <div class="poe-panel-body">
            <div v-if="bestOption" style="padding: 10px 0; text-align: center;">
              <div style="font-size: 1.6rem; font-weight: 800; color: #fff; text-transform: uppercase; letter-spacing: 1px;">
                {{ bestOption.exchange }}
              </div>
              <div class="poe-crafted-mod" style="font-size: 1.4rem; font-weight: bold; margin-top: 5px;">
                $ {{ formatMoney(selectedAction === 'buy' ? bestOption.totalAsk : bestOption.totalBid) }} ARS
              </div>
              <p style="color: var(--poe-text-muted); font-size: 0.85rem; margin-top: 10px;">
                {{ selectedAction === 'buy' ? 'Precio de compra final más barato del mercado.' : 'Precio de venta final más rentable del mercado.' }}
              </p>
            </div>
          </div>
        </div>

        <div class="poe-panel" style="border-color: var(--poe-corrupted-red); box-shadow: 0 0 10px rgba(179, 25, 25, 0.25);">
          <div class="poe-panel-header" style="background: linear-gradient(90deg, #2d0b0b 0%, #561212 50%, #2d0b0b 100%);">
            <h3 style="color: #ff8e8e;">❌ Evitar</h3>
          </div>
          <div class="poe-panel-body">
            <div v-if="worstOption" style="padding: 10px 0; text-align: center;">
              <div style="font-size: 1.6rem; font-weight: 800; color: #ff9e9e; text-transform: uppercase; letter-spacing: 1px;">
                {{ worstOption.exchange }}
              </div>
              <div style="font-size: 1.4rem; font-weight: bold; margin-top: 5px; color: #ff7878;">
                $ {{ formatMoney(selectedAction === 'buy' ? worstOption.totalAsk : worstOption.totalBid) }} ARS
              </div>
              <p style="color: var(--poe-text-muted); font-size: 0.85rem; margin-top: 10px;">
                {{ selectedAction === 'buy' ? 'Te costará más caro comprar en este exchange.' : 'Te pagarán menos dinero por vender tus criptos aquí.' }}
              </p>
            </div>
          </div>
        </div>
      </div>

      <div class="poe-panel" style="margin-top: 2rem;">
        <div class="poe-panel-header">
          <h3>Tablero de Cotizaciones Comparadas ({{ selectedCrypto.toUpperCase() }})</h3>
        </div>
        <div class="poe-panel-body">
          <div class="poe-table-container">
            <table class="poe-table">
              <thead>
                <tr>
                  <th style="width: 80px;">Rango</th>
                  <th>Exchange</th>
                  <th>Precio Neto (ARS)</th>
                  <th>Comisión / Final (ARS)</th>
                  <th>Última Actualización</th>
                </tr>
              </thead>
              <tbody>
                <tr 
                  v-for="(opt, index) in sortedOptions" 
                  :key="opt.exchange"
                  :style="getRowHighlightStyle(opt.exchange)"
                >
                  <td class="poe-crafted-mod" style="font-weight: bold;">
                    {{ index === 0 ? '🏆 #1' : `#${index + 1}` }}
                  </td>
                  <td style="font-weight: 600; text-transform: uppercase; color: #fff;">
                    {{ opt.exchange }}
                    <span v-if="opt.exchange === bestOption?.exchange" class="rarity-badge rarity-rare" style="margin-left: 8px; font-size: 0.65rem;">MEJOR</span>
                    <span v-if="opt.exchange === worstOption?.exchange" class="rarity-badge" style="margin-left: 8px; font-size: 0.65rem; border-color: var(--poe-corrupted-red); color: var(--poe-corrupted-red);">PEOR</span>
                  </td>
                  <td style="font-family: monospace;">
                    $ {{ formatMoney(selectedAction === 'buy' ? opt.ask : opt.bid) }}
                  </td>
                  <td style="font-family: monospace; font-weight: 600; color: var(--poe-gold-bright);">
                    $ {{ formatMoney(selectedAction === 'buy' ? opt.totalAsk : opt.totalBid) }}
                  </td>
                  <td style="font-size: 0.85rem; color: var(--poe-text-muted);">
                    {{ formatTime(opt.time) }}
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script>
import { ref, computed, onMounted } from 'vue';
import axios from 'axios';

const API_BASE = 'http://localhost:5242/api';

export default {
  name: 'Arbitrage',
  setup() {
    const selectedCrypto = ref('usdc');
    const selectedAction = ref('buy');
    const arbitrageData = ref(null);
    const loading = ref(false);
    const errorMsg = ref('');

    const fetchArbitrage = async () => {
      loading.value = true;
      errorMsg.value = '';
      try {
        const res = await axios.get(`${API_BASE}/arbitrage/${selectedCrypto.value}`);
        arbitrageData.value = res.data;
      } catch (err) {
        console.error(err);
        arbitrageData.value = null;
        errorMsg.value = 'No se pudieron recuperar los precios. Compruebe si la API externa está caída o restringida.';
      } finally {
        loading.value = false;
      }
    };

    const sortedOptions = computed(() => {
      if (!arbitrageData.value) return [];
      const options = [...arbitrageData.value.all_options];
      
      if (selectedAction.value === 'buy') {
        return options
          .filter(o => o.totalAsk > 0)
          .sort((a, b) => a.totalAsk - b.totalAsk);
      } else {
        return options
          .filter(o => o.totalBid > 0)
          .sort((a, b) => b.totalBid - a.totalBid);
      }
    });

    const bestOption = computed(() => {
      return sortedOptions.value[0] || null;
    });

    const worstOption = computed(() => {
      const len = sortedOptions.value.length;
      return len > 0 ? sortedOptions.value[len - 1] : null;
    });

    const getRowHighlightStyle = (exchange) => {
      if (exchange === bestOption.value?.exchange) {
        return {
          backgroundColor: 'rgba(211, 177, 57, 0.08)',
          boxShadow: 'inset 4px 0 0 var(--poe-rare)'
        };
      }
      if (exchange === worstOption.value?.exchange) {
        return {
          backgroundColor: 'rgba(179, 25, 25, 0.06)',
          boxShadow: 'inset 4px 0 0 var(--poe-corrupted-red)'
        };
      }
      return {};
    };

    const formatMoney = (val) => {
      if (isNaN(val)) return '0.00';
      return val.toLocaleString('es-AR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    };

    const formatTime = (timestamp) => {
      if (!timestamp) return 'Desconocido';
      const date = new Date(timestamp * 1000);
      return date.toLocaleTimeString('es-AR', { hour: '2-digit', minute: '2-digit', second: '2-digit' });
    };

    onMounted(fetchArbitrage);

    return {
      selectedCrypto,
      selectedAction,
      arbitrageData,
      loading,
      errorMsg,
      sortedOptions,
      bestOption,
      worstOption,
      fetchArbitrage,
      getRowHighlightStyle,
      formatMoney,
      formatTime
    };
  }
};
</script>
