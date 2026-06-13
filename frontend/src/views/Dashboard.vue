<template>
  <div>
    <div class="poe-supporter-banner">
      <div class="poe-supporter-title">ALTAR DE FINANZAS</div>
      <div class="poe-supporter-subtitle">INVENTARIO GENERAL DE ACTIVOS DE WRAECLAST</div>
    </div>

    <div v-if="!store.loggedInUser && clients.length > 0" class="poe-panel" style="margin-bottom: 1.5rem;">
      <div class="poe-panel-header" style="text-align: left;">
        <h3>Seleccionar Portafolio de Cliente</h3>
      </div>
      <div class="poe-panel-body" style="padding: 1rem 1.5rem;">
        <div style="display: flex; align-items: center; gap: 15px; flex-wrap: wrap;">
          <label class="poe-label" style="margin-bottom: 0;" for="dashboardClientSelect">Asesorado:</label>
          <select id="dashboardClientSelect" class="poe-select" style="width: 250px; padding: 6px 12px;" v-model="selectedClientId" @change="loadPortfolio">
            <option v-for="client in clients" :key="client.id" :value="client.id">{{ client.name }}</option>
          </select>
        </div>
      </div>
    </div>

    <div v-if="loading" class="poe-panel">
      <div class="poe-panel-header">
        <h3>Cripto Oráculo</h3>
      </div>
      <div class="poe-panel-body" style="text-align: center; padding: 4rem; color: var(--poe-gold);">
        <p class="poe-crafted-mod" style="font-size: 1.3rem;">Extrayendo esencias monetarias del oráculo...</p>
      </div>
    </div>

    <div v-else-if="!selectedClientId" class="poe-panel">
      <div class="poe-panel-header">
        <h3>Consulta Requerida</h3>
      </div>
      <div class="poe-panel-body" style="text-align: center; padding: 4rem; color: var(--poe-text-muted);">
        <svg width="64" height="64" viewBox="0 0 24 24" fill="none" stroke="var(--poe-gold-dark)" stroke-width="1.5" style="margin-bottom: 1.5rem;"><circle cx="12" cy="12" r="10"></circle><path d="M8 14s1.5-2 4-2 4 2 4 2"></path><line x1="9" y1="9" x2="9.01" y2="9"></line><line x1="15" y1="9" x2="15.01" y2="9"></line></svg>
        <p style="font-size: 1.2rem; margin-bottom: 1.5rem;">Por favor, selecciona un cliente para ver el estado financiero de su cartera.</p>
        <div style="display: flex; justify-content: center; gap: 12px;">
          <router-link to="/clients" class="poe-btn poe-btn-primary">Registrar Clientes</router-link>
        </div>
      </div>
    </div>

    <div v-else-if="portfolio && portfolio.assets.length === 0" class="poe-panel">
      <div class="poe-panel-header">
        <h3>Inventario Vacío</h3>
      </div>
      <div class="poe-panel-body" style="text-align: center; padding: 4rem;">
        <h3 style="color: #fff; margin-bottom: 1rem;">Cartera Vacía</h3>
        <p style="color: var(--poe-text-muted); margin-bottom: 1.5rem; max-width: 500px; margin-left: auto; margin-right: auto;">
          El cliente <strong style="color: var(--poe-gold-bright);">{{ portfolio.client_name }}</strong> no posee activos en circulación en su inventario.
        </p>
        <router-link to="/transactions" class="poe-btn poe-btn-primary">Registrar una Compra</router-link>
      </div>
    </div>

    <div v-else-if="portfolio">
      <div class="poe-grid-2">
        <div class="poe-panel">
          <div class="poe-panel-header">
            <h3>Indicadores de Estado</h3>
          </div>
          <div class="poe-panel-body" style="justify-content: space-between;">
            <div class="orb-container">
              <div class="poe-orb-wrapper">
                <div class="poe-orb life" title="Capital neto invertido (compras - ventas en ARS)">
                  <div class="poe-orb-glass"></div>
                  <div class="poe-orb-highlight"></div>
                  <div class="poe-orb-liquid" :style="{ height: lifeFillHeight + '%' }">
                    <div class="poe-orb-wave"></div>
                  </div>
                  <div class="poe-orb-value">
                    ${{ formatCompact(netInvestmentTotal) }}
                  </div>
                </div>
                <span class="poe-orb-label" style="color: #ff7c7c;">INVERSIÓN NETA</span>
              </div>

              <div class="poe-orb-wrapper">
                <div class="poe-orb mana" title="Valoración de mercado actual de la cartera en ARS">
                  <div class="poe-orb-glass"></div>
                  <div class="poe-orb-highlight"></div>
                  <div class="poe-orb-liquid" :style="{ height: manaFillHeight + '%' }">
                    <div class="poe-orb-wave"></div>
                  </div>
                  <div class="poe-orb-value">
                    ${{ formatCompact(portfolio.total_value) }}
                  </div>
                </div>
                <span class="poe-orb-label" style="color: #7c9aff;">VALORACIÓN ACTUAL</span>
              </div>
            </div>

            <div style="text-align: center; border-top: 1px solid var(--poe-panel-border-muted); padding-top: 1rem; margin-top: 1rem;">
              <div style="font-size: 0.95rem; color: var(--poe-text-muted);">Retorno Neto (Ganancia/Pérdida):</div>
              <div 
                style="font-size: 1.3rem; font-weight: bold; font-family: 'Cinzel', serif;"
                :style="{ color: profitLossValue >= 0 ? 'var(--poe-gem-green-glow)' : 'var(--poe-corrupted-red)' }"
              >
                {{ profitLossValue >= 0 ? '+' : '' }} ${{ formatMoney(profitLossValue) }} ARS
                <span style="font-size: 0.95rem; font-family: sans-serif;">
                  ({{ profitLossValue >= 0 ? '+' : '' }}{{ formatMoney(profitLossPercent) }}%)
                </span>
              </div>
            </div>
          </div>
        </div>

        <div class="poe-panel">
          <div class="poe-panel-header">
            <h3>Distribución del Tesoro</h3>
          </div>
          <div class="poe-panel-body" style="align-items: center; justify-content: center;">
            <div style="position: relative; width: 220px; height: 220px;">
              <canvas id="portfolioChart" ref="chartCanvas"></canvas>
            </div>
          </div>
        </div>
      </div>

      <div class="poe-panel">
        <div class="poe-panel-header">
          <h3>Desglose de Inventario - Activos del Asesorado</h3>
        </div>
        <div class="poe-panel-body">
          <div class="poe-table-container">
            <table class="poe-table">
              <thead>
                <tr>
                  <th>Activo Cripto</th>
                  <th>Cantidad Poseída</th>
                  <th>Cotización Actual (SatoshiTango)</th>
                  <th>Valor de Mercado (ARS)</th>
                  <th>Inversión Neta (ARS)</th>
                  <th style="text-align: right;">Retorno</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="asset in portfolio.assets" :key="asset.crypto_code">
                  <td>
                    <span :class="getCryptoRarityClass(asset.crypto_code)" style="font-weight: bold; font-size: 1.05rem;">
                      {{ asset.crypto_code.toUpperCase() }}
                    </span>
                  </td>
                  <td style="font-family: monospace; font-size: 0.95rem;">
                    {{ formatCrypto(asset.amount) }}
                  </td>
                  <td style="font-family: monospace;">
                    $ {{ formatMoney(asset.current_unit_price) }}
                  </td>
                  <td style="font-family: monospace; font-weight: 600; color: var(--poe-gold-bright);">
                    $ {{ formatMoney(asset.current_value) }}
                  </td>
                  <td style="font-family: monospace; color: var(--poe-text-muted);">
                    $ {{ formatMoney(asset.net_investment) }}
                  </td>
                  <td style="text-align: right; font-family: monospace; font-weight: 600;" :style="{ color: getAssetProfitLoss(asset) >= 0 ? 'var(--poe-gem-green-glow)' : 'var(--poe-corrupted-red)' }">
                    {{ getAssetProfitLoss(asset) >= 0 ? '+' : '' }}{{ formatMoney(getAssetProfitLoss(asset)) }}%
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
import { ref, computed, onMounted, nextTick, watch } from 'vue';
import axios from 'axios';
import Chart from 'chart.js/auto';
import { store } from '../store';

const API_BASE = 'http://localhost:5242/api';

export default {
  name: 'Dashboard',
  setup() {
    const clients = ref([]);
    const selectedClientId = ref('');
    const portfolio = ref(null);
    const loading = ref(false);
    const chartCanvas = ref(null);
    let chartInstance = null;

    const fetchClients = async () => {
      try {
        const res = await axios.get(`${API_BASE}/clients`);
        clients.value = res.data;
        
        if (store.loggedInUser) {
          selectedClientId.value = store.loggedInUser.id;
          loadPortfolio();
        } else if (clients.value.length > 0) {
          selectedClientId.value = clients.value[0].id;
          loadPortfolio();
        }
      } catch (err) {
        console.error('Error fetching clients:', err);
      }
    };

    const loadPortfolio = async () => {
      if (!selectedClientId.value) return;
      loading.value = true;
      try {
        const res = await axios.get(`${API_BASE}/portfolio/${selectedClientId.value}`);
        portfolio.value = res.data;

        loading.value = false;
      } catch (err) {
        console.error('Error loading portfolio:', err);
        portfolio.value = null;
        loading.value = false;
      }
    };

    const renderChart = () => {
      if (!chartCanvas.value || !portfolio.value) return;

      if (chartInstance) {
        chartInstance.destroy();
      }

      const ctx = chartCanvas.value.getContext('2d');
      if (!ctx) return;

      const labels = portfolio.value.assets.map(a => a.crypto_code.toUpperCase());
      const dataValues = portfolio.value.assets.map(a => a.current_value);
      
      const backgroundColors = portfolio.value.assets.map(a => {
        switch (a.crypto_code.toLowerCase()) {
          case 'btc': return '#ff7c1a';
          case 'eth': return '#d3b139';
          case 'usdc': return '#3f6bb6';
          default: return '#cfcfcf';
        }
      });

      chartInstance = new Chart(ctx, {
        type: 'doughnut',
        data: {
          labels,
          datasets: [{
            data: dataValues,
            backgroundColor: backgroundColors,
            borderColor: '#15110f',
            borderWidth: 2,
            hoverOffset: 4
          }]
        },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          plugins: {
            legend: {
              position: 'bottom',
              labels: {
                color: '#cfc6b8',
                font: {
                  family: 'Cinzel',
                  size: 11
                }
              }
            },
            tooltip: {
              callbacks: {
                label: (context) => {
                  const val = context.raw;
                  return ` $ ${val.toLocaleString('es-AR', { maximumFractionDigits: 2 })}`;
                }
              }
            }
          },
          cutout: '65%'
        }
      });
    };

    const netInvestmentTotal = computed(() => {
      if (!portfolio.value) return 0;
      return portfolio.value.assets.reduce((sum, a) => sum + Number(a.net_investment), 0);
    });

    const profitLossValue = computed(() => {
      if (!portfolio.value) return 0;
      return portfolio.value.total_value - netInvestmentTotal.value;
    });

    const profitLossPercent = computed(() => {
      const invest = netInvestmentTotal.value;
      if (invest <= 0) return 0;
      return (profitLossValue.value / invest) * 100;
    });

    const lifeFillHeight = computed(() => {
      const invest = netInvestmentTotal.value;
      const total = portfolio.value?.total_value || 0;
      if (invest <= 0 && total <= 0) return 30;
      if (invest <= 0) return 30;
      if (total <= 0) return 30;
      
      const ratio = invest / Math.max(invest, total);
      return Math.min(Math.max(ratio * 75, 20), 90);
    });

    const manaFillHeight = computed(() => {
      const invest = netInvestmentTotal.value;
      const total = portfolio.value?.total_value || 0;
      if (invest <= 0 && total <= 0) return 30;
      if (total <= 0) return 30;

      const ratio = total / Math.max(invest, total);
      return Math.min(Math.max(ratio * 75, 20), 90);
    });

    const getAssetProfitLoss = (asset) => {
      if (asset.net_investment <= 0) return 0;
      return ((asset.current_value - asset.net_investment) / asset.net_investment) * 100;
    };

    const getCryptoRarityClass = (code) => {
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

    const formatCompact = (val) => {
      if (val >= 1_000_000) {
        return (val / 1_000_000).toLocaleString('es-AR', { maximumFractionDigits: 2 }) + 'M';
      }
      if (val >= 1_000) {
        return (val / 1_000).toLocaleString('es-AR', { maximumFractionDigits: 1 }) + 'K';
      }
      return val.toLocaleString('es-AR', { maximumFractionDigits: 0 });
    };

    watch(portfolio, (newVal) => {
      if (newVal && newVal.assets && newVal.assets.length > 0) {
        nextTick(() => {
          renderChart();
        });
      }
    }, { flush: 'post' });

    onMounted(fetchClients);

    return {
      store,
      clients,
      selectedClientId,
      portfolio,
      loading,
      chartCanvas,
      netInvestmentTotal,
      profitLossValue,
      profitLossPercent,
      lifeFillHeight,
      manaFillHeight,
      loadPortfolio,
      getAssetProfitLoss,
      getCryptoRarityClass,
      formatMoney,
      formatCrypto,
      formatCompact
    };
  }
};
</script>
